using System.Diagnostics;
using Snapfield.Core.Net;
using Snapfield.MacReceiver;

// Snapfield macOS receiver. Two ways to run the same program:
//  - in a terminal, as a console daemon — the terminal app is what macOS asks
//    to trust, and the pairing code is printed there;
//  - double-clicked as "Snapfield Receiver.app" — it sits in the menu bar, the
//    app itself is what macOS asks to trust, and output goes to a log file.
// Either way it must run inside the logged-in desktop session: it posts input
// events to that session and reads its clipboard.

if (!OperatingSystem.IsMacOS())
{
    Console.WriteLine("이 프로그램은 macOS 전용입니다.");
    return 1;
}

string? argPin = null, argName = null, argMm = null;
var port = ReceiverHost.DefaultPort;
var clipboardOn = true;
var checkOnly = false;
var verbose = false;

for (var i = 0; i < args.Length; i++)
{
    string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} 뒤에 값이 필요합니다");
    switch (args[i])
    {
        case "--port": port = int.Parse(Next()); break;
        case "--pin": argPin = Next(); break;
        case "--name": argName = Next(); break;
        case "--mm": argMm = Next(); break;
        case "--no-clipboard": clipboardOn = false; break;
        case "--check": checkOnly = true; break;
        case "--verbose": verbose = true; break;
        case "--help" or "-h":
            Console.WriteLine("""
                snapfield-receiver — PC 커서가 이 맥 화면으로 넘어옵니다.

                옵션:
                  --port N          수신 포트 (기본 45654)
                  --pin XXXXXX      연결 코드 지정 (기본: 생성 후 ~/Library/Application Support/Snapfield 에 저장)
                  --name NAME       기기 이름 (기본: 첫 실행 때의 맥 이름을 저장해 계속 씀)
                  --mm WxH          주 화면의 물리 크기(mm) 수동 지정
                                    (첫 연결 전에만 적용됨. 이후에는 PC의 배치 화면에서 보정)
                  --no-clipboard    클립보드 동기화 끄기
                  --check           화면·권한·입력 소스만 확인하고 끝냄
                  --verbose         받은 키를 하나씩 출력 (문제 확인용 — 암호를 칠 때는 쓰지 말 것)
                """);
            return 0;
        default:
            Console.WriteLine($"알 수 없는 옵션: {args[i]} (--help 참고)");
            return 1;
    }
}

var configDir = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
    "Library", "Application Support", "Snapfield");
var name = argName ?? ReceiverHost.LoadOrCreateName(configDir, () => SC.LocalHostName() ?? HostName());
var pin = argPin ?? ReceiverHost.LoadOrCreatePin(configDir);

List<MacScreen> screens;
try { screens = MacScreens.Detect(argMm); }
catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
{
    Console.WriteLine(ex.Message);
    return 1;
}

if (checkOnly)
{
    // Looks only: no permission prompt, no listening, nothing injected.
    var allowed = InputAllowed();
    Console.WriteLine($"""
        기기 이름   : {name}
        화면        : {string.Join(", ", screens.Select(Describe))}
        손쉬운 사용 : {(allowed ? "허용됨" : "허용 안 됨 — 입력을 넣을 수 없습니다")}
        입력 소스   : 지금 {InputSource.Current() ?? "?"}
                      켜진 것 {string.Join(", ", InputSource.Enabled())}
        """);
    return allowed ? 0 : 2;
}

var address = $"IP: {string.Join("  ", ReceiverHost.LocalIps())} · 포트 {port}";

// Inside an app bundle there is no terminal: show a menu bar item instead.
if (Environment.ProcessPath?.Contains(".app/Contents/MacOS/", StringComparison.Ordinal) == true)
{
    LogToFile();
    MenuBar.Init();
    MainThread.UseDispatchQueue();
    MenuBar.SetCode(pin);
    MenuBar.SetAddress(address);
    new Thread(() =>
    {
        try
        {
            if (!InputAllowed())
            {
                // Shows the system prompt and adds this app to the list, switched off.
                CG.CGRequestPostEventAccess();
                Show("손쉬운 사용 권한을 켜 주세요 (시스템 설정 → 개인정보 보호 및 보안)");
                while (!InputAllowed()) Thread.Sleep(1000);
            }
            var (_, _, started) = Start(Show);
            GC.KeepAlive(started); // lives until the app quits
        }
        catch (Exception ex) { Show($"시작하지 못했습니다: {ex.Message}"); }
    }) { IsBackground = true, Name = "Snapfield.AppStart" }.Start();
    MenuBar.Run(); // returns when the user picks 종료
    return 0;

    void Show(string status)
    {
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {status}");
        MainThread.Post(() => MenuBar.SetState(status));
    }
}

