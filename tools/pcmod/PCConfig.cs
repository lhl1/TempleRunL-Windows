using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace TempleRunPCMod
{
    public enum WindowModeType
    {
        Windowed = 0,
        Borderless = 1,
        Fullscreen = 2
    }

    public enum AspectModeType
    {
        AdaptiveWidescreen = 0,
        Classic9x16 = 1
    }

    public enum ControlAction
    {
        Jump,
        JumpAlt,
        Slide,
        SlideAlt,
        Left,
        LeftAlt,
        Right,
        RightAlt,
        TiltLeft,
        TiltLeftAlt,
        TiltRight,
        TiltRightAlt,
        AngelWings,
        AngelWingsAlt,
        Pause,
        QuickRestart,
        RestartFromIntro,
        FreeCamera,
        Fullscreen,
        Screenshot,
        OpenMenu,
        Mute
    }

    public sealed class PCConfig
    {
        public const string AppVersion = "v1.3.0";
        public const string AppAuthor = "LHL";
        public string Language = "zh";
        public string GameLanguage = "en";

        // Display & Graphics
        public WindowModeType WindowMode = WindowModeType.Windowed;
        public int WindowWidth = 540;
        public int WindowHeight = 960;
        public AspectModeType AspectMode = AspectModeType.AdaptiveWidescreen;
        public bool VSync = true;
        public int TargetFPS = 60;
        public int MSAA = 4;
        public bool Anisotropic = true;
        public float CameraFOV = 50f;
        public bool AlwaysOnTop = false;

        // Controls
        public Dictionary<ControlAction, KeyCode> Keys = new Dictionary<ControlAction, KeyCode>();
        public float TiltSensitivity = 1.0f;
        public bool EnableMouseSwipe = true;
        public bool EnableGamepad = true;
        public bool SeparateTurnAndTilt = true;
        public float MouseScrollSpeed = 1.8f;

        // Audio & Experience
        public bool MasterMuted = false;
        public bool PauseOnFocusLoss = true;
        public bool MuteInBackground = true;
        public bool SkipIntroCamera = false;
        public bool ShowFpsHud = false;
        public bool ShowKeyHints = true;
        public bool ShowCornerMenuButton = true;

        // v1.9.4 Gameplay Features
        public bool EnableSaveMe = true;
        public bool EnableMilestones = true;
        public bool EnableSpawnMegaCoin = true;
        public bool EnableSpawnMagnet = true;
        public bool EnableSpawnInvisibility = true;
        public bool EnableSpawnBoost = true;
        public string LastFreeSaveDate = "";
        public string LastDailyRewardDate = "";
        public string LastDoubleCoinDate = "";
        public int DoubleCoinsUsedToday = 0;

        private string m_iniPath;

        public string IniPath
        {
            get { return m_iniPath; }
        }

        public PCConfig()
        {
            Language = "zh";
            GameLanguage = "en";
            ResetKeyBindings();
            ResolveIniPath();
        }

        private void ResolveIniPath()
        {
            try
            {
                string exeDir = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                if (Directory.Exists(exeDir))
                {
                    m_iniPath = Path.Combine(exeDir, "TempleRunPC.ini");
                    return;
                }
            }
            catch {}
            m_iniPath = Path.Combine(Application.persistentDataPath, "TempleRunPC.ini");
        }

        public static string GetExecutableDirectory()
        {
            try
            {
                return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            }
            catch
            {
                return Application.persistentDataPath;
            }
        }

        public KeyCode GetKey(ControlAction action)
        {
            KeyCode k;
            if (Keys.TryGetValue(action, out k)) return k;
            return KeyCode.None;
        }

        public void SetKey(ControlAction action, KeyCode key)
        {
            Keys[action] = key;
        }

        public bool IsKeyBoundAnywhere(KeyCode kc)
        {
            if (kc == KeyCode.None) return false;
            foreach (KeyValuePair<ControlAction, KeyCode> kv in Keys)
            {
                if (kv.Value == kc) return true;
            }
            return false;
        }

        public ControlAction? ClearDuplicateKey(ControlAction target, KeyCode newKey)
        {
            if (newKey == KeyCode.None) return null;
            List<ControlAction> toClear = new List<ControlAction>();
            foreach (KeyValuePair<ControlAction, KeyCode> kv in Keys)
            {
                if (kv.Key != target && kv.Value == newKey)
                {
                    toClear.Add(kv.Key);
                }
            }
            if (toClear.Count == 0) return null;
            for (int i = 0; i < toClear.Count; i++)
            {
                Keys[toClear[i]] = KeyCode.None;
            }
            return toClear[0];
        }

        public void ApplyKeyPreset(int presetIndex)
        {
            if (presetIndex == 1)
            {
                // Classic combined turn + tilt
                SeparateTurnAndTilt = false;
                Keys[ControlAction.Jump] = KeyCode.W;
                Keys[ControlAction.JumpAlt] = KeyCode.UpArrow;
                Keys[ControlAction.Slide] = KeyCode.S;
                Keys[ControlAction.SlideAlt] = KeyCode.DownArrow;
                Keys[ControlAction.Left] = KeyCode.A;
                Keys[ControlAction.LeftAlt] = KeyCode.LeftArrow;
                Keys[ControlAction.Right] = KeyCode.D;
                Keys[ControlAction.RightAlt] = KeyCode.RightArrow;
                Keys[ControlAction.TiltLeft] = KeyCode.Q;
                Keys[ControlAction.TiltLeftAlt] = KeyCode.Z;
                Keys[ControlAction.TiltRight] = KeyCode.E;
                Keys[ControlAction.TiltRightAlt] = KeyCode.X;
                Keys[ControlAction.AngelWings] = KeyCode.F;
                Keys[ControlAction.AngelWingsAlt] = KeyCode.None;
            }
            else if (presetIndex == 2)
            {
                // Two-hand split: Arrow keys turn/jump/slide + A/D (or Q/E) tilt
                SeparateTurnAndTilt = true;
                Keys[ControlAction.Jump] = KeyCode.UpArrow;
                Keys[ControlAction.JumpAlt] = KeyCode.Space;
                Keys[ControlAction.Slide] = KeyCode.DownArrow;
                Keys[ControlAction.SlideAlt] = KeyCode.LeftControl;
                Keys[ControlAction.Left] = KeyCode.LeftArrow;
                Keys[ControlAction.LeftAlt] = KeyCode.None;
                Keys[ControlAction.Right] = KeyCode.RightArrow;
                Keys[ControlAction.RightAlt] = KeyCode.None;
                Keys[ControlAction.TiltLeft] = KeyCode.A;
                Keys[ControlAction.TiltLeftAlt] = KeyCode.Q;
                Keys[ControlAction.TiltRight] = KeyCode.D;
                Keys[ControlAction.TiltRightAlt] = KeyCode.E;
                Keys[ControlAction.AngelWings] = KeyCode.F;
                Keys[ControlAction.AngelWingsAlt] = KeyCode.RightShift;
            }
            else if (presetIndex == 3)
            {
                // Left-hand ergonomics: Space jump, Ctrl/S slide, A/D turn, Q/E tilt
                SeparateTurnAndTilt = true;
                Keys[ControlAction.Jump] = KeyCode.Space;
                Keys[ControlAction.JumpAlt] = KeyCode.W;
                Keys[ControlAction.Slide] = KeyCode.LeftControl;
                Keys[ControlAction.SlideAlt] = KeyCode.S;
                Keys[ControlAction.Left] = KeyCode.A;
                Keys[ControlAction.LeftAlt] = KeyCode.None;
                Keys[ControlAction.Right] = KeyCode.D;
                Keys[ControlAction.RightAlt] = KeyCode.None;
                Keys[ControlAction.TiltLeft] = KeyCode.Q;
                Keys[ControlAction.TiltLeftAlt] = KeyCode.Z;
                Keys[ControlAction.TiltRight] = KeyCode.E;
                Keys[ControlAction.TiltRightAlt] = KeyCode.C;
                Keys[ControlAction.AngelWings] = KeyCode.F;
                Keys[ControlAction.AngelWingsAlt] = KeyCode.LeftShift;
            }
            else
            {
                // Preset 0 (Default Split): A/D turn, Q/E tilt
                SeparateTurnAndTilt = true;
                Keys[ControlAction.Jump] = KeyCode.W;
                Keys[ControlAction.JumpAlt] = KeyCode.UpArrow;
                Keys[ControlAction.Slide] = KeyCode.S;
                Keys[ControlAction.SlideAlt] = KeyCode.DownArrow;
                Keys[ControlAction.Left] = KeyCode.A;
                Keys[ControlAction.LeftAlt] = KeyCode.LeftArrow;
                Keys[ControlAction.Right] = KeyCode.D;
                Keys[ControlAction.RightAlt] = KeyCode.RightArrow;
                Keys[ControlAction.TiltLeft] = KeyCode.Q;
                Keys[ControlAction.TiltLeftAlt] = KeyCode.Z;
                Keys[ControlAction.TiltRight] = KeyCode.E;
                Keys[ControlAction.TiltRightAlt] = KeyCode.X;
                Keys[ControlAction.AngelWings] = KeyCode.F;
                Keys[ControlAction.AngelWingsAlt] = KeyCode.None;
            }
        }

        public void ResetKeyBindings()
        {
            Keys.Clear();
            ApplyKeyPreset(0);
            Keys[ControlAction.Pause] = KeyCode.P;
            Keys[ControlAction.QuickRestart] = KeyCode.R;
            Keys[ControlAction.RestartFromIntro] = KeyCode.F5;
            Keys[ControlAction.FreeCamera] = KeyCode.F2;
            Keys[ControlAction.Fullscreen] = KeyCode.F11;
            Keys[ControlAction.Screenshot] = KeyCode.F12;
            Keys[ControlAction.OpenMenu] = KeyCode.F1;
            Keys[ControlAction.Mute] = KeyCode.M;
        }

        public void ResetWindowDefaults()
        {
            WindowMode = WindowModeType.Windowed;
            WindowWidth = 540;
            WindowHeight = 960;
            AspectMode = AspectModeType.AdaptiveWidescreen;
        }

        public void ResetQualityDefaults()
        {
            VSync = true;
            TargetFPS = 60;
            MSAA = 4;
            Anisotropic = true;
            CameraFOV = 50f;
            AlwaysOnTop = false;
        }

        public void ResetInputOptionsDefaults()
        {
            TiltSensitivity = 1.0f;
            EnableMouseSwipe = true;
            EnableGamepad = true;
            SeparateTurnAndTilt = true;
            MouseScrollSpeed = 1.8f;
        }

        public void ResetWindowsUxDefaults()
        {
            PauseOnFocusLoss = true;
            MuteInBackground = true;
            SkipIntroCamera = false;
            ShowFpsHud = false;
            ShowKeyHints = true;
            ShowCornerMenuButton = true;
            Language = "zh";
            GameLanguage = "en";
        }

        public void ResetV194Defaults()
        {
            EnableSaveMe = true;
            EnableMilestones = true;
            EnableSpawnMegaCoin = true;
            EnableSpawnMagnet = true;
            EnableSpawnInvisibility = true;
            EnableSpawnBoost = true;
        }

        public void ResetAllDefaults()
        {
            ResetWindowDefaults();
            ResetQualityDefaults();
            ResetInputOptionsDefaults();
            MasterMuted = false;
            ResetWindowsUxDefaults();
            ResetV194Defaults();
            ResetKeyBindings();
        }

        public static PCConfig Load()
        {
            PCConfig cfg = new PCConfig();
            try
            {
                if (!File.Exists(cfg.m_iniPath))
                {
                    return cfg;
                }
                string[] lines = File.ReadAllLines(cfg.m_iniPath, Encoding.UTF8);
                string section = "";
                for (int i = 0; i < lines.Length; i++)
                {
                    string raw = lines[i].Trim();
                    if (raw.Length == 0 || raw.StartsWith(";") || raw.StartsWith("#")) continue;
                    if (raw.StartsWith("[") && raw.EndsWith("]"))
                    {
                        section = raw.Substring(1, raw.Length - 2).Trim();
                        continue;
                    }
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = raw.Substring(0, eq).Trim();
                    string v = raw.Substring(eq + 1).Trim();
                    cfg.ApplyIniPair(section, k, v);
                }
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] Config load fallback: " + ex.Message);
            }
            return cfg;
        }

        private void ApplyIniPair(string section, string k, string v)
        {
            if (section == "System" || section == "")
            {
                if (k == "Language" && (v == "zh" || v == "en")) Language = v;
                else if (k == "GameLanguage" && (v == "zh" || v == "en")) GameLanguage = v;
            }
            else if (section == "Display")
            {
                if (k == "WindowMode") WindowMode = ParseEnum<WindowModeType>(v, WindowMode);
                else if (k == "WindowWidth") WindowWidth = Mathf.Clamp(ParseInt(v, 540), 360, 7680);
                else if (k == "WindowHeight") WindowHeight = Mathf.Clamp(ParseInt(v, 960), 480, 4320);
                else if (k == "AspectMode") AspectMode = ParseEnum<AspectModeType>(v, AspectMode);
                else if (k == "VSync") VSync = ParseBool(v, VSync);
                else if (k == "TargetFPS") TargetFPS = ParseInt(v, TargetFPS);
                else if (k == "MSAA")
                {
                    int m = ParseInt(v, 4);
                    MSAA = (m == 0 || m == 2 || m == 4 || m == 8) ? m : 4;
                }
                else if (k == "Anisotropic") Anisotropic = ParseBool(v, Anisotropic);
                else if (k == "CameraFOV") CameraFOV = Mathf.Clamp(ParseFloat(v, 50f), 40f, 75f);
                else if (k == "AlwaysOnTop") AlwaysOnTop = ParseBool(v, AlwaysOnTop);
            }
            else if (section == "Input")
            {
                if (k == "TiltSensitivity") TiltSensitivity = Mathf.Clamp(ParseFloat(v, 1.0f), 0.4f, 2.5f);
                else if (k == "EnableMouseSwipe") EnableMouseSwipe = ParseBool(v, EnableMouseSwipe);
                else if (k == "EnableGamepad") EnableGamepad = ParseBool(v, EnableGamepad);
                else if (k == "SeparateTurnAndTilt") SeparateTurnAndTilt = ParseBool(v, SeparateTurnAndTilt);
                else if (k == "MouseScrollSpeed") MouseScrollSpeed = Mathf.Clamp(ParseFloat(v, 1.8f), 0.2f, 5.0f);
            }
            else if (section == "Keys")
            {
                try
                {
                    ControlAction act = (ControlAction)Enum.Parse(typeof(ControlAction), k, true);
                    KeyCode kc = (KeyCode)Enum.Parse(typeof(KeyCode), v, true);
                    Keys[act] = kc;
                }
                catch {}
            }
            else if (section == "Experience")
            {
                if (k == "MasterMuted") MasterMuted = ParseBool(v, MasterMuted);
                else if (k == "PauseOnFocusLoss") PauseOnFocusLoss = ParseBool(v, PauseOnFocusLoss);
                else if (k == "MuteInBackground") MuteInBackground = ParseBool(v, MuteInBackground);
                else if (k == "SkipIntroCamera") SkipIntroCamera = ParseBool(v, SkipIntroCamera);
                else if (k == "ShowFpsHud") ShowFpsHud = ParseBool(v, ShowFpsHud);
                else if (k == "ShowKeyHints") ShowKeyHints = ParseBool(v, ShowKeyHints);
                else if (k == "ShowCornerMenuButton") ShowCornerMenuButton = ParseBool(v, ShowCornerMenuButton);
            }
            else if (section == "Gameplay")
            {
                if (k == "EnableSaveMe") EnableSaveMe = ParseBool(v, EnableSaveMe);
                else if (k == "EnableMilestones") EnableMilestones = ParseBool(v, EnableMilestones);
                else if (k == "EnableSpawnMegaCoin") EnableSpawnMegaCoin = ParseBool(v, EnableSpawnMegaCoin);
                else if (k == "EnableSpawnMagnet") EnableSpawnMagnet = ParseBool(v, EnableSpawnMagnet);
                else if (k == "EnableSpawnInvisibility") EnableSpawnInvisibility = ParseBool(v, EnableSpawnInvisibility);
                else if (k == "EnableSpawnBoost") EnableSpawnBoost = ParseBool(v, EnableSpawnBoost);
            }
            else if (section == "Progress")
            {
                if (k == "LastFreeSaveDate") LastFreeSaveDate = v;
                else if (k == "LastDailyRewardDate") LastDailyRewardDate = v;
                else if (k == "LastDoubleCoinDate") LastDoubleCoinDate = v;
                else if (k == "DoubleCoinsUsedToday") DoubleCoinsUsedToday = Mathf.Clamp(ParseInt(v, DoubleCoinsUsedToday), 0, 99);
            }
        }

        public void Save()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; Temple Run Windows Edition " + AppVersion + " by " + AppAuthor + " Configuration");
            sb.AppendLine("[System]");
            sb.AppendLine("Author=" + AppAuthor);
            sb.AppendLine("Version=" + AppVersion);
            sb.AppendLine("Language=" + Language);
            sb.AppendLine("GameLanguage=" + GameLanguage);
            sb.AppendLine();

            sb.AppendLine("[Display]");
            sb.AppendLine("WindowMode=" + WindowMode);
            sb.AppendLine("WindowWidth=" + WindowWidth);
            sb.AppendLine("WindowHeight=" + WindowHeight);
            sb.AppendLine("AspectMode=" + AspectMode);
            sb.AppendLine("VSync=" + (VSync ? "true" : "false"));
            sb.AppendLine("TargetFPS=" + TargetFPS);
            sb.AppendLine("MSAA=" + MSAA);
            sb.AppendLine("Anisotropic=" + (Anisotropic ? "true" : "false"));
            sb.AppendLine("CameraFOV=" + CameraFOV.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine("AlwaysOnTop=" + (AlwaysOnTop ? "true" : "false"));
            sb.AppendLine();

            sb.AppendLine("[Input]");
            sb.AppendLine("TiltSensitivity=" + TiltSensitivity.ToString("0.00", CultureInfo.InvariantCulture));
            sb.AppendLine("EnableMouseSwipe=" + (EnableMouseSwipe ? "true" : "false"));
            sb.AppendLine("EnableGamepad=" + (EnableGamepad ? "true" : "false"));
            sb.AppendLine("SeparateTurnAndTilt=" + (SeparateTurnAndTilt ? "true" : "false"));
            sb.AppendLine("MouseScrollSpeed=" + MouseScrollSpeed.ToString("0.00", CultureInfo.InvariantCulture));
            sb.AppendLine();

            sb.AppendLine("[Keys]");
            Array actions = Enum.GetValues(typeof(ControlAction));
            for (int i = 0; i < actions.Length; i++)
            {
                ControlAction act = (ControlAction)actions.GetValue(i);
                sb.AppendLine(act.ToString() + "=" + GetKey(act).ToString());
            }
            sb.AppendLine();

            sb.AppendLine("[Experience]");
            sb.AppendLine("MasterMuted=" + (MasterMuted ? "true" : "false"));
            sb.AppendLine("PauseOnFocusLoss=" + (PauseOnFocusLoss ? "true" : "false"));
            sb.AppendLine("MuteInBackground=" + (MuteInBackground ? "true" : "false"));
            sb.AppendLine("SkipIntroCamera=" + (SkipIntroCamera ? "true" : "false"));
            sb.AppendLine("ShowFpsHud=" + (ShowFpsHud ? "true" : "false"));
            sb.AppendLine("ShowKeyHints=" + (ShowKeyHints ? "true" : "false"));
            sb.AppendLine("ShowCornerMenuButton=" + (ShowCornerMenuButton ? "true" : "false"));
            sb.AppendLine();
            sb.AppendLine("[Gameplay]");
            sb.AppendLine("EnableSaveMe=" + (EnableSaveMe ? "true" : "false"));
            sb.AppendLine("EnableMilestones=" + (EnableMilestones ? "true" : "false"));
            sb.AppendLine("EnableSpawnMegaCoin=" + (EnableSpawnMegaCoin ? "true" : "false"));
            sb.AppendLine("EnableSpawnMagnet=" + (EnableSpawnMagnet ? "true" : "false"));
            sb.AppendLine("EnableSpawnInvisibility=" + (EnableSpawnInvisibility ? "true" : "false"));
            sb.AppendLine("EnableSpawnBoost=" + (EnableSpawnBoost ? "true" : "false"));
            sb.AppendLine();
            sb.AppendLine("[Progress]");
            sb.AppendLine("LastFreeSaveDate=" + (LastFreeSaveDate ?? ""));
            sb.AppendLine("LastDailyRewardDate=" + (LastDailyRewardDate ?? ""));
            sb.AppendLine("LastDoubleCoinDate=" + (LastDoubleCoinDate ?? ""));
            sb.AppendLine("DoubleCoinsUsedToday=" + DoubleCoinsUsedToday.ToString(CultureInfo.InvariantCulture));

            try
            {
                File.WriteAllText(m_iniPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
                try
                {
                    m_iniPath = Path.Combine(Application.persistentDataPath, "TempleRunPC.ini");
                    File.WriteAllText(m_iniPath, sb.ToString(), new UTF8Encoding(false));
                }
                catch {}
            }
        }

        private static T ParseEnum<T>(string s, T fallback)
        {
            try { return (T)Enum.Parse(typeof(T), s, true); }
            catch { return fallback; }
        }

        private static int ParseInt(string s, int fallback)
        {
            int r;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out r) ? r : fallback;
        }

        private static float ParseFloat(string s, float fallback)
        {
            float r;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out r) ? r : fallback;
        }

        private static bool ParseBool(string s, bool fallback)
        {
            if (string.Equals(s, "true", StringComparison.OrdinalIgnoreCase) || s == "1") return true;
            if (string.Equals(s, "false", StringComparison.OrdinalIgnoreCase) || s == "0") return false;
            return fallback;
        }
    }
}
