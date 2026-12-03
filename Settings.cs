using System;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace ZenExternal
{
    /// <summary>
    /// Persisted settings + keybinds. Plain key=value file so the tool stays
    /// dependency free (runs on .NET Framework 4.8 and .NET 10 alike).
    /// </summary>
    public static class Settings
    {
        public static bool EspEnabled = true;
        public static bool DrawBox = true;
        public static bool DrawName = true;
        public static bool DrawHealth = true;
        public static bool DrawDistance = true;
        public static bool DrawHeadDot = true;
        public static bool DrawSnapline = false;
        public static bool DrawSkeleton = false;
        public static bool DrawFovCircle = true;
        public static bool ShowMenu = true;

        public static float MaxDistance = 1500f;
        public static float BoxFill = 0.42f;
        public static float FeetOffset = 3.0f;

        public static bool AimbotEnabled = false;
        public static bool SilentAimEnabled = false;
        public static int AimKey = 0x06;          // Mouse5
        public static float AimFov = 260f;
        public static float AimSmooth = 2.2f;
        public static bool AimTargetHead = true;
        public static bool SilentWriteRenderCopies = false;

        public static int ColorR = 235, ColorG = 235, ColorB = 245;
        public static int AimColorR = 255, AimColorG = 80, AimColorB = 90;

        public static int MenuKey = 0x2D;    // INSERT
        public static int EspKey = 0x70;     // F1
        public static int AimbotKey = 0x71;  // F2
        public static int SilentKey = 0x72;  // F3
        public static int ExitKey = 0x23;    // END

        public static string ConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ZenExternal", "config.ini");

        /// <summary>Restores every knob to the values this build shipped with.</summary>
        public static void ResetDefaults()
        {
            EspEnabled = true;
            DrawBox = true;
            DrawName = true;
            DrawHealth = true;
            DrawDistance = true;
            DrawHeadDot = true;
            DrawSnapline = false;
            DrawSkeleton = false;
            DrawFovCircle = true;
            ShowMenu = true;

            MaxDistance = 1500f;
            BoxFill = 0.42f;
            FeetOffset = 3.0f;

            AimbotEnabled = false;
            SilentAimEnabled = false;
            AimKey = 0x06;
            AimFov = 260f;
            AimSmooth = 2.2f;
            AimTargetHead = true;
            SilentWriteRenderCopies = false;

            ColorR = 235; ColorG = 235; ColorB = 245;
            AimColorR = 255; AimColorG = 80; AimColorB = 90;
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(ConfigPath))
                    return;

                foreach (var line in File.ReadAllLines(ConfigPath))
                {
                    var trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed[0] == '#')
                        continue;

                    var split = trimmed.IndexOf('=');
                    if (split <= 0)
                        continue;

                    var key = trimmed.Substring(0, split).Trim();
                    var value = trimmed.Substring(split + 1).Trim();
                    var field = typeof(Settings).GetField(key, BindingFlags.Public | BindingFlags.Static);
                    if (field == null)
                        continue;

                    try
                    {
                        if (field.FieldType == typeof(bool))
                            field.SetValue(null, value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase));
                        else if (field.FieldType == typeof(int))
                            field.SetValue(null, int.Parse(value, CultureInfo.InvariantCulture));
                        else if (field.FieldType == typeof(float))
                            field.SetValue(null, float.Parse(value, CultureInfo.InvariantCulture));
                    }
                    catch
                    {
                        // keep the default for this key
                    }
                }
            }
            catch
            {
                // unreadable config, keep defaults
            }
        }

        public static void Save()
        {
            try
            {
                var dir = Path.GetDirectoryName(ConfigPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                using (var writer = new StreamWriter(ConfigPath, false))
                {
                    writer.WriteLine("# zen external config");
                    foreach (var field in typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Static))
                    {
                        if (field.Name == "ConfigPath")
                            continue;

                        object value = field.GetValue(null);
                        string text;
                        if (field.FieldType == typeof(bool))
                            text = (bool)value ? "1" : "0";
                        else
                            text = Convert.ToString(value, CultureInfo.InvariantCulture);

                        writer.WriteLine(field.Name + "=" + text);
                    }
                }
            }
            catch
            {
                // ignore
            }
        }
    }
}
