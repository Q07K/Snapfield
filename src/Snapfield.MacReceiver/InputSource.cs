using System.Runtime.InteropServices;

namespace Snapfield.MacReceiver;

/// <summary>
/// 한/영 for a Mac. The PC's 한/영 key has no counterpart here, so the key
/// switches the keyboard input source directly: from a Latin layout (ABC, U.S.)
/// to the Korean input method and back. Call on the main thread only.
/// </summary>
public static class InputSource
{
    private const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";

    [DllImport(Carbon)] private static extern IntPtr TISCopyCurrentKeyboardInputSource();
    [DllImport(Carbon)] private static extern IntPtr TISCreateInputSourceList(IntPtr properties, [MarshalAs(UnmanagedType.I1)] bool includeAllInstalled);
    [DllImport(Carbon)] private static extern IntPtr TISGetInputSourceProperty(IntPtr source, IntPtr key);
    [DllImport(Carbon)] private static extern int TISSelectInputSource(IntPtr source);

    private const string KeyLayoutPrefix = "com.apple.keylayout.";

    private static IntPtr _keyId, _keySelectable, _keyCategory;
    private static string? _categoryKeyboard;

    private static bool LoadConstants()
    {
        if (_keyId != IntPtr.Zero) return true;
        try
        {
            var lib = NativeLibrary.Load(Carbon);
            IntPtr Constant(string name) => Marshal.ReadIntPtr(NativeLibrary.GetExport(lib, name));
            _keySelectable = Constant("kTISPropertyInputSourceIsSelectCapable");
            _keyCategory = Constant("kTISPropertyInputSourceCategory");
            _categoryKeyboard = CF.ToString(Constant("kTISCategoryKeyboardInputSource"));
            _keyId = Constant("kTISPropertyInputSourceID");
            return true;
        }
        catch { return false; }
    }

    private static string? IdOf(IntPtr source) =>
        CF.ToString(TISGetInputSourceProperty(source, _keyId));

    /// <summary>Is this the ID of a plain Latin keyboard layout?</summary>
    public static bool IsLatinLayout(string id) =>
        id.StartsWith(KeyLayoutPrefix, StringComparison.Ordinal);

    /// <summary>
    /// Which enabled source 한/영 should switch to. From a Latin layout: the
    /// Korean input method if there is one, else the first other input method.
    /// From anything else: back to a Latin layout, ABC or U.S. first.
    /// Null when there is nothing to switch to.
    /// </summary>
    public static string? PickTarget(string current, IReadOnlyList<string> enabled)
    {
        if (IsLatinLayout(current))
        {
            return enabled.FirstOrDefault(id => !IsLatinLayout(id) && id.Contains("Korean", StringComparison.OrdinalIgnoreCase))
                ?? enabled.FirstOrDefault(id => !IsLatinLayout(id));
        }
        return enabled.FirstOrDefault(id => id is KeyLayoutPrefix + "ABC" or KeyLayoutPrefix + "US")
            ?? enabled.FirstOrDefault(IsLatinLayout);
    }

    /// <summary>The selectable keyboard input sources the user has enabled.</summary>
    public static IReadOnlyList<string> Enabled()
    {
        var result = new List<string>();
        if (!LoadConstants()) return result;
        var list = TISCreateInputSourceList(IntPtr.Zero, false);
        if (list == IntPtr.Zero) return result;
        try
        {
            var count = CF.CFArrayGetCount(list);
            for (nint i = 0; i < count; i++)
            {
                var source = CF.CFArrayGetValueAtIndex(list, i);
                if (CF.ToString(TISGetInputSourceProperty(source, _keyCategory)) != _categoryKeyboard) continue;
                var selectable = TISGetInputSourceProperty(source, _keySelectable);
                if (selectable == IntPtr.Zero || !CF.CFBooleanGetValue(selectable)) continue;
                if (IdOf(source) is { Length: > 0 } id) result.Add(id);
            }
        }
        finally { CF.CFRelease(list); }
        return result;
    }

    public static string? Current()
    {
        if (!LoadConstants()) return null;
        var current = TISCopyCurrentKeyboardInputSource();
        if (current == IntPtr.Zero) return null;
        try { return IdOf(current); }
        finally { CF.CFRelease(current); }
    }

    /// <summary>Switch between Latin and Korean. False when nothing was switched.</summary>
    public static bool Toggle()
    {
        var current = Current();
        if (current is null) return false;
        var target = PickTarget(current, Enabled());
        return target is not null && Select(target);
    }

    public static bool Select(string id)
    {
        if (!LoadConstants()) return false;
        var list = TISCreateInputSourceList(IntPtr.Zero, false);
        if (list == IntPtr.Zero) return false;
        try
        {
            var count = CF.CFArrayGetCount(list);
            for (nint i = 0; i < count; i++)
            {
                var source = CF.CFArrayGetValueAtIndex(list, i);
                if (IdOf(source) == id) return TISSelectInputSource(source) == 0;
            }
            return false;
        }
        finally { CF.CFRelease(list); }
    }
}
