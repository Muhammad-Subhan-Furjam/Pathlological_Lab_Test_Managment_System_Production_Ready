using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace PathoLabProCSharp.Services
{
    /// <summary>
    /// Configures Microsoft Edge print preview sticky preferences and launches Edge or direct printing
    /// with customizable Paper Size (Default: A4), Scale (Default: Actual size), Quality (Default: 600 dpi),
    /// Margins (Default: None), and Color mode (Default: Black &amp; White for HP LaserJet 1320 PCL 5).
    /// </summary>
    public static class EdgePrintSettingsHelper
    {
        public static void ApplyEdgePrintPreferences(string paperSize = "A4", int scale = 100, bool isColor = false)
        {
            string scaleMode = scale == 100 ? "Actual" : scale.ToString();
            ApplyEdgePrintPreferences(paperSize, scaleMode, 600, isColor, marginsNone: true);
        }

        public static void ApplyEdgePrintPreferences(
            string paperSize = "A4",
            string scaleMode = "Actual",
            int qualityDpi = 600,
            bool isColor = false,
            bool marginsNone = true)
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string edgeUserDataDir = Path.Combine(localAppData, "Microsoft", "Edge", "User Data");

                if (!Directory.Exists(edgeUserDataDir)) return;

                // Update Default, Profile 1, and any additional user profile directories found
                var profileDirs = new List<string>();
                string defaultProfile = Path.Combine(edgeUserDataDir, "Default");
                if (Directory.Exists(defaultProfile)) profileDirs.Add(defaultProfile);

                foreach (var dir in Directory.GetDirectories(edgeUserDataDir, "Profile *"))
                {
                    profileDirs.Add(dir);
                }

                foreach (var pDir in profileDirs)
                {
                    string prefPath = Path.Combine(pDir, "Preferences");
                    UpdatePreferencesFile(prefPath, paperSize, scaleMode, qualityDpi, isColor, marginsNone);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[EdgePrintSettingsHelper] Error applying preferences: {ex.Message}");
            }
        }

        private static void UpdatePreferencesFile(
            string prefPath,
            string paperSize,
            string scaleMode,
            int qualityDpi,
            bool isColor,
            bool marginsNone)
        {
            try
            {
                JsonObject rootObj;
                if (File.Exists(prefPath))
                {
                    string content = File.ReadAllText(prefPath);
                    var node = JsonNode.Parse(content);
                    rootObj = node as JsonObject ?? new JsonObject();
                }
                else
                {
                    rootObj = new JsonObject();
                }

                if (!rootObj.ContainsKey("printing") || rootObj["printing"] is not JsonObject)
                {
                    rootObj["printing"] = new JsonObject();
                }
                var printingObj = (JsonObject)rootObj["printing"]!;

                if (!printingObj.ContainsKey("print_preview_sticky_settings") || printingObj["print_preview_sticky_settings"] is not JsonObject)
                {
                    printingObj["print_preview_sticky_settings"] = new JsonObject();
                }
                var stickyObj = (JsonObject)printingObj["print_preview_sticky_settings"]!;

                JsonObject appStateObj;
                if (stickyObj.ContainsKey("appState") && stickyObj["appState"]?.GetValue<string>() is string rawAppState && !string.IsNullOrWhiteSpace(rawAppState))
                {
                    try
                    {
                        var appNode = JsonNode.Parse(rawAppState);
                        appStateObj = appNode as JsonObject ?? new JsonObject();
                    }
                    catch
                    {
                        appStateObj = new JsonObject();
                    }
                }
                else
                {
                    appStateObj = new JsonObject();
                }

                // 1. Version 2
                appStateObj["version"] = 2;

                // 2. Scaling Mode (Default: Actual size = 100%, scalingTypePdf: 1, scalingType: 3)
                string normalizedScale = (scaleMode ?? "Actual").Trim();
                if (normalizedScale.Equals("Actual", StringComparison.OrdinalIgnoreCase) ||
                    normalizedScale.Contains("Actual", StringComparison.OrdinalIgnoreCase))
                {
                    appStateObj["scalingType"] = 3;
                    appStateObj["scalingTypePdf"] = 1; // Edge PDF Preview: Actual size
                    appStateObj["scaling"] = "100";
                }
                else if (normalizedScale.Equals("FitToPage", StringComparison.OrdinalIgnoreCase) ||
                         normalizedScale.Contains("Fit to page", StringComparison.OrdinalIgnoreCase))
                {
                    appStateObj["scalingType"] = 1;
                    appStateObj["scalingTypePdf"] = 2; // Fit to printable area
                    appStateObj["scaling"] = "100";
                }
                else if (normalizedScale.Equals("FitToPaper", StringComparison.OrdinalIgnoreCase) ||
                         normalizedScale.Contains("Fit to paper", StringComparison.OrdinalIgnoreCase))
                {
                    appStateObj["scalingType"] = 2;
                    appStateObj["scalingTypePdf"] = 4; // Fit to paper
                    appStateObj["scaling"] = "100";
                }
                else
                {
                    string digits = Regex.Replace(normalizedScale, @"[^\d]", "");
                    if (!int.TryParse(digits, out int customScale) || customScale < 25 || customScale > 400)
                        customScale = 100;

                    appStateObj["scalingType"] = 3;
                    appStateObj["scalingTypePdf"] = 3; // Custom numeric %
                    appStateObj["scaling"] = customScale.ToString();
                }

                // 3. Print Quality / DPI (Default: 1200 dpi)
                int clampedDpi = Math.Clamp(qualityDpi, 72, 4800);
                appStateObj["dpi"] = new JsonObject
                {
                    ["horizontal_dpi"] = clampedDpi,
                    ["vertical_dpi"] = clampedDpi
                };

                // 4. Margins Mode (1 = None for full-page coverage, 0 = Default)
                appStateObj["marginsType"] = marginsNone ? 1 : 0;

                // 5. Color Mode (True = Color for With Letterhead, False = Monochrome for Without Letterhead)
                appStateObj["isColorEnabled"] = isColor;

                // 6. Paper Media Size (Default: A4, plus 8.25" x 11.5", Letter, Legal)
                int heightMicrons = 297000;
                int widthMicrons = 210000;
                string mediaName = "ISO_A4";
                string displayName = "A4";

                if (paperSize.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) ||
                    paperSize.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase))
                {
                    heightMicrons = 292100;
                    widthMicrons = 209550; // 8.25 inches = 209.55 mm
                    mediaName = "CUSTOM_8.25x11.5";
                    displayName = "8.25\" × 11.5\" (Letterhead)";
                }
                else if (paperSize.Equals("Letter", StringComparison.OrdinalIgnoreCase))
                {
                    heightMicrons = 279400;
                    widthMicrons = 215900;
                    mediaName = "NA_LETTER";
                    displayName = "Letter";
                }
                else if (paperSize.Equals("Legal", StringComparison.OrdinalIgnoreCase))
                {
                    heightMicrons = 355600;
                    widthMicrons = 215900;
                    mediaName = "NA_LEGAL";
                    displayName = "Legal";
                }

                appStateObj["mediaSize"] = new JsonObject
                {
                    ["height_microns"] = heightMicrons,
                    ["width_microns"] = widthMicrons,
                    ["name"] = mediaName,
                    ["custom_display_name"] = displayName
                };

                stickyObj["appState"] = appStateObj.ToJsonString(new JsonSerializerOptions { WriteIndented = false });

                for (int attempt = 0; attempt < 3; attempt++)
                {
                    try
                    {
                        string updatedJson = rootObj.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
                        File.WriteAllText(prefPath, updatedJson, System.Text.Encoding.UTF8);
                        break;
                    }
                    catch (IOException)
                    {
                        System.Threading.Thread.Sleep(50);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[EdgePrintSettingsHelper] Failed to update {prefPath}: {ex.Message}");
            }
        }

        public static string? GetEdgeExecutablePath()
        {
            string[] possiblePaths = new[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\Application\msedge.exe")
            };

            foreach (var p in possiblePaths)
            {
                if (File.Exists(p)) return p;
            }
            return null;
        }
    }
}
