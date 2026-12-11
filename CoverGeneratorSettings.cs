using Playnite.SDK;
using System.Collections.Generic;

namespace CoverGenerator
{
    public enum OutputRatio { None, Square, ThreeFour, NineSixteen }

    public class CoverGeneratorSettings : ObservableObject, ISettings
    {
        private readonly CoverGeneratorPlugin plugin;
        private bool autoProcess = true;
        private string backgroundPath = string.Empty;
        private string steamGridDbApiKey = string.Empty;
        private string customLogoPath = string.Empty;
        private bool preferCustomLogo = false;
        private OutputRatio ratio = OutputRatio.None;
        private bool landscape = false;

        public bool AutoProcess { get => autoProcess; set => SetValue(ref autoProcess, value); }
        public string BackgroundPath { get => backgroundPath; set => SetValue(ref backgroundPath, value); }
        public string SteamGridDbApiKey { get => steamGridDbApiKey; set => SetValue(ref steamGridDbApiKey, value); }
        public string CustomLogoPath { get => customLogoPath; set => SetValue(ref customLogoPath, value); }
        public bool PreferCustomLogo { get => preferCustomLogo; set => SetValue(ref preferCustomLogo, value); }
        public OutputRatio Ratio { get => ratio; set => SetValue(ref ratio, value); }
        public bool Landscape { get => landscape; set => SetValue(ref landscape, value); }

        public CoverGeneratorSettings() { }

        public CoverGeneratorSettings(CoverGeneratorPlugin plugin)
        {
            this.plugin = plugin;
            var saved = plugin.LoadPluginSettings<CoverGeneratorSettings>();
            if (saved != null)
            {
                AutoProcess = saved.AutoProcess;
                BackgroundPath = saved.BackgroundPath;
                SteamGridDbApiKey = saved.SteamGridDbApiKey;
                CustomLogoPath = saved.CustomLogoPath;
                PreferCustomLogo = saved.PreferCustomLogo;
                Ratio = saved.Ratio;
                Landscape = saved.Landscape;
            }
        }

        public void BeginEdit() { }
        public void CancelEdit() { }
        public void EndEdit()
        {
            plugin?.SavePluginSettings(this);
        }
        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            if (string.IsNullOrWhiteSpace(BackgroundPath))
                errors.Add("Background image path is required.");
            return errors.Count == 0;
        }
    }
}