if (!WaitForInputPermission()) return 1;

var (injector, clipboard, session) = Start(s => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {s}"));

// Run until Ctrl+C / SIGTERM. The main thread stays here draining the queue
// the 한/영 switch needs; held keys are released on the way out.
Console.CancelKeyPress += (_, e) => { e.Cancel = true; MainThread.Stop(); };
AppDomain.CurrentDomain.ProcessExit += (_, _) => MainThread.Stop();
MainThread.Run();
session.Dispose();
clipboard.Dispose();
injector.Dispose();
return 0;

(MacInjector, MacClipboard, ReceiverSession) Start(Action<string> status)
{
    var injector = new MacInjector(MacScreens.Union(screens));
    var clipboard = new MacClipboard();
    var session = new ReceiverSession(
        name, port, () => pin, MacScreens.AsMonitors(screens, name), injector, clipboardOn ? clipboard : null);
    clipboard.CanSend = () => session.IsConnected;
    session.Status += status;
    if (verbose) injector.Log = s => Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {s}");

    Console.WriteLine($"""
        Snapfield 수신기 — {name}
          화면      : {string.Join(", ", screens.Select(Describe))}
          {address}
          연결 코드 : {pin}   (PC의 '기기 추가'에서 입력)
        """);

    if (clipboardOn) clipboard.Start();
    session.Start();
    return (injector, clipboard, session);
}

static bool InputAllowed() => CG.CGPreflightPostEventAccess() || AX.AXIsProcessTrusted();

/// <summary>An app bundle has nowhere to print: keep the last run's output in
/// ~/Library/Logs/Snapfield/receiver.log.</summary>
static void LogToFile()
{
    try
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Logs", "Snapfield");
        Directory.CreateDirectory(dir);
        Console.SetOut(new StreamWriter(Path.Combine(dir, "receiver.log"), append: false) { AutoFlush = true });
    }
    catch { /* no log — the menu still shows the state */ }
}

static string Describe(MacScreen s) =>
    $"{s.Name} {s.W}x{s.H}{s.X:+0;-0}{s.Y:+0;-0} ({s.MmW:0}x{s.MmH:0}mm)";

// "host.local" → "host"
static string HostName()
{
    var host = Environment.MachineName;
    var dot = host.IndexOf('.');
    return dot > 0 ? host[..dot] : host;
}

/// <summary>macOS lets a process post input events only once the user has
/// allowed the app it runs in (the terminal) under Accessibility. Ask, then
/// wait here until it is granted.</summary>
static bool WaitForInputPermission()
{
    if (InputAllowed()) return true;

    // Shows the system prompt and adds the terminal to the list, switched off.
    CG.CGRequestPostEventAccess();
    Console.WriteLine("""
        입력을 넣으려면 '손쉬운 사용' 권한이 필요합니다 — 최초 1회 설정입니다.
          시스템 설정 → 개인정보 보호 및 보안 → 손쉬운 사용
          에서 이 터미널 앱(터미널, iTerm 등)을 켜 주세요.
        """);
    if (Console.IsInputRedirected)
    {
        Console.WriteLine("권한을 허용한 뒤 다시 실행하세요.");
        return false;
    }
    Console.Write("지금 설정 창을 열까요? [Y/n] ");
    var answer = Console.ReadLine()?.Trim().ToLowerInvariant();
    if (answer is null or "" or "y" or "yes")
    {
        try
        {
            Process.Start(new ProcessStartInfo("open")
            {
                ArgumentList = { "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility" },
                UseShellExecute = false,
            })?.Dispose();
        }
        catch { /* no `open` — the path above is enough to find it by hand */ }
    }

    Console.WriteLine("허용을 기다리는 중 … (그만두려면 Ctrl+C)");
    while (!InputAllowed()) Thread.Sleep(1000);
    Console.WriteLine("권한 확인됨.");
    return true;
}
