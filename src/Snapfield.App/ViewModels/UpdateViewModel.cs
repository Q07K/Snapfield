using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows.Input;
using System.Windows.Threading;
using Snapfield.App.Mvvm;
using Snapfield.Core.Persistence;
using Snapfield.Core.Update;

namespace Snapfield.App.ViewModels;

/// <summary>
/// In-window updates: looks for a newer release on GitHub, shows it in the
/// header, and on the user's click downloads the exe next to the running one,
/// checks it against the release's SHA-256 and restarts into it. Lives at app
/// level (like the network session) so checks continue while the window is
/// hidden in the tray. Nothing is downloaded or restarted without the click —
/// a restart drops the connection for a few seconds.
/// </summary>
public sealed class UpdateViewModel : ObservableObject
{
    private static readonly TimeSpan FirstCheckDelay = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(20);

    private readonly Version _current;
    private readonly HttpClient _http;
    private readonly DispatcherTimer _timer;
    private ReleaseInfo? _release;
    private bool _checking;

    public UpdateViewModel()
    {
        _current = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
        _http = UpdateClient.CreateHttp(_current);
        _autoCheck = SettingsStore.Load().CheckForUpdates;

        TogglePanelCommand = new RelayCommand(() => IsPanelOpen = !IsPanelOpen);
        ClosePanelCommand = new RelayCommand(() => IsPanelOpen = false);
        InstallCommand = new RelayCommand(() => _ = InstallAsync(), () => IsAvailable && !IsDownloading);
        OpenNotesCommand = new RelayCommand(() => OpenInBrowser(_release?.PageUrl ?? ReleaseFeed.ReleasesPage));
        CheckNowCommand = new RelayCommand(() => _ = CheckAsync(manual: true), () => !_checking && !IsDownloading);

        _timer = new DispatcherTimer { Interval = FirstCheckDelay };
        _timer.Tick += (_, _) =>
        {
            _timer.Interval = CheckInterval;
            if (_autoCheck && !IsDownloading) _ = CheckAsync(manual: false);
        };
        _timer.Start();
    }

    public ICommand TogglePanelCommand { get; }
    public ICommand ClosePanelCommand { get; }
    public ICommand InstallCommand { get; }
    public ICommand OpenNotesCommand { get; }
    public ICommand CheckNowCommand { get; }

    public string CurrentVersionText => $"v{_current.ToString(3)}";

    /// <summary>A newer release is waiting — shows the header button.</summary>
    public bool IsAvailable => _release is not null;
    public string LatestVersionText => _release?.Tag ?? "";
    public string PillText => IsDownloading ? $"업데이트 받는 중 {ProgressPercent}%" : $"{LatestVersionText} 업데이트";
    public string SizeText => _release is null ? "" : $"{_release.ExeSize / 1_048_576.0:0} MB";

    /// <summary>What changed in the waiting release ("" when the release says nothing).</summary>
    public string Notes => _release?.Notes ?? "";
    public bool HasNotes => Notes.Length > 0;

    private bool _isPanelOpen;
    public bool IsPanelOpen { get => _isPanelOpen; set => SetField(ref _isPanelOpen, value); }

    private bool _isDownloading;
    public bool IsDownloading
    {
        get => _isDownloading;
        private set
        {
            if (!SetField(ref _isDownloading, value)) return;
            OnPropertyChanged(nameof(PillText));
            OnPropertyChanged(nameof(CanInstall));
        }
    }
    public bool CanInstall => !_isDownloading;

    private int _progressPercent;
    public int ProgressPercent
    {
        get => _progressPercent;
        private set { if (SetField(ref _progressPercent, value)) OnPropertyChanged(nameof(PillText)); }
    }

    /// <summary>Why the last install attempt stopped ("" = none).</summary>
    private string _error = "";
    public string Error { get => _error; private set => SetField(ref _error, value); }

    /// <summary>One line for the Settings card.</summary>
    private string _statusText = "";
    public string StatusText { get => _statusText; private set => SetField(ref _statusText, value); }

