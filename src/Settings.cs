using System;
using System.Globalization;
using System.IO;

namespace KeyPaw
{
    internal sealed class Settings
    {
        internal const int MinWidth = 96, MaxWidth = 720;
        internal static readonly int[] Widths = { 160, 380, 520 };
        private static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KeyPaw");
        private static readonly string SettingsFile = Path.Combine(Folder, "settings.txt");
        internal int SizeIndex = 1;
        internal bool Topmost = true;
        internal bool ShowKeyBubbles = true;
        internal bool ShowStats = true;
        internal int CatIndex;
        internal int PhotoSkinIndex;
        internal int ThemeIndex;
        internal int EquipmentIndex;
        internal bool Glasses;
        internal bool Headphones;
        internal int? CustomWidth;
        internal int WindowOpacity = 100;
        internal bool PhotoStyle = true;
        internal int DisplayWidth { get { return CustomWidth.GetValueOrDefault(Widths[SizeIndex]); } }
        internal int? X;
        internal int? Y;

        internal static Settings Load()
        {
            var settings = new Settings();
            try
            {
                string[] values = File.ReadAllLines(SettingsFile);
                if (values.Length >= 4)
                {
                    settings.SizeIndex = Option(values, 0, Widths.Length, settings.SizeIndex);
                    settings.Topmost = Flag(values, 1, settings.Topmost);
                    settings.X = Number(values, 2);
                    settings.Y = Number(values, 3);
                    settings.ShowKeyBubbles = Flag(values, 4, settings.ShowKeyBubbles);
                    settings.ShowStats = Flag(values, 5, settings.ShowStats);
                    settings.CatIndex = Option(values, 6, PetCostume.Names.Length, settings.CatIndex);
                    settings.ThemeIndex = Option(values, 7, PetTheme.All.Length, settings.ThemeIndex);
                    settings.EquipmentIndex = Option(values, 8, DeskEquipment.Names.Length, settings.EquipmentIndex);
                    settings.Glasses = Flag(values, 9, settings.Glasses);
                    settings.Headphones = Flag(values, 10, settings.Headphones);
                    int width = Number(values, 11).GetValueOrDefault();
                    if (width >= MinWidth && width <= MaxWidth)
                        settings.CustomWidth = width;
                    settings.WindowOpacity = Option(values, 12, 101, settings.WindowOpacity);
                    settings.PhotoStyle = Flag(values, 13, settings.PhotoStyle);
                    settings.PhotoSkinIndex = Option(values, 14, PhotoSkin.Names.Length, 0);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return settings;
        }

        internal void Save()
        {
            string temporary = SettingsFile + ".tmp";
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllLines(temporary, new[]
                {
                    SizeIndex.ToString(CultureInfo.InvariantCulture), Topmost.ToString(),
                    X.HasValue ? X.Value.ToString(CultureInfo.InvariantCulture) : "",
                    Y.HasValue ? Y.Value.ToString(CultureInfo.InvariantCulture) : "",
                    ShowKeyBubbles.ToString(), ShowStats.ToString(), CatIndex.ToString(CultureInfo.InvariantCulture),
                    ThemeIndex.ToString(CultureInfo.InvariantCulture), EquipmentIndex.ToString(CultureInfo.InvariantCulture),
                    Glasses.ToString(), Headphones.ToString(),
                    CustomWidth.HasValue ? CustomWidth.Value.ToString(CultureInfo.InvariantCulture) : "",
                    WindowOpacity.ToString(CultureInfo.InvariantCulture), PhotoStyle.ToString(),
                    PhotoSkinIndex.ToString(CultureInfo.InvariantCulture)
                });
                if (File.Exists(SettingsFile))
                    File.Replace(temporary, SettingsFile, null);
                else
                    File.Move(temporary, SettingsFile);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static int? Number(string[] lines, int index)
        {
            int parsed;
            return index < lines.Length && int.TryParse(lines[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)
                ? (int?)parsed : null;
        }

        private static int Option(string[] lines, int index, int limit, int fallback)
        {
            int value = Number(lines, index).GetValueOrDefault(fallback);
            return value >= 0 && value < limit ? value : fallback;
        }

        private static bool Flag(string[] lines, int index, bool fallback)
        {
            bool value;
            return index < lines.Length && bool.TryParse(lines[index], out value) ? value : fallback;
        }
    }
}
