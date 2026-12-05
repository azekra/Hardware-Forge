using System.Drawing;
using DevExpress.LookAndFeel;

namespace HardwareForge.Helpers;

/// <summary>
/// Centralized, fixed blue-and-white theme for Hardware Forge.
/// The application intentionally exposes no runtime dark/light switch.
/// </summary>
public static class ThemeManager
{
    public static readonly Color DeepBlue = ColorTranslator.FromHtml("#1C568B");
    public static readonly Color AccentBlue = ColorTranslator.FromHtml("#2B82D1");
    public static readonly Color SoftBlue = ColorTranslator.FromHtml("#CFE8FF");
    public static readonly Color PaleBlue = ColorTranslator.FromHtml("#E4EFF9");
    public static readonly Color White = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color MutedText = Color.FromArgb(91, 112, 132);
    public static readonly Color Border = Color.FromArgb(207, 224, 239);

    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized)
            return;

        // WXI Default is the fixed light DevExpress palette. Application surfaces
        // are colored explicitly with the constants above for consistent results.
        UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Default);
        _initialized = true;
    }
}