    private bool _autoCheck;
    public bool AutoCheck
    {
        get => _autoCheck;
        set { if (SetField(ref _autoCheck, value)) SettingsStore.Save(SettingsStore.Load() with { CheckForUpdates = value }); }
    }

    /// <summary>Raised once per newly found version: (title, message, kind) for the toast stack.</summary>
    public event Action<string, string, string>? Toast;

    private async Task CheckAsync(bool manual)
    {
        if (_checking) return;
        _checking = true;
        if (manual) StatusText = "확인하는 중…";
        try
        {
            using var cts = new CancellationTokenSource(CheckTimeout);
            var latest = await UpdateClient.FetchLatestAsync(_http, cts.Token);
            if (latest is not null && ReleaseFeed.IsNewer(latest.Version, _current))
            {
                var isNew = _release?.Tag != latest.Tag;
                _release = latest;
                OnPropertyChanged(nameof(IsAvailable));
                OnPropertyChanged(nameof(LatestVersionText));
                OnPropertyChanged(nameof(PillText));
                OnPropertyChanged(nameof(SizeText));
                OnPropertyChanged(nameof(Notes));
                OnPropertyChanged(nameof(HasNotes));
                StatusText = $"{latest.Tag}을 받을 수 있어요";
                if (isNew)
                {
                    Error = "";
                    Toast?.Invoke($"새 버전 {latest.Tag}", "오른쪽 위 업데이트 버튼을 누르면 받아서 다시 시작해요.", "Tip");
                }
            }
            else StatusText = "최신 버전이에요";
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException)
        {
            // Offline or rate-limited: say so only when the user asked.
            if (manual) StatusText = "확인하지 못했어요 — 인터넷 연결을 확인하고 다시 시도하세요";
        }
        finally
        {
            _checking = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private async Task InstallAsync()
    {
        if (_release is not { } release || IsDownloading) return;

        // Only a release download updates itself. A source build, a diagnostic
        // build or a renamed test copy would pull autostart into its own folder
        // (see LogonTask) and, for a diagnostic build, quietly stop logging.
        if (!LogonTask.IsReleaseName(Path.GetFileName(Environment.ProcessPath) ?? ""))
        {
            Error = "릴리스 exe가 아닌 빌드라 창 안에서 올리지 않아요. 릴리스 페이지를 열었어요.";
            OpenInBrowser(release.PageUrl);
            return;
        }

        Error = "";
        ProgressPercent = 0;
        IsDownloading = true;
        try
        {
            var dir = Path.GetDirectoryName(Environment.ProcessPath);
            if (string.IsNullOrEmpty(dir)) throw new IOException("no exe folder");
            var target = Path.Combine(dir, release.ExeName);
            if (string.Equals(target, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                throw new IOException("the running exe already has the new version's name");

            // A copy the user already downloaded by hand is used as is, if it checks out.
            if (!await UpdateClient.MatchesAsync(target, release))
            {
                var progress = new Progress<double>(p => ProgressPercent = (int)Math.Clamp(p * 100, 0, 100));
                await UpdateClient.DownloadAsync(_http, release, target, progress);
            }
            ProgressPercent = 100;

            if (!App.Current.RestartInto(target))
                Error = "새 버전을 실행하지 못했어요. 릴리스 페이지에서 직접 받아 주세요.";
        }
        catch (UpdateVerificationException)
        {
            Error = "받은 파일이 릴리스와 달라서 설치하지 않았어요. 다시 시도해 주세요.";
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            Error = "내려받지 못했어요 — 인터넷 연결을 확인하고 다시 시도해 주세요.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Error = "이 폴더에 새 버전을 저장하지 못했어요. 릴리스 페이지에서 직접 받아 주세요.";
        }
        finally
        {
            IsDownloading = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private static void OpenInBrowser(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { /* no browser — nothing to do */ }
    }

    public void ShutDown() => _timer.Stop();
}
