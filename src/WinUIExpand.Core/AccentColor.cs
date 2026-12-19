namespace WinUIExpand;

/// <summary>
/// An RGBA accent color, independent of any UI framework. The Windows library
/// converts this to <c>Windows.UI.Color</c> when applying Fluent theming.
/// </summary>
/// <param name="R">Red channel, 0-255.</param>
/// <param name="G">Green channel, 0-255.</param>
/// <param name="B">Blue channel, 0-255.</param>
/// <param name="A">Alpha channel, 0-255. Defaults to fully opaque.</param>
public readonly record struct AccentColor(byte R, byte G, byte B, byte A = 255)
{
    /// <summary>The Windows 11 default accent blue (<c>#0078D4</c>).</summary>
    public static AccentColor WindowsBlue => new(0x00, 0x78, 0xD4);

    /// <summary>Fluent teal (<c>#038387</c>).</summary>
    public static AccentColor Teal => new(0x03, 0x83, 0x87);

    /// <summary>Fluent green (<c>#107C10</c>).</summary>
    public static AccentColor Green => new(0x10, 0x7C, 0x10);

    /// <summary>Fluent orange (<c>#CA5010</c>).</summary>
    public static AccentColor Orange => new(0xCA, 0x50, 0x10);

    /// <summary>Fluent red (<c>#D13438</c>).</summary>
    public static AccentColor Red => new(0xD1, 0x34, 0x38);

    /// <summary>Fluent purple (<c>#8764B8</c>).</summary>
    public static AccentColor Purple => new(0x87, 0x64, 0xB8);

    /// <summary>Fully transparent. Almost never what you want as an accent.</summary>
    public static AccentColor Transparent => new(0, 0, 0, 0);

    /// <summary>
    /// Parses <c>#RGB</c>, <c>#RRGGBB</c> or <c>#AARRGGBB</c> (the leading
    /// <c>#</c> is optional, case-insensitive).
    /// </summary>
    /// <exception cref="FormatException">The text is not a supported hex color.</exception>
    public static AccentColor FromHex(string hex)
    {
        if (!TryFromHex(hex, out var color))
        {
            throw new FormatException(
                $"'{hex}' is not a valid hex color. Expected #RGB, #RRGGBB or #AARRGGBB.");
        }

        return color;
    }

    /// <summary>Non-throwing version of <see cref="FromHex"/>.</summary>
    public static bool TryFromHex(string? hex, out AccentColor color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(hex))
        {
            return false;
        }

        var text = hex.Trim();
        if (text.StartsWith('#'))
        {
            text = text[1..];
        }

        // #RGB expands each nibble: F -> FF.
        if (text.Length == 3)
        {
            text = string.Concat(text[0], text[0], text[1], text[1], text[2], text[2]);
        }

        if (text.Length is not (6 or 8))
        {
            return false;
        }

        if (!uint.TryParse(text, System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        color = text.Length == 6
            ? new AccentColor((byte)(value >> 16), (byte)(value >> 8), (byte)value)
            : new AccentColor((byte)(value >> 16), (byte)(value >> 8), (byte)value, (byte)(value >> 24));
        return true;
    }

    /// <summary>
    /// WCAG relative luminance in [0, 1]. Used to pick a readable foreground
    /// (black or white) on top of this accent.
    /// </summary>
    public double RelativeLuminance
    {
        get
        {
            static double Linearize(byte channel)
            {
                var c = channel / 255.0;
                return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            }

            return 0.2126 * Linearize(R) + 0.7152 * Linearize(G) + 0.0722 * Linearize(B);
        }
    }

    /// <summary>True when black text reads better on this color than white text.</summary>
    public bool IsLight => RelativeLuminance > 0.179;

    /// <summary>Black or white, whichever contrasts better against this accent.</summary>
    public AccentColor ContrastForeground =>
        IsLight ? new AccentColor(0, 0, 0) : new AccentColor(255, 255, 255);

    /// <summary>
    /// <c>#RRGGBB</c> when opaque, <c>#AARRGGBB</c> otherwise. Round-trips
    /// through <see cref="FromHex"/>.
    /// </summary>
    public string ToHex() => A == 255
        ? $"#{R:X2}{G:X2}{B:X2}"
        : $"#{A:X2}{R:X2}{G:X2}{B:X2}";

    public override string ToString() => ToHex();
}
