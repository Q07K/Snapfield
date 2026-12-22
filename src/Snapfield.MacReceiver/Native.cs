using System.Runtime.InteropServices;

namespace Snapfield.MacReceiver;

[StructLayout(LayoutKind.Sequential)]
internal struct CGPoint
{
    public double X, Y;
    public CGPoint(double x, double y) { X = x; Y = y; }
}

[StructLayout(LayoutKind.Sequential)]
internal struct CGSize { public double Width, Height; }

[StructLayout(LayoutKind.Sequential)]
internal struct CGRect { public CGPoint Origin; public CGSize Size; }

/// <summary>CoreGraphics (Quartz Event Services + Display Services).</summary>
internal static class CG
{
    private const string Lib = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

    // CGEventType
    public const uint LeftMouseDown = 1, LeftMouseUp = 2, RightMouseDown = 3, RightMouseUp = 4;
    public const uint MouseMoved = 5, LeftMouseDragged = 6, RightMouseDragged = 7;
    public const uint OtherMouseDown = 25, OtherMouseUp = 26, OtherMouseDragged = 27;

    // CGEventField
    public const uint MouseEventClickState = 1, MouseEventDeltaX = 4, MouseEventDeltaY = 5;
    public const uint KeyboardEventAutorepeat = 8;

    public const uint HidEventTap = 0;
    public const int SourceStateHidSystem = 1;
    public const uint ScrollUnitLine = 1;

    [DllImport(Lib)] public static extern IntPtr CGEventSourceCreate(int stateId);
    [DllImport(Lib)] public static extern void CGEventSourceSetLocalEventsSuppressionInterval(IntPtr source, double seconds);
    [DllImport(Lib)] public static extern IntPtr CGEventCreateMouseEvent(IntPtr source, uint type, CGPoint position, uint button);
    [DllImport(Lib)] public static extern IntPtr CGEventCreateKeyboardEvent(IntPtr source, ushort keycode, [MarshalAs(UnmanagedType.I1)] bool down);
    [DllImport(Lib)] public static extern IntPtr CGEventCreateScrollWheelEvent2(IntPtr source, uint units, uint wheelCount, int wheel1, int wheel2, int wheel3);
    [DllImport(Lib)] public static extern void CGEventPost(uint tap, IntPtr ev);
    [DllImport(Lib)] public static extern ulong CGEventGetFlags(IntPtr ev);
    [DllImport(Lib)] public static extern void CGEventSetFlags(IntPtr ev, ulong flags);
    [DllImport(Lib)] public static extern void CGEventSetIntegerValueField(IntPtr ev, uint field, long value);

