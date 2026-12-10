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

        public CoverGeneratorPlugin(IPlayniteAPI api) : base(api)
        {
            this.api = api;
            settings = LoadPluginSettings<CoverGeneratorSettings>() ?? new CoverGeneratorSettings();
        }

        public override ISettings GetSettings(bool firstRunSettings) => settings;

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            return new CoverGeneratorSettingsView { DataContext = settings };
        }

        public override void OnLibraryUpdated()
        {
            if (!settings.AutoProcess) return;
            foreach (var game in api.Database.Games)
            {
                if (string.IsNullOrEmpty(game.CoverImage))
                {
                    _ = CoverGeneratorCore.GenerateAsync(game, settings, api);
                }
            }
        }

        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            yield return new GameMenuItem
            {
                Description = "Generate Cover",
                MenuSection = "Cover Generator",
                Action = (menuArgs) =>
                {
                    foreach (var game in menuArgs.Games)
                    {
                        _ = CoverGeneratorCore.GenerateAsync(game, settings, api);
                    }
                }
            };
        }
    }
}
