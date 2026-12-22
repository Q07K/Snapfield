namespace Snapfield.MacReceiver;

/// <summary>
/// The whole user interface of the app bundle: one item in the menu bar whose
/// menu shows the state, the pairing code and the address, and quits. No
/// window, no Dock icon. Built through the Objective-C runtime; every call
/// here must run on the main thread.
/// </summary>
internal static class MenuBar
{
    private const double VariableLength = -1; // NSVariableStatusItemLength

    private static IntPtr _app, _statusItem, _stateItem, _codeItem, _addressItem;

    public static void Init()
    {
        System.Runtime.InteropServices.NativeLibrary.Load("/System/Library/Frameworks/AppKit.framework/AppKit");
        var pool = ObjC.objc_autoreleasePoolPush();
        try
        {
            _app = ObjC.Send(ObjC.Class("NSApplication"), ObjC.Sel("sharedApplication"));
            // Accessory: lives in the menu bar only.
            ObjC.Send(_app, ObjC.Sel("setActivationPolicy:"), (IntPtr)1);

            var bar = ObjC.Send(ObjC.Class("NSStatusBar"), ObjC.Sel("systemStatusBar"));
            _statusItem = ObjC.Send(ObjC.Send(bar, ObjC.Sel("statusItemWithLength:"), VariableLength), ObjC.Sel("retain"));
            ObjC.Send(ObjC.Send(_statusItem, ObjC.Sel("button")), ObjC.Sel("setTitle:"), ObjC.NSString("Snapfield"));

            var menu = ObjC.Send(ObjC.Send(ObjC.Class("NSMenu"), ObjC.Sel("alloc")), ObjC.Sel("init"));
            // Lines with no action are shown greyed: they are text, not commands.
            _stateItem = AddItem(menu, "시작하는 중 …", IntPtr.Zero);
            AddSeparator(menu);
            _codeItem = AddItem(menu, "연결 코드: …", IntPtr.Zero);
            _addressItem = AddItem(menu, "IP: …", IntPtr.Zero);
            AddSeparator(menu);
            // No target: the action travels up to the application, which quits.
            AddItem(menu, "Snapfield 종료", ObjC.Sel("terminate:"));
            ObjC.Send(_statusItem, ObjC.Sel("setMenu:"), menu);
        }
        finally { ObjC.objc_autoreleasePoolPop(pool); }
    }

    private static IntPtr AddItem(IntPtr menu, string title, IntPtr action) =>
        ObjC.Send(menu, ObjC.Sel("addItemWithTitle:action:keyEquivalent:"), ObjC.NSString(title), action, ObjC.NSString(""));

    private static void AddSeparator(IntPtr menu) =>
        ObjC.Send(menu, ObjC.Sel("addItem:"), ObjC.Send(ObjC.Class("NSMenuItem"), ObjC.Sel("separatorItem")));

    public static void SetState(string text) => SetTitle(_stateItem, text);
    public static void SetCode(string pin) => SetTitle(_codeItem, $"연결 코드: {pin}");
    public static void SetAddress(string text) => SetTitle(_addressItem, text);

    private static void SetTitle(IntPtr item, string text)
    {
        if (item == IntPtr.Zero) return;
        var pool = ObjC.objc_autoreleasePoolPush();
        try { ObjC.Send(item, ObjC.Sel("setTitle:"), ObjC.NSString(text)); }
        finally { ObjC.objc_autoreleasePoolPop(pool); }
    }

    /// <summary>Hands the main thread to AppKit. Returns only when the app quits.</summary>
    public static void Run() => ObjC.Send(_app, ObjC.Sel("run"));
}
