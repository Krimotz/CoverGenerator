using Playnite.SDK;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Windows.Controls;

namespace CoverGenerator
{
    public class CoverGeneratorPlugin : GenericPlugin
    {
        public override Guid Id { get; } = Guid.Parse("b7e2a1c4-3f5d-4e8a-9c6b-1d2e3f4a5b6c");

        private CoverGeneratorSettings settings;
        private readonly IPlayniteAPI api;

        public static IPlayniteAPI Api { get; private set; }

        public CoverGeneratorPlugin(IPlayniteAPI api) : base(api)
        {
            this.api = api;
            Api = api;
            settings = new CoverGeneratorSettings(this);

            Properties = new GenericPluginProperties
            {
                HasSettings = true
            };
        }

        public override ISettings GetSettings(bool firstRunSettings) => settings;

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            return new CoverGeneratorSettingsView { DataContext = settings };
        }

        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            yield return new GameMenuItem
            {
                Description = "Generate Cover (use saved settings)",
                MenuSection = "Cover Generator",
                Action = (menuArgs) =>
                {
                    foreach (var game in menuArgs.Games)
                        _ = CoverGeneratorCore.GenerateAsync(game, settings, api, null);
                }
            };

            foreach (LogoColorMode mode in Enum.GetValues(typeof(LogoColorMode)))
            {
                var captured = mode;
                yield return new GameMenuItem
                {
                    Description = $"Generate Cover ({RatioHelper.ColorDisplayPublic(captured)})",
                    MenuSection = "Cover Generator",
                    Action = (menuArgs) =>
                    {
                        foreach (var game in menuArgs.Games)
                            _ = CoverGeneratorCore.GenerateAsync(game, settings, api, captured);
                    }
                };
            }
        }
    }
}