    [DllImport(Lib)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool CGPreflightPostEventAccess();
    [DllImport(Lib)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool CGRequestPostEventAccess();

    [DllImport(Lib)] public static extern int CGGetActiveDisplayList(uint max, [Out] uint[] displays, out uint count);
    [DllImport(Lib)] public static extern uint CGMainDisplayID();
    [DllImport(Lib)] public static extern CGRect CGDisplayBounds(uint display);
    [DllImport(Lib)] public static extern CGSize CGDisplayScreenSize(uint display);
    [DllImport(Lib)] public static extern uint CGDisplayIsBuiltin(uint display);
    [DllImport(Lib)] public static extern uint CGDisplayVendorNumber(uint display);
    [DllImport(Lib)] public static extern uint CGDisplayModelNumber(uint display);
    [DllImport(Lib)] public static extern uint CGDisplaySerialNumber(uint display);
}

internal static class CF
{
    private const string Lib = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const uint Utf8 = 0x08000100;

    [DllImport(Lib)] public static extern void CFRelease(IntPtr obj);
    [DllImport(Lib)] public static extern nint CFArrayGetCount(IntPtr array);
    [DllImport(Lib)] public static extern IntPtr CFArrayGetValueAtIndex(IntPtr array, nint index);
    [DllImport(Lib)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool CFBooleanGetValue(IntPtr boolean);
    [DllImport(Lib)] private static extern nint CFStringGetLength(IntPtr str);
    [DllImport(Lib)] private static extern nint CFStringGetMaximumSizeForEncoding(nint length, uint encoding);
    [DllImport(Lib)] [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool CFStringGetCString(IntPtr str, byte[] buffer, nint size, uint encoding);

    public static string? ToString(IntPtr cfString)
    {
        if (cfString == IntPtr.Zero) return null;
        var size = CFStringGetMaximumSizeForEncoding(CFStringGetLength(cfString), Utf8) + 1;
        var buffer = new byte[size];
        if (!CFStringGetCString(cfString, buffer, size, Utf8)) return null;
        var end = Array.IndexOf(buffer, (byte)0);
        return System.Text.Encoding.UTF8.GetString(buffer, 0, end < 0 ? buffer.Length : end);
    }
}

/// <summary>System Configuration: the names this Mac goes by.</summary>
internal static class SC
{
    private const string Lib = "/System/Library/Frameworks/SystemConfiguration.framework/SystemConfiguration";
    [DllImport(Lib)] private static extern IntPtr SCDynamicStoreCopyLocalHostName(IntPtr store);

    /// <summary>The Bonjour name from System Settings ("Alices-Mac-mini"). Unlike
    /// the host name, DHCP and DNS do not change it. Null when it is not set.</summary>
    public static string? LocalHostName()
    {
        var name = SCDynamicStoreCopyLocalHostName(IntPtr.Zero);
        if (name == IntPtr.Zero) return null;
        try { return CF.ToString(name); }
        finally { CF.CFRelease(name); }
    }
}

/// <summary>Accessibility trust — the permission event posting rides on.</summary>
internal static class AX
{
    private const string Lib = "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
    [DllImport(Lib)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool AXIsProcessTrusted();
}

/// <summary>The Objective-C runtime, for the AppKit classes with no C API.</summary>
internal static class ObjC
{
    private const string Lib = "/usr/lib/libobjc.A.dylib";

    [DllImport(Lib)] public static extern IntPtr objc_getClass(string name);
    [DllImport(Lib)] public static extern IntPtr sel_registerName(string name);
    [DllImport(Lib)] public static extern IntPtr objc_autoreleasePoolPush();
    [DllImport(Lib)] public static extern void objc_autoreleasePoolPop(IntPtr pool);

    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr self, IntPtr sel);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr self, IntPtr sel, IntPtr a);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr self, IntPtr sel, IntPtr a, IntPtr b);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr self, IntPtr sel, IntPtr a, IntPtr b, IntPtr c);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr self, IntPtr sel, double a);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr self, IntPtr sel, byte[] bytes, nuint length);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern IntPtr Send(IntPtr self, IntPtr sel, nuint a, IntPtr b);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] public static extern nint SendNInt(IntPtr self, IntPtr sel);
    [DllImport(Lib, EntryPoint = "objc_msgSend")] [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool SendBool(IntPtr self, IntPtr sel, IntPtr a, IntPtr b);

    public static IntPtr Class(string name) => objc_getClass(name);
    public static IntPtr Sel(string name) => sel_registerName(name);

    /// <summary>An autoreleased NSString.</summary>
    public static IntPtr NSString(string text)
    {
        var utf8 = System.Text.Encoding.UTF8.GetBytes(text + "\0");
        return SendUtf8(Class("NSString"), Sel("stringWithUTF8String:"), utf8);
    }

    [DllImport(Lib, EntryPoint = "objc_msgSend")] private static extern IntPtr SendUtf8(IntPtr self, IntPtr sel, byte[] utf8);

    public static string? ToString(IntPtr nsString)
    {
        if (nsString == IntPtr.Zero) return null;
        var utf8 = Send(nsString, Sel("UTF8String"));
        return utf8 == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(utf8);
    }

    /// <summary>Copy an NSData out.</summary>
    public static byte[]? ToBytes(IntPtr nsData)
    {
        if (nsData == IntPtr.Zero) return null;
        var length = (int)SendNInt(nsData, Sel("length"));
        var bytes = new byte[length];
        if (length > 0) Marshal.Copy(Send(nsData, Sel("bytes")), bytes, 0, length);
        return bytes;
    }
}
