using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace PathoLabProCSharp.Services
{
    public static class ClinicalFlagEvaluator
    {
        public static string EvaluateFlag(string? paramName, string? resultVal, string? normalRange, double minVal = 0, double maxVal = 0, string? existingFlag = null)
        {
            if (string.IsNullOrWhiteSpace(resultVal))
                return "-";

            string pName = (paramName ?? "").Trim();
            string pLower = pName.ToLowerInvariant();
            string val = resultVal.Trim();
            string valLower = val.ToLowerInvariant();
            string normal = (normalRange ?? "").Trim();
            string normalLower = normal.ToLowerInvariant();

            // 1. Administrative / Demographic / Informational fields that should never have a clinical flag
            if (pLower.StartsWith("donor name") || pLower.StartsWith("donor cnic") ||
                pLower.StartsWith("donor contact") || pLower.StartsWith("recipient name") ||
                pLower == "donor blood group" || pLower == "donor rh factor" ||
                pLower == "patient blood group" || pLower == "patient rh factor" ||
                pLower.Contains("blood group") || pLower == "rh type" || pLower == "abo group")
            {
                return "-";
            }

            // 2. Compatibility check (e.g. Blood Group & Cross Match)
            if (valLower.Contains("non-compatible") || valLower.Contains("non compatible") || 
                valLower.Contains("incompat") || valLower.Contains("not compatible") ||
                (valLower.Contains("non") && valLower.Contains("compat")) ||
                ((pLower.Contains("compat") || normalLower.Contains("compat")) && (valLower == "no" || valLower == "not" || valLower.Contains("incompat"))))
            {
                return "Non Compatible";
            }

            if (valLower.Contains("compatible") || 
                ((pLower.Contains("compat") || normalLower.Contains("compat")) && (valLower == "yes" || valLower.Contains("compat"))))
            {
                return "Compatible";
            }

            // 3. User explicit instruction:
            // "If in any test the result is "positive, negative, compatible and non compatible" then the respective flags must be trigger."
            if (valLower == "positive" || valLower == "+ve" || valLower == "reactive" || valLower == "detected" ||
                valLower.Contains("positive") || valLower.Contains("postive") || valLower.Contains("reactive") || valLower.Contains("detected"))
            {
                return "Positive";
            }

            if (valLower == "negative" || valLower == "-ve" || valLower == "non-reactive" || valLower == "non reactive" || valLower == "not detected" ||
                valLower.Contains("negative") || valLower.Contains("non-reactive") || valLower.Contains("non reactive") || valLower.Contains("not detected"))
            {
                return "Negative";
            }

            // 4. Qualitative fields where Normal is Nil / Absent / Not seen / Formed
            if (normalLower.Contains("nil") || normalLower.Contains("absent") || normalLower.Contains("not seen"))
            {
                if (valLower == "yes" || valLower == "present" || valLower == "seen" || valLower == "+")
                {
                    return "Positive";
                }
                if (valLower == "nil" || valLower == "absent" || valLower == "no" || valLower == "not seen" || valLower == "-")
                {
                    return "Normal";
                }
            }

            // Stool consistency: Normal is Formed
            if (normalLower.Contains("formed") && !normalLower.Contains("not formed"))
            {
                if (valLower.Contains("not formed") || valLower.Contains("loose") ||
                    valLower.Contains("watery") || valLower.Contains("semi"))
                {
                    return "High"; // Abnormal in red
                }
                if (valLower == "formed")
                {
                    return "Normal";
                }
            }

            // Semen Viscosity: Normal is Normal
            if (pLower.Contains("viscosity") && normalLower.Contains("normal"))
            {
                if (valLower.Equals("low", StringComparison.OrdinalIgnoreCase)) return "Low";
                if (valLower.Equals("high", StringComparison.OrdinalIgnoreCase)) return "High";
                if (valLower.Equals("normal", StringComparison.OrdinalIgnoreCase)) return "Normal";
            }

            // 5. Numeric evaluations (Supports whole numbers, decimals, and numbers in millions with or without commas)
            string cleanNumStr = val.Replace(",", "").Trim();
            if (double.TryParse(cleanNumStr, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double num))
            {
                // A. Check range pattern from normal string:
                // Matches "70-110", "70 - 110", "(70-110)", "(low-high)", "4,000 - 11,000", "(4,000-11,000)", "(F) 11.5-16.5", "4,000,000 - 6,000,000"
                var rangeMatch = Regex.Match(normal, @"([0-9,]+(?:\.[0-9]+)?)\s*(?:-|–|—|\bto\b)\s*([0-9,]+(?:\.[0-9]+)?)");
                if (rangeMatch.Success)
                {
                    string minStr = rangeMatch.Groups[1].Value.Replace(",", "").Trim();
                    string maxStr = rangeMatch.Groups[2].Value.Replace(",", "").Trim();
                    if (double.TryParse(minStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double rMin) &&
                        double.TryParse(maxStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double rMax))
                    {
                        if (rMax >= rMin)
                        {
                            if (num < rMin) return "Low";
                            if (num > rMax) return "High";
                            return "Normal";
                        }
                    }
                }

                // B. Check greater than threshold: "> 15", "> 40 %", "> 4 %"
                var gtMatch = Regex.Match(normal, @"^>\s*([0-9,]+(?:\.[0-9]+)?)");
                if (gtMatch.Success && double.TryParse(gtMatch.Groups[1].Value.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out double gtMin))
                {
                    if (num < gtMin) return "Low";
                    return "Normal";
                }

                // C. Check less than threshold: "< 5", "UP TO 20"
                var ltMatch = Regex.Match(normal, @"^(?:<|UP\s*TO|UPTO)\s*([0-9,]+(?:\.[0-9]+)?)", RegexOptions.IgnoreCase);
                if (ltMatch.Success && double.TryParse(ltMatch.Groups[1].Value.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out double ltMax))
                {
                    if (num > ltMax) return "High";
                    return "Normal";
                }

                // D. Cut-Off tests (e.g. Anti-HCV by ELISA -> Cut Off: 1.000)
                if (normalLower.Contains("cut off") || normalLower.Contains("cutoff"))
                {
                    var match = Regex.Match(normal, @"(?:cut\s*off|cutoff)\s*[:=]?\s*([0-9.]+)", RegexOptions.IgnoreCase);
                    if (match.Success && double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double cutOff))
                    {
                        return num >= cutOff ? "Positive" : "Normal";
                    }
                }

                // E. Use database minVal / maxVal if defined
                if (maxVal > minVal && maxVal > 0)
                {
                    if (num < minVal) return "Low";
                    if (num > maxVal) return "High";
                    return "Normal";
                }
                else if (minVal > 0 && num < minVal)
                {
                    return "Low";
                }
                else if (maxVal > 0 && num > maxVal)
                {
                    return "High";
                }

                return "Normal";
            }

            // 6. Direct word values
            if (valLower == "normal") return "Normal";
            if (valLower == "high") return "High";
            if (valLower == "low") return "Low";

            // 7. Retain previous non-default flag if valid
            if (!string.IsNullOrWhiteSpace(existingFlag) &&
                !existingFlag.Equals("Normal", StringComparison.OrdinalIgnoreCase) &&
                existingFlag != "-")
            {
                return existingFlag;
            }

            // 8. If no normal range or unit exists, default to "-"
            if (string.IsNullOrWhiteSpace(normal) && string.IsNullOrWhiteSpace(valLower))
            {
                return "-";
            }

            return "Normal";
        }
    }
}
