using ImageMagick;
using Newtonsoft.Json.Linq;
using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace CoverGenerator
{
    public static class CoverGeneratorCore
    {
        private static readonly HttpClient http = new HttpClient();
        private static readonly SemaphoreSlim gate = new SemaphoreSlim(4);

        public static async Task GenerateAsync(Game game, CoverGeneratorSettings settings, IPlayniteAPI api, LogoColorMode? colorOverride = null)
        {
            await gate.WaitAsync();
            try
            {
                await GenerateInternalAsync(game, settings, api, colorOverride);
            }
            finally
            {
                gate.Release();
            }
        }

        private static async Task GenerateInternalAsync(Game game, CoverGeneratorSettings settings, IPlayniteAPI api, LogoColorMode? colorOverride)
        {
            if (game == null)
                return;

            if (string.IsNullOrWhiteSpace(settings.BackgroundPath) || !File.Exists(settings.BackgroundPath))
            {
                api.Notifications.Add(new NotificationMessage(
                    $"CoverGen_NoBg_{game.Id}",
                    $"Background image not set or not found for {game.Name}.",
                    NotificationType.Error));
                return;
            }

            string tempLogo = null;
            try
            {
                string logoPath = null;

                string emlLogoPath = Path.Combine(
                    api.Paths.ConfigurationPath, "ExtraMetadata", "games", game.Id.ToString(), "Logo.png");
                bool emlExists = settings.UseEmlLogo && File.Exists(emlLogoPath);

                if (settings.PreferCustomLogo && !string.IsNullOrWhiteSpace(settings.CustomLogoPath) && File.Exists(settings.CustomLogoPath))
                {
                    logoPath = settings.CustomLogoPath;
                }
                else if (emlExists)
                {
                    logoPath = emlLogoPath;
                }
                else if (!string.IsNullOrWhiteSpace(settings.SteamGridDbApiKey))
                {
                    tempLogo = await DownloadLogoFromSgdb(game.Name, settings.SteamGridDbApiKey, settings.LogoPick, api);
                    logoPath = tempLogo;
                }

                if (string.IsNullOrEmpty(logoPath) && !string.IsNullOrWhiteSpace(settings.CustomLogoPath) && File.Exists(settings.CustomLogoPath))
                    logoPath = settings.CustomLogoPath;

                if (string.IsNullOrEmpty(logoPath) || !File.Exists(logoPath))
                {
                    api.Notifications.Add(new NotificationMessage(
                        $"CoverGen_NoLogo_{game.Id}",
                        $"No logo found for {game.Name}.",
                        NotificationType.Warning));
                }

                using (var bg = new MagickImage(settings.BackgroundPath))
                {
                    int targetW, targetH;

                    if (settings.Ratio == OutputRatio.None)
                    {
                        targetW = (int)bg.Width;
                        targetH = (int)bg.Height;
                    }
                    else
                    {
                        GetTargetSize(settings.Ratio, settings.Landscape, out targetW, out targetH);
                        var geo = new MagickGeometry(targetW, targetH) { FillArea = true };
                        bg.Resize(geo);
                        bg.Crop(targetW, targetH, Gravity.Center);
                        bg.RePage();
                    }

                    if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
                    {
                        using (var logo = new MagickImage(logoPath))
                        {
                            var effectiveColor = colorOverride ?? settings.ColorMode;
                            ApplyColorMode(logo, effectiveColor, settings.DominantTolerance);

                            if (settings.SizeMode == LogoSizeMode.FillWidth)
                            {
                                double scaleW = (double)targetW / logo.Width;
                                logo.Resize((int)targetW, (int)(logo.Height * scaleW));
                            }
                            else if (settings.SizeMode == LogoSizeMode.Margin10Percent)
                            {
                                double maxW = targetW * 0.8;
                                double maxH = targetH * 0.8;
                                double scale = Math.Min(maxW / logo.Width, maxH / logo.Height);
                                if (scale < 1.0)
                                    logo.Resize((int)(logo.Width * scale), (int)(logo.Height * scale));
                            }
                            else
                            {
                                double shorterSide = Math.Min(targetW, targetH);
                                double maxLogoDim = shorterSide * 0.6;
                                double logoMax = Math.Max(logo.Width, logo.Height);
                                double scale = maxLogoDim / logoMax;
                                if (scale < 1.0)
                                    logo.Resize((int)(logo.Width * scale), (int)(logo.Height * scale));
                            }

                            bg.Composite(logo, Gravity.Center, CompositeOperator.Over);
                        }
                    }

                    string tempOutput = Path.Combine(Path.GetTempPath(), $"cover_{game.Id}.png");
                    bg.Write(tempOutput);

                    if (!File.Exists(tempOutput))
                        return;

                    if (!string.IsNullOrEmpty(game.CoverImage))
                        api.Database.RemoveFile(game.CoverImage);

                    game.CoverImage = api.Database.AddFile(tempOutput, game.Id);
                    api.Database.Games.Update(game);

                    try { File.Delete(tempOutput); } catch { }
                }
            }
            catch (Exception ex)
            {
                api.Notifications.Add(new NotificationMessage(
                    $"CoverGen_{game.Id}",
                    $"Cover generation failed for {game.Name}: {ex.Message}",
                    NotificationType.Error));
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempLogo) && File.Exists(tempLogo))
                {
                    try { File.Delete(tempLogo); } catch { }
                }
            }
        }

        private static void ApplyColorMode(MagickImage logo, LogoColorMode mode, double tolerance)
        {
            switch (mode)
            {
                case LogoColorMode.Grayscale:
                    logo.ColorSpace = ColorSpace.Gray;
                    break;

                case LogoColorMode.White:
                    logo.InverseOpaque(MagickColors.Transparent, MagickColors.White);
                    break;

                case LogoColorMode.Black:
                    logo.InverseOpaque(MagickColors.Transparent, MagickColors.Black);
                    break;

                case LogoColorMode.PreserveRed:
                    ApplyPreserveRed(logo);
                    break;

                case LogoColorMode.DominantColor:
                    ApplyDominantColor(logo, tolerance);
                    break;

                case LogoColorMode.Original:
                default:
                    break;
            }
        }

        private static void ApplyPreserveRed(MagickImage logo)
        {
            using (var original = new MagickImage(logo))
            {
                logo.ColorSpace = ColorSpace.Gray;
                logo.ColorSpace = ColorSpace.sRGB;

                using (var mask = new MagickImage(MagickColors.Black, original.Width, original.Height))
                {
                    // Build a mask: white where the pixel is clearly red, black elsewhere
                    using (var red = new MagickImage(original))
                    {
                        red.Separate(Channels.Red).First().CopyTo(mask);
                    }
                    using (var green = new MagickImage(original))
                    {
                        green.Separate(Channels.Green).First();
                        mask.Composite(green, CompositeOperator.MinusSrc);
                    }
                    using (var blue = new MagickImage(original))
                    {
                        blue.Separate(Channels.Blue).First();
                        mask.Composite(blue, CompositeOperator.MinusSrc);
                    }

                    // Threshold: anything > 20 redness counts
                    mask.Threshold(new Percentage(8));

                    logo.Composite(original, CompositeOperator.SrcOver);
                    logo.Composite(original, CompositeOperator.SrcIn);
                    logo.Composite(mask, CompositeOperator.CopyAlpha);
                }
            }
        }

        private static void ApplyDominantColor(MagickImage logo, double tolerance)
        {
            using (var original = new MagickImage(logo))
            {
                // Find the dominant non-neutral color
                var histogram = original.Histogram();
                IMagickColor<ushort> dominant = null;
                ulong bestCount = 0;
                foreach (var entry in histogram)
                {
                    var c = entry.Key;
                    ushort r = c.R, g = c.G, b = c.B;
                    ushort max = Math.Max(r, Math.Max(g, b));
                    ushort min = Math.Min(r, Math.Min(g, b));
                    if (max - min < 3000) continue; // skip near-grey / near-black / near-white
                    if (entry.Value > bestCount)
                    {
                        bestCount = entry.Value;
                        dominant = c;
                    }
                }

                if (dominant == null)
                {
                    // No colored pixels found; fall back to grayscale
                    logo.ColorSpace = ColorSpace.Gray;
                    return;
                }

                logo.ColorSpace = ColorSpace.Gray;
                logo.ColorSpace = ColorSpace.sRGB;

                // Build a mask of pixels close to the dominant hue
                double tol = Math.Max(1, Math.Min(100, tolerance)) / 100.0;
                int dr = dominant.R, dg = dominant.G, db = dominant.B;

                using (var mask = new MagickImage(original))
                {
                    // Pixel-level expression: distance in RGB < tolerance * 255
                    double threshold = tol * 255.0;
                    mask.Fx($"sqrt((r-{dr})^2+(g-{dg})^2+(b-{db})^2) < {threshold} ? 1 : 0");
                }

                using (var tinted = new MagickImage(original))
                {
                    logo.Composite(tinted, CompositeOperator.SrcOver);
                    logo.Composite(mask, CompositeOperator.CopyAlpha);
                }
            }
        }

        private static void GetTargetSize(OutputRatio ratio, bool landscape, out int w, out int h)
        {
            const int baseShort = 600;
            switch (ratio)
            {
                case OutputRatio.Square:
                    w = h = baseShort; break;
                case OutputRatio.ThreeFour:
                    if (landscape) { w = 800; h = 600; }
                    else { w = 600; h = 800; }
                    break;
                case OutputRatio.NineSixteen:
                    if (landscape) { w = 1920; h = 1080; }
                    else { w = 1080; h = 1920; }
                    break;
                default:
                    w = h = baseShort; break;
            }
        }

        private static async Task<string> DownloadLogoFromSgdb(string gameName, string apiKey, LogoPickMode pickMode, IPlayniteAPI api)
        {
            try
            {
                var searchUrl = $"https://www.steamgriddb.com/api/v2/search/autocomplete/{Uri.EscapeDataString(gameName)}";
                using (var searchReq = new HttpRequestMessage(HttpMethod.Get, searchUrl))
                {
                    searchReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                    var searchResp = await http.SendAsync(searchReq);

                    if (!searchResp.IsSuccessStatusCode)
                    {
                        api.Notifications.Add(new NotificationMessage(
                            $"CoverGen_SgdbSearch_{Guid.NewGuid()}",
                            $"SteamGridDB search failed for '{gameName}': HTTP {(int)searchResp.StatusCode}",
                            NotificationType.Warning));
                        return null;
                    }

                    string searchJson = await searchResp.Content.ReadAsStringAsync();
                    var searchObj = JObject.Parse(searchJson);
                    var dataArray = searchObj["data"] as JArray;
                    if (dataArray == null || dataArray.Count == 0)
                    {
                        api.Notifications.Add(new NotificationMessage(
                            $"CoverGen_SgdbSearch_{Guid.NewGuid()}",
                            $"SteamGridDB search returned no results for '{gameName}'.",
                            NotificationType.Warning));
                        return null;
                    }
                    int gameId = dataArray[0]["id"].Value<int>();

                    var logoUrl = $"https://www.steamgriddb.com/api/v2/logos/game/{gameId}";
                    using (var logoReq = new HttpRequestMessage(HttpMethod.Get, logoUrl))
                    {
                        logoReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                        var logoResp = await http.SendAsync(logoReq);

                        if (!logoResp.IsSuccessStatusCode)
                        {
                            api.Notifications.Add(new NotificationMessage(
                                $"CoverGen_SgdbLogo_{Guid.NewGuid()}",
                                $"SteamGridDB logo fetch failed for '{gameName}': HTTP {(int)logoResp.StatusCode}",
                                NotificationType.Warning));
                            return null;
                        }

                        string logoJson = await logoResp.Content.ReadAsStringAsync();
                        var logoObj = JObject.Parse(logoJson);
                        var logos = logoObj["data"] as JArray;
                        if (logos == null || logos.Count == 0)
                        {
                            api.Notifications.Add(new NotificationMessage(
                                $"CoverGen_SgdbLogo_{Guid.NewGuid()}",
                                $"SteamGridDB has no logos for '{gameName}' (id {gameId}).",
                                NotificationType.Warning));
                            return null;
                        }

                        int pickIndex;
                        switch (pickMode)
                        {
                            case LogoPickMode.Second: pickIndex = 1; break;
                            case LogoPickMode.Third: pickIndex = 2; break;
                            case LogoPickMode.Random: pickIndex = new Random().Next(0, logos.Count); break;
                            case LogoPickMode.First:
                            default: pickIndex = 0; break;
                        }

                        if (pickIndex >= logos.Count)
                            pickIndex = logos.Count - 1;

                        string url = logos[pickIndex]["url"].Value<string>();

                        byte[] bytes = await http.GetByteArrayAsync(url);
                        string localPath = Path.Combine(Path.GetTempPath(), $"logo_{Guid.NewGuid()}.png");
                        File.WriteAllBytes(localPath, bytes);

                        try
                        {
                            using (var test = new MagickImage(localPath))
                            {
                                if (test.Width == 0 || test.Height == 0)
                                {
                                    api.Notifications.Add(new NotificationMessage(
                                        $"CoverGen_BadLogo_{Guid.NewGuid()}",
                                        $"Downloaded logo for '{gameName}' is empty.",
                                        NotificationType.Warning));
                                    try { File.Delete(localPath); } catch { }
                                    return null;
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            api.Notifications.Add(new NotificationMessage(
                                $"CoverGen_BadLogo_{Guid.NewGuid()}",
                                $"Downloaded logo for '{gameName}' is not a valid image: {ex.Message}",
                                NotificationType.Warning));
                            try { File.Delete(localPath); } catch { }
                            return null;
                        }

                        return localPath;
                    }
                }
            }
            catch (Exception ex)
            {
                api.Notifications.Add(new NotificationMessage(
                    $"CoverGen_Sgdb_{Guid.NewGuid()}",
                    $"SteamGridDB request failed for '{gameName}': {ex.Message}",
                    NotificationType.Error));
                return null;
            }
        }
    }
}
