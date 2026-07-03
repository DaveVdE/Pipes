using Microsoft.Win32;

namespace Pipes;

internal sealed class ScreensaverSettings
{
    private const string RegistryKeyPath = @"Software\Pipes3DScreensaver";

    public int PipeCount { get; set; } = 6;

    /// <summary>Growth speed as a percentage of the default pace (100 = default, 50 = half speed, 300 = 3x speed).</summary>
    public int GrowthSpeedPercent { get; set; } = 100;

    public bool ShadowsEnabled { get; set; } = true;

    public static ScreensaverSettings Load()
    {
        var settings = new ScreensaverSettings();

        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegistryKeyPath);
            if (key is null)
            {
                return settings;
            }

            settings.PipeCount = ReadInt(key, nameof(PipeCount), settings.PipeCount, 2, 16);
            settings.GrowthSpeedPercent = ReadInt(key, nameof(GrowthSpeedPercent), settings.GrowthSpeedPercent, 50, 300);
            settings.ShadowsEnabled = ReadInt(key, nameof(ShadowsEnabled), settings.ShadowsEnabled ? 1 : 0, 0, 1) != 0;
        }
        catch (Exception)
        {
            // Corrupt or inaccessible registry data: fall back to defaults rather than failing to launch.
        }

        return settings;
    }

    public void Save()
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryKeyPath);
        key.SetValue(nameof(PipeCount), PipeCount, RegistryValueKind.DWord);
        key.SetValue(nameof(GrowthSpeedPercent), GrowthSpeedPercent, RegistryValueKind.DWord);
        key.SetValue(nameof(ShadowsEnabled), ShadowsEnabled ? 1 : 0, RegistryValueKind.DWord);
    }

    private static int ReadInt(RegistryKey key, string name, int defaultValue, int min, int max)
    {
        object? value = key.GetValue(name, defaultValue);
        int result = value is int i ? i : defaultValue;
        return Math.Clamp(result, min, max);
    }
}
