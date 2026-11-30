using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;
using Snapfield.App.Mvvm;

namespace Snapfield.App.ViewModels;

public enum MainTab { Connect, Calibrate, Settings }

/// <summary>One entry in the toast stack (bottom-right of the window).</summary>
public sealed class ToastItem
{
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public string Kind { get; init; } = "Ok"; // Ok | Warn | Err | Tip — colors the stripe
}

/// <summary>
/// Shell view model for the single main window. Hosts the three tabs — Connect
/// (network), Calibrate (monitor layout), and Settings — and tracks which is
/// active. The old Input Engine window is gone: the engine runs automatically
/// when a connection is active.
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    public MainViewModel(NetworkViewModel network, UpdateViewModel updates)
    {
        Network = network;
        Updates = updates;
        Updates.Toast += ShowToast;
        Calibration = new CalibrationViewModel();
        Settings = new SettingsViewModel(network);

        SelectConnectCommand = new RelayCommand(() => Tab = MainTab.Connect);
        SelectCalibrateCommand = new RelayCommand(() => Tab = MainTab.Calibrate);
        SelectSettingsCommand = new RelayCommand(() => Tab = MainTab.Settings);

        Network.Toast += ShowToast;

        // Canvas labels use nicknames too, and follow renames live.
        Calibration.SetNameResolver(Network.Nick);
        Network.NicknamesChanged += Calibration.RefreshMachineLabels;

        // Show a remote's monitors on the calibration plane only while it's connected.
        Network.ConnectedPeers.CollectionChanged += (_, _) =>
            Calibration.SetActiveRemotes(Network.ConnectedPeers.ToList());
        Calibration.SetActiveRemotes(Network.ConnectedPeers.ToList());

        // The controller owns the layout. On a receiver the plane is read-only —
        // it just mirrors the plane the controller broadcasts, so all machines agree.
        Network.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NetworkViewModel.ActingAsReceiver))
                Calibration.SetEditable(!Network.ActingAsReceiver);
        };
        Calibration.SetEditable(!Network.ActingAsReceiver);
    }

    public NetworkViewModel Network { get; }
    public UpdateViewModel Updates { get; }
    public CalibrationViewModel Calibration { get; }
    public SettingsViewModel Settings { get; }

    public ICommand SelectConnectCommand { get; }
    public ICommand SelectCalibrateCommand { get; }
    public ICommand SelectSettingsCommand { get; }

    private MainTab _tab = MainTab.Connect;
    public MainTab Tab
    {
        get => _tab;
        set
        {
            if (!SetField(ref _tab, value)) return;
            OnPropertyChanged(nameof(IsConnect));
            OnPropertyChanged(nameof(IsCalibrate));
            OnPropertyChanged(nameof(IsSettings));
        }
    }
    public bool IsConnect => _tab == MainTab.Connect;
    public bool IsCalibrate => _tab == MainTab.Calibrate;
    public bool IsSettings => _tab == MainTab.Settings;

    // ── Toast stack ───────────────────────────────────────────────────────────
    public ObservableCollection<ToastItem> Toasts { get; } = new();

    /// <summary>Add a toast (UI thread only). Auto-dismisses after a few seconds;
    /// clicking one dismisses it early. The stack is capped so it can't pile up.</summary>
    public void ShowToast(string title, string message, string kind)
    {
        var item = new ToastItem { Title = title, Message = message, Kind = kind };
        Toasts.Add(item);
        while (Toasts.Count > 4) Toasts.RemoveAt(0);

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        timer.Tick += (_, _) => { timer.Stop(); Toasts.Remove(item); };
        timer.Start();
    }

    public void DismissToast(ToastItem item) => Toasts.Remove(item);

    public void ShutDown() => Calibration.ShutDown();
}
