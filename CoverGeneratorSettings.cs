using Playnite.SDK;
using System.Collections.Generic;

namespace CoverGenerator
{
    public enum OutputRatio { None, Square, ThreeFour, NineSixteen }
    public enum LogoColorMode { Original, Grayscale, White, Black, PreserveRed, DominantColor }
    public enum LogoSizeMode { Fixed, FillWidth, Margin10Percent }
    public enum LogoPickMode { First, Second, Third, Random }

    public class CoverGeneratorSettings : ObservableObject, ISettings
    {
        private readonly CoverGeneratorPlugin plugin;
        private bool autoProcess = true;
        private string backgroundPath = string.Empty;
        private string steamGridDbApiKey = string.Empty;
        private string customLogoPath = string.Empty;
        private bool preferCustomLogo = false;
        private bool useEmlLogo = true;
        private OutputRatio ratio = OutputRatio.None;
        private bool landscape = false;
        private LogoColorMode colorMode = LogoColorMode.Grayscale;
        private LogoSizeMode sizeMode = LogoSizeMode.Fixed;
        private LogoPickMode logoPick = LogoPickMode.First;
        private double dominantTolerance = 25.0;

        public bool AutoProcess { get => autoProcess; set => SetValue(ref autoProcess, value); }
        public string BackgroundPath { get => backgroundPath; set => SetValue(ref backgroundPath, value); }
        public string SteamGridDbApiKey { get => steamGridDbApiKey; set => SetValue(ref steamGridDbApiKey, value); }
        public string CustomLogoPath { get => customLogoPath; set => SetValue(ref customLogoPath, value); }
        public bool PreferCustomLogo { get => preferCustomLogo; set => SetValue(ref preferCustomLogo, value); }
        public bool UseEmlLogo { get => useEmlLogo; set => SetValue(ref useEmlLogo, value); }
        public OutputRatio Ratio { get => ratio; set => SetValue(ref ratio, value); }
        public bool Landscape { get => landscape; set => SetValue(ref landscape, value); }
        public LogoColorMode ColorMode { get => colorMode; set => SetValue(ref colorMode, value); }
        public LogoSizeMode SizeMode { get => sizeMode; set => SetValue(ref sizeMode, value); }
        public LogoPickMode LogoPick { get => logoPick; set => SetValue(ref logoPick, value); }
        public double DominantTolerance { get => dominantTolerance; set => SetValue(ref dominantTolerance, value); }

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
                UseEmlLogo = saved.UseEmlLogo;
                Ratio = saved.Ratio;
                Landscape = saved.Landscape;
                ColorMode = saved.ColorMode;
                SizeMode = saved.SizeMode;
                LogoPick = saved.LogoPick;
                DominantTolerance = saved.DominantTolerance;
            }
        }

        public void BeginEdit() { }
        public void CancelEdit() { }
        public void EndEdit() { plugin?.SavePluginSettings(this); }
        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            if (string.IsNullOrWhiteSpace(BackgroundPath))
                errors.Add("Background image path is required.");
            return errors.Count == 0;
        }
    }
}
