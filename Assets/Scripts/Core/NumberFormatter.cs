using System;

namespace DamKeeper.Core
{
    /// <summary>
    /// Formats large double values into readable idle-game strings (e.g., 1.25K, 3.40M, 2.10B).
    /// </summary>
    public static class NumberFormatter
    {
        private static readonly string[] Suffixes =
        {
            "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc"
        };

        /// <summary>
        /// Formats a numeric coin/income value using standard K/M/B/T suffixes.
        /// </summary>
        public static string Format(double value, int decimalsBelowThousand = 0)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return "0";
            }

            if (value < 0)
            {
                return "-" + Format(-value, decimalsBelowThousand);
            }

            if (value < 1000.0)
            {
                return decimalsBelowThousand > 0
                    ? value.ToString("F" + decimalsBelowThousand)
                    : Math.Floor(value).ToString("F0");
            }

            int suffixIndex = 0;
            double scaled = value;
            while (scaled >= 1000.0 && suffixIndex < Suffixes.Length - 1)
            {
                scaled /= 1000.0;
                suffixIndex++;
            }

            string format = scaled >= 100.0 ? "F0" : (scaled >= 10.0 ? "F1" : "F2");
            return $"{scaled.ToString(format)}{Suffixes[suffixIndex]}";
        }

        /// <summary>
        /// Formats an income-per-second value cleanly (always showing 1 decimal below 1K).
        /// </summary>
        public static string FormatRate(double coinsPerSecond)
        {
            return Format(coinsPerSecond, 1) + "/s";
        }
    }
}
