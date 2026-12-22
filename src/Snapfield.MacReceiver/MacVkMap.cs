namespace Snapfield.MacReceiver;

/// <summary>
/// Windows virtual-key code → macOS virtual keycode (Carbon kVK_*), by PHYSICAL
/// key position, the way a PC keyboard plugged into a Mac behaves: Ctrl is
/// Control, Alt is Option, Win is Command. The Mac's own keyboard layout
/// decides what the positions type.
/// </summary>
public static class MacVkMap
{
    /// <summary>한/영. The Mac has no key in that position; the injector
    /// switches the input source instead of posting a key.</summary>
    public const int VkHangul = 0x15;

    public const int Shift = 56, RightShift = 60;
    public const int Control = 59, RightControl = 62;
    public const int Option = 58, RightOption = 61;
    public const int Command = 55, RightCommand = 54;

    private static readonly Dictionary<int, int> Map = new()
    {
        [0x08] = 51,   // Backspace → Delete
        [0x09] = 48,   // Tab
        [0x0D] = 36,   // Enter → Return
        [0x13] = 113,  // Pause → F15 (what a PC keyboard sends on a Mac)
        [0x14] = 57,   // CapsLock
        [0x1B] = 53,   // Esc
        [0x20] = 49,   // Space
        [0x21] = 116,  // PageUp
        [0x22] = 121,  // PageDown
        [0x23] = 119,  // End
        [0x24] = 115,  // Home
        [0x25] = 123,  // Left
        [0x26] = 126,  // Up
        [0x27] = 124,  // Right
        [0x28] = 125,  // Down
        [0x2C] = 105,  // PrtScn → F13
        [0x2D] = 114,  // Insert → Help
        [0x2E] = 117,  // Delete → Forward Delete

        // Digit row.
        [0x30] = 29, [0x31] = 18, [0x32] = 19, [0x33] = 20, [0x34] = 21,
        [0x35] = 23, [0x36] = 22, [0x37] = 26, [0x38] = 28, [0x39] = 25,

        // Letters (keycodes follow the physical ANSI rows, not the alphabet).
        [0x41] = 0,   // A
        [0x42] = 11,  // B
        [0x43] = 8,   // C
        [0x44] = 2,   // D
        [0x45] = 14,  // E
        [0x46] = 3,   // F
        [0x47] = 5,   // G
        [0x48] = 4,   // H
        [0x49] = 34,  // I
        [0x4A] = 38,  // J
        [0x4B] = 40,  // K
        [0x4C] = 37,  // L
        [0x4D] = 46,  // M
        [0x4E] = 45,  // N
        [0x4F] = 31,  // O
        [0x50] = 35,  // P
        [0x51] = 12,  // Q
        [0x52] = 15,  // R
        [0x53] = 1,   // S
        [0x54] = 17,  // T
        [0x55] = 32,  // U
        [0x56] = 9,   // V
        [0x57] = 13,  // W
        [0x58] = 7,   // X
        [0x59] = 16,  // Y
        [0x5A] = 6,   // Z

        [0x5B] = Command,       // LWin
        [0x5C] = RightCommand,  // RWin
        [0x5D] = 110,           // Menu → contextual menu key

        // Numpad.
        [0x60] = 82, [0x61] = 83, [0x62] = 84, [0x63] = 85, [0x64] = 86,
        [0x65] = 87, [0x66] = 88, [0x67] = 89, [0x68] = 91, [0x69] = 92,
        [0x6A] = 67,  // *
        [0x6B] = 69,  // +
        [0x6D] = 78,  // -
        [0x6E] = 65,  // .
        [0x6F] = 75,  // /

        // F1..F12 (not contiguous on the Mac).
        [0x70] = 122, [0x71] = 120, [0x72] = 99, [0x73] = 118, [0x74] = 96, [0x75] = 97,
        [0x76] = 98, [0x77] = 100, [0x78] = 101, [0x79] = 109, [0x7A] = 103, [0x7B] = 111,

        [0x90] = 71,  // NumLock → keypad Clear
        [0x91] = 107, // ScrollLock → F14

        // Modifiers — the hook sends L/R variants; the generic VKs are fallbacks.
        [0x10] = Shift, [0xA0] = Shift,
        [0xA1] = RightShift,
        [0x11] = Control, [0xA2] = Control,
        [0xA3] = RightControl,
        [0x12] = Option, [0xA4] = Option,
        [0xA5] = RightOption,

        // OEM punctuation (US physical positions).
        [0xBA] = 41,  // ;
        [0xBB] = 24,  // =
        [0xBC] = 43,  // ,
        [0xBD] = 27,  // -
        [0xBE] = 47,  // .
        [0xBF] = 44,  // /
        [0xC0] = 50,  // `
        [0xDB] = 33,  // [
        [0xDC] = 42,  // \
        [0xDD] = 30,  // ]
        [0xDE] = 39,  // '
    };

    public static bool TryGet(int vk, out int keycode) => Map.TryGetValue(vk, out keycode);

    /// <summary>The modifier flag bit a keycode holds down, or 0 for an ordinary key.</summary>
    public static ulong ModifierFlag(int keycode) => keycode switch
    {
        Shift or RightShift => FlagShift,
        Control or RightControl => FlagControl,
        Option or RightOption => FlagOption,
        Command or RightCommand => FlagCommand,
        _ => 0,
    };

    // CGEventFlags.
    public const ulong FlagShift = 0x20000;
    public const ulong FlagControl = 0x40000;
    public const ulong FlagOption = 0x80000;
    public const ulong FlagCommand = 0x100000;
    public const ulong AllModifierFlags = FlagShift | FlagControl | FlagOption | FlagCommand;
    public const ulong FlagNumericPad = 0x200000;
    public const ulong FlagFunction = 0x800000;

    /// <summary>
    /// The flags a real keyboard sends along with a key, apart from held
    /// modifiers: arrows and the navigation and F-keys count as function
    /// keys, arrows and the keypad as numeric-pad keys. Everything else
    /// sends neither.
    /// </summary>
    public static ulong KeyFlags(int keycode) => keycode switch
    {
        123 or 124 or 125 or 126 => FlagFunction | FlagNumericPad,              // arrows
        115 or 116 or 117 or 119 or 121 or 114 => FlagFunction,                 // Home PgUp FwdDelete End PgDn Help
        122 or 120 or 99 or 118 or 96 or 97 or 98 or 100 or 101 or 109 or 103 or 111 => FlagFunction, // F1..F12
        105 or 107 or 113 => FlagFunction,                                      // F13 F14 F15
        >= 82 and <= 92 or 65 or 67 or 69 or 71 or 75 or 78 => FlagNumericPad,  // keypad
        _ => 0,
    };

    /// <summary>
    /// The flags to stamp on an event. Of what the system filled in, only
    /// the bits we do not own survive (Caps Lock, device bits): the four
    /// modifiers come from the keys the controller holds, and the function
    /// and keypad bits from the key itself. A function bit inherited from
    /// the system state turned a plain D into fn-D, which starts dictation.
    /// </summary>
    public static ulong Compose(ulong fromSystem, ulong modifiers, ulong keyFlags) =>
        fromSystem & ~(AllModifierFlags | FlagFunction | FlagNumericPad) | modifiers | keyFlags;
}
