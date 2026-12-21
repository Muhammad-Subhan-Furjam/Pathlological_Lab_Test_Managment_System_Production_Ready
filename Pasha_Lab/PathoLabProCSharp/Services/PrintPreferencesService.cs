using System;
using System.IO;
using System.Text.Json;

namespace PathoLabProCSharp.Services
{
    public class PrintPreferences
    {
        public int SettingsVersion { get; set; } = 2;
        public string PaperSize { get; set; } = "A4";
        public string ScaleMode { get; set; } = "Actual";
        public int QualityDpi { get; set; } = 600;
        public string ColorMode { get; set; } = "Monochrome";
        public string PreferredPrinter { get; set; } = string.Empty;
        public bool MarginsNone { get; set; } = true;
        public bool FullPageStretch { get; set; } = true;
    }

    public static class PrintPreferencesService
    {
        private const int CurrentSettingsVersion = 2;

        private static string PrefsFilePath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "print_preferences.json");

        public static PrintPreferences CreateDefaults() => new PrintPreferences
        {
            SettingsVersion = CurrentSettingsVersion,
            PaperSize = "A4",
            ScaleMode = "Actual",
            QualityDpi = 600,
            ColorMode = "Monochrome",
            PreferredPrinter = string.Empty,
            MarginsNone = true,
            FullPageStretch = true
        };

        public static PrintPreferences Load()
        {
            try
            {
                if (File.Exists(PrefsFilePath))
                {
                    string json = File.ReadAllText(PrefsFilePath);
                    var loaded = JsonSerializer.Deserialize<PrintPreferences>(json);
                    if (loaded != null)
                    {
                        // Upgrade pre-v2 configurations to HP LaserJet 1320 PCL 5 defaults (A4, Actual size, 600 dpi, B&W, Full-Page)
                        if (loaded.SettingsVersion < CurrentSettingsVersion)
                        {
                            var migrated = CreateDefaults();
                            Save(migrated);
                            return migrated;
                        }

                        if (string.IsNullOrWhiteSpace(loaded.PaperSize)) loaded.PaperSize = "A4";
                        if (string.IsNullOrWhiteSpace(loaded.ScaleMode)) loaded.ScaleMode = "Actual";
                        if (loaded.QualityDpi < 72 || loaded.QualityDpi > 4800) loaded.QualityDpi = 600;
                        if (string.IsNullOrWhiteSpace(loaded.ColorMode)) loaded.ColorMode = "Monochrome";
                        return loaded;
                    }
                }
            }
            catch { }

            return CreateDefaults();
        }

        public static void Save(PrintPreferences prefs)
        {
            try
            {
                prefs.SettingsVersion = CurrentSettingsVersion;
                string json = JsonSerializer.Serialize(prefs, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(PrefsFilePath, json);
            }
            catch { }
        }

        public static PrintPreferences ResetToDefaults()
        {
            var defaults = CreateDefaults();
            Save(defaults);
            return defaults;
        }
    }
}
