using System;
using System.Collections.Generic;
using System.Linq;

namespace CoverGenerator
{
    public static class RatioHelper
    {
        public static List<RatioItem> RatioValues => Enum.GetValues(typeof(OutputRatio))
            .Cast<OutputRatio>()
            .Select(r => new RatioItem { Value = r, Display = RatioDisplay(r) })
            .ToList();

        public static List<ColorItem> ColorValues => Enum.GetValues(typeof(LogoColorMode))
            .Cast<LogoColorMode>()
            .Select(c => new ColorItem { Value = c, Display = c.ToString() })
            .ToList();

        public static List<SizeItem> SizeValues => Enum.GetValues(typeof(LogoSizeMode))
            .Cast<LogoSizeMode>()
            .Select(s => new SizeItem { Value = s, Display = SizeDisplay(s) })
            .ToList();

        public static List<LogoPickItem> LogoPickValues => Enum.GetValues(typeof(LogoPickMode))
            .Cast<LogoPickMode>()
            .Select(m => new LogoPickItem { Value = m, Display = m.ToString() })
            .ToList();

        private static string RatioDisplay(OutputRatio r)
        {
            switch (r)
            {
                case OutputRatio.None: return "Native (no crop)";
                case OutputRatio.Square: return "1:1";
                case OutputRatio.ThreeFour: return "3:4";
                case OutputRatio.NineSixteen: return "9:16";
                default: return r.ToString();
            }
        }

        private static string SizeDisplay(LogoSizeMode s)
        {
            switch (s)
            {
                case LogoSizeMode.Fixed: return "Fixed (60% shorter side)";
                case LogoSizeMode.FillWidth: return "Fill width";
                case LogoSizeMode.Margin10Percent: return "Fit with 10% margin";
                default: return s.ToString();
            }
        }
    }

    public class RatioItem { public OutputRatio Value { get; set; } public string Display { get; set; } }
    public class ColorItem { public LogoColorMode Value { get; set; } public string Display { get; set; } }
    public class SizeItem { public LogoSizeMode Value { get; set; } public string Display { get; set; } }
    public class LogoPickItem { public LogoPickMode Value { get; set; } public string Display { get; set; } }
}
