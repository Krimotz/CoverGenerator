using Playnite.SDK;
using System.Collections.Generic;

namespace CoverGenerator
{
    public enum OutputRatio { Square, ThreeFour, NineSixteen }

    public class CoverGeneratorSettings : ISettings
    {
        public bool AutoProcess { get; set; } = false;
        public string BackgroundPath { get; set; } = string.Empty;
        public string SteamGridDbApiKey { get; set; } = string.Empty;
        public string CustomLogoPath { get; set; } = string.Empty;
        public bool PreferCustomLogo { get; set; } = false;
        public OutputRatio Ratio { get; set; } = OutputRatio.Square;
        public bool Landscape { get; set; } = false;

        public void BeginEdit() { }
        public void CancelEdit() { }
        public void EndEdit() { }
        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            if (string.IsNullOrWhiteSpace(BackgroundPath))
                errors.Add("Background image path is required.");
            return errors.Count == 0;
        }
    }
}