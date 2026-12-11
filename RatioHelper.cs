using System;
using System.Collections.Generic;
using System.Linq;

namespace CoverGenerator
{
    public static class RatioHelper
    {
        public static List<RatioItem> RatioValues => Enum.GetValues(typeof(OutputRatio))
            .Cast<OutputRatio>()
            .Select(r => new RatioItem { Value = r, Display = DisplayName(r) })
            .ToList();

        private static string DisplayName(OutputRatio r)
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
    }

    public class RatioItem
    {
        public OutputRatio Value { get; set; }
        public string Display { get; set; }
    }
}
