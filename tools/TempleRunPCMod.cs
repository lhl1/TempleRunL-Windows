using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace TempleRunPCMod
{
    public static class Bootstrap
    {
        private static bool s_initialized = false;
        private static PCModHost s_host = null;

        public static void Init(GameController gc)
        {
            if (gc == null) return;
            s_initialized = true;

            try
            {
                Type dmType = typeof(DisplayMetrics);
                SetPropOrField(dmType, "Density", 2.0f);
                SetPropOrField(dmType, "DensityDPI", 320);
                SetPropOrField(dmType, "WidthPixels", Screen.width);
                SetPropOrField(dmType, "HeightPixels", Screen.height);
                SetPropOrField(dmType, "ScaledDensity", 2.0f);
                SetPropOrField(dmType, "XDPI", 320f);
                SetPropOrField(dmType, "YDPI", 320f);
            }
            catch {}

            SetupPCInput(gc);
            EnsureMouseUI();

            if (MainMenu.Instance != null)
            {
                MainMenu.Instance.ReviewBegEnable = false;
            }

            EnsureHost();
        }

        public static void OnControllerUpdate(GameController gc)
        {
            if (gc == null) return;
            if (!s_initialized || gc.GameInput == null || !(gc.GameInput is PCInput))
            {
                Init(gc);
            }
            EnsureMouseUI();
            if (MainMenu.Instance != null && MainMenu.Instance.ReviewBegEnable)
            {
                MainMenu.Instance.ReviewBegEnable = false;
            }
            EnsureHost();
        }

        public static void HandlePCInput(PCInput pc)
        {
            EnsureHost();
            PCConfig cfg = (s_host != null) ? s_host.Config : null;
            bool blocked = (s_host != null) && (
                (s_host.MenuUI != null && s_host.MenuUI.IsInputBlocked) ||
                (s_host.FreeCamera != null && s_host.FreeCamera.IsActive)
            );
            if (cfg != null)
            {
                PCInputHandler.HandlePCInput(pc, cfg, blocked);
            }
        }

        public static void OnMainMenuUpdate(MainMenu mm)
        {
            if (mm != null && mm.ReviewBegEnable)
            {
                mm.ReviewBegEnable = false;
            }
        }

        public static bool ShouldBlockNGUI()
        {
            if (s_host == null) return false;
            if (s_host.FreeCamera != null && s_host.FreeCamera.IsActive)
            {
                if (UICamera.selectedObject != null) UICamera.selectedObject = null;
                return true;
            }
            if (s_host.MenuUI != null && s_host.MenuUI.IsMouseOverOverlay())
            {
                if (s_host.MenuUI.IsInputBlocked && UICamera.selectedObject != null)
                {
                    UICamera.selectedObject = null;
                }
                return true;
            }
            return false;
        }

        public static bool ShouldBlockGameCamera()
        {
            return (s_host != null && s_host.FreeCamera != null && s_host.FreeCamera.IsActive);
        }

        public static bool OnBeforePlayerKill(CharacterPlayer player, CharacterPlayer.DeathTypes deathType)
        {
            return ModManager.OnBeforePlayerKill(player, deathType);
        }

        public static bool OnBeforePlayerStumble(CharacterPlayer player)
        {
            return ModManager.OnBeforePlayerStumble(player);
        }

        public static string GetRecordFilePath(RecordManager rm)
        {
            return SaveManager.GetRecordFilePath(rm);
        }

        public static string GetAltRecordFilePath(RecordManager rm)
        {
            return SaveManager.GetAltRecordFilePath(rm);
        }

        public static string GetDummyFilePath()
        {
            return SaveManager.GetDummyFilePath();
        }

        public static string GetSavedGamePath()
        {
            return SaveManager.GetSavedGamePath();
        }

        public static void OnMobileOnlyAction(string actionName)
        {
            EnsureHost();
            if (s_host == null) return;
            PCConfig cfg = s_host.Config;

            if (actionName == "EndGameStats")
            {
                StatsGUI stats = UnityEngine.Object.FindObjectOfType(typeof(StatsGUI)) as StatsGUI;
                if (stats != null && EndGameUI.Instance != null)
                {
                    EndGameUI.Instance.HideAll();
                    stats.SlideIn(EndGameUI.Instance);
                }
                else
                {
                    s_host.MenuUI.ShowToast(PCLocale.T(cfg, "toast_local_stats"));
                }
            }
            else if (actionName == "EndGameTweet")
            {
                s_host.CaptureTimestampedScreenshot("toast_tweet_shot");
            }
            else if (actionName == "StatsLeaderboard" || actionName == "ObjectivesAchievements")
            {
                s_host.MenuUI.ShowToast(PCLocale.T(cfg, "toast_local_stats"));
            }
            else if (actionName == "MoreCoins")
            {
                s_host.MenuUI.ShowToast(PCLocale.T(cfg, "toast_no_iap"));
            }
        }

        private static void EnsureHost()
        {
            if (s_host != null) return;
            GameObject go = GameObject.Find("TempleRunPCModHost");
            if (go == null)
            {
                go = new GameObject("TempleRunPCModHost");
                UnityEngine.Object.DontDestroyOnLoad(go);
            }
            s_host = go.GetComponent<PCModHost>();
            if (s_host == null)
            {
                s_host = go.AddComponent<PCModHost>();
            }
        }

        private static void SetPropOrField(Type t, string name, object val)
        {
            PropertyInfo prop = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (prop != null)
            {
                MethodInfo setter = prop.GetSetMethod(true);
                if (setter != null) { setter.Invoke(null, new object[] { val }); return; }
            }
            FieldInfo fld = t.GetField("<" + name + ">k__BackingField", BindingFlags.NonPublic | BindingFlags.Static);
            if (fld != null) fld.SetValue(null, val);
        }

        private static void SetupPCInput(GameController gc)
        {
            TouchInput touch = UnityEngine.Object.FindObjectOfType(typeof(TouchInput)) as TouchInput;
            if (touch != null) touch.enabled = false;

            UnityEngine.Object[] swipes = UnityEngine.Object.FindObjectsOfType(typeof(DirectSwipeDetector));
            if (swipes != null)
            {
                for (int i = 0; i < swipes.Length; i++)
                {
                    DirectSwipeDetector ds = swipes[i] as DirectSwipeDetector;
                    if (ds != null) ds.enabled = false;
                }
            }

            PCInput pc = UnityEngine.Object.FindObjectOfType(typeof(PCInput)) as PCInput;
            if (pc == null)
            {
                pc = gc.gameObject.AddComponent<PCInput>();
            }
            if (pc != null)
            {
                pc.enabled = true;
                pc.GameController = gc;
                pc.GamePlayer = gc.GamePlayer;
                pc.MainCamera = gc.MainCamera;
                pc.JoystickMode = true;
                PCInput.Instance = pc;
                gc.GameInput = pc;
            }
        }

        private static void EnsureMouseUI()
        {
            UnityEngine.Object[] cams = UnityEngine.Object.FindObjectsOfType(typeof(UICamera));
            if (cams == null) return;
            for (int i = 0; i < cams.Length; i++)
            {
                UICamera cam = cams[i] as UICamera;
                if (cam != null)
                {
                    cam.useMouse = true;
                    cam.useTouch = false;
                    cam.useKeyboard = true;
                }
            }
        }
    }

    public sealed class PCModHost : MonoBehaviour
    {
        public PCConfig Config;
        public PCMenuUI MenuUI;
        public FreeCameraController FreeCamera;

        private bool m_hasFocus = true;
        private float m_fps = 60f;
        private float m_lastTime = 0f;
        private bool m_suppressIntroSkipOnce = false;

        // Automated verification harness
        private string m_verifyDir = null;
        private int m_verifyStage = 0;
        private DateTime m_stageStart;

        private void Awake()
        {
            SaveManager.GetSavesDirectory();
            Config = PCConfig.Load();
            MenuUI = new PCMenuUI();
            FreeCamera = new FreeCameraController();
            m_lastTime = Time.realtimeSinceStartup;

            DisplayAdapter.ApplyGraphics(Config);
            DisplayAdapter.ApplyWindowMode(Config);
            Win32Window.SetTitle("Temple Run — Windows Edition " + PCConfig.AppVersion + " by " + PCConfig.AppAuthor);
            Win32Window.SetAlwaysOnTop(Config.AlwaysOnTop);

            CheckVerifyArgs();
        }

        private void CheckVerifyArgs()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i + 1 < args.Length; i++)
                {
                    if (string.Equals(args[i], "-verifyShots", StringComparison.OrdinalIgnoreCase))
                    {
                        m_verifyDir = args[i + 1];
                        Directory.CreateDirectory(m_verifyDir);
                        m_stageStart = DateTime.UtcNow;
                        break;
                    }
                }
            }
            catch {}
        }

        private void Update()
        {
            float now = Time.realtimeSinceStartup;
            float realDt = now - m_lastTime;
            m_lastTime = now;
            if (realDt > 0.0001f && realDt < 0.5f)
            {
                float inst = 1f / realDt;
                m_fps = Mathf.Lerp(m_fps, inst, 0.1f);
            }
            if (realDt <= 0f || realDt > 0.2f) realDt = 0.016f;

            DisplayAdapter.TickPendingWindowAdjust(Config);
            UpdateAudioState();

            if (!string.IsNullOrEmpty(m_verifyDir))
            {
                TickVerifyShots();
            }

            if (FreeCamera != null && FreeCamera.IsActive)
            {
                FreeCamera.Update(realDt, Config, MenuUI, this);
                return;
            }

            bool menuPaused = (MenuUI != null && MenuUI.IsInputBlocked);
            ModManager.Tick(GameController.SharedInstance, menuPaused);

            if (MenuUI != null && MenuUI.IsRebinding) return;

            HandleIntroSkip();
            HandleGlobalHotkeys();
        }

        private void LateUpdate()
        {
            DisplayAdapter.EnforceCamerasAndScroll(Config);
        }

        private void OnGUI()
        {
            if (MenuUI != null && Config != null)
            {
                MenuUI.Draw(Config, m_fps, this);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            m_hasFocus = hasFocus;
            UpdateAudioState();

            if (!hasFocus && Config != null && Config.PauseOnFocusLoss && string.IsNullOrEmpty(m_verifyDir))
            {
                GameController gc = GameController.SharedInstance;
                if (gc != null && gc.IsGameStarted && !gc.IsGameOver && !gc.IsPaused && !gc.IsIntroScene &&
                    (MenuUI == null || !MenuUI.IsMenuOpen) &&
                    (FreeCamera == null || !FreeCamera.IsActive))
                {
                    if (PauseMenu.Instance != null) PauseMenu.Instance.Show();
                    else gc.Pause();
                }
            }
        }

        private void OnApplicationQuit()
        {
            if (Config != null) Config.Save();
        }

        private void UpdateAudioState()
        {
            if (Config == null) return;
            bool muted = Config.MasterMuted || (!m_hasFocus && Config.MuteInBackground);
            float targetVol = muted ? 0f : 1f;
            if (Mathf.Abs(AudioListener.volume - targetVol) > 0.01f)
            {
                AudioListener.volume = targetVol;
            }
        }

        private void HandleIntroSkip()
        {
            GameController gc = GameController.SharedInstance;
            if (gc == null || gc.MainCamera == null) return;
            if (!gc.IsGameStarted && gc.MainCamera.IsMoving())
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                {
                    m_suppressIntroSkipOnce = false;
                    gc.MainCamera.SetMainMenuAniatmion(true);
                    return;
                }
                if (Config != null && Config.SkipIntroCamera && !m_suppressIntroSkipOnce)
                {
                    gc.MainCamera.SetMainMenuAniatmion(true);
                }
            }
            else if (m_suppressIntroSkipOnce && !gc.MainCamera.IsMoving())
            {
                m_suppressIntroSkipOnce = false;
            }
        }

        private void HandleGlobalHotkeys()
        {
            if (Config == null || MenuUI == null) return;

            // Open / Close PC Menu (F1 / Tab)
            if (Input.GetKeyDown(Config.GetKey(ControlAction.OpenMenu)) || Input.GetKeyDown(KeyCode.Tab))
            {
                MenuUI.ToggleMenu(Config);
                return;
            }

            // Free Camera Toggle (F2) - available anytime!
            if (!MenuUI.IsInputBlocked && Input.GetKeyDown(Config.GetKey(ControlAction.FreeCamera)))
            {
                if (FreeCamera != null) FreeCamera.Toggle(Config, MenuUI);
                return;
            }

            // Restart from Temple Intro Cutscene (F5)
            if (!MenuUI.IsInputBlocked && Input.GetKeyDown(Config.GetKey(ControlAction.RestartFromIntro)))
            {
                RestartFromIntroCutscene();
                return;
            }

            // Fullscreen toggle (F11 / Alt+Enter)
            bool altHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            if (Input.GetKeyDown(Config.GetKey(ControlAction.Fullscreen)) || (altHeld && Input.GetKeyDown(KeyCode.Return)))
            {
                if (Config.WindowMode == WindowModeType.Windowed)
                {
                    Config.WindowMode = WindowModeType.Borderless;
                    DisplayAdapter.ApplyWindowMode(Config);
                    MenuUI.ShowToast(PCLocale.T(Config, "toast_borderless"));
                }
                else
                {
                    Config.WindowMode = WindowModeType.Windowed;
                    DisplayAdapter.ApplyWindowMode(Config);
                    MenuUI.ShowToast(PCLocale.T(Config, "toast_windowed", Config.WindowWidth, Config.WindowHeight));
                }
                Config.Save();
                return;
            }

            // Screenshot (F12)
            if (Input.GetKeyDown(Config.GetKey(ControlAction.Screenshot)))
            {
                CaptureTimestampedScreenshot("toast_shot");
                return;
            }

            // Global Mute (M)
            if (Input.GetKeyDown(Config.GetKey(ControlAction.Mute)))
            {
                Config.MasterMuted = !Config.MasterMuted;
                UpdateAudioState();
                Config.Save();
                MenuUI.ShowToast(PCLocale.T(Config, Config.MasterMuted ? "toast_mute_on" : "toast_mute_off"));
                return;
            }

            GameController gc = GameController.SharedInstance;

            // Quick Restart (R) when paused or on EndGame screen
            if (!MenuUI.IsInputBlocked && Input.GetKeyDown(Config.GetKey(ControlAction.QuickRestart)) && gc != null)
            {
                if (gc.IsPaused || (EndGameUI.Instance != null && EndGameUI.Instance.gameObject.activeInHierarchy))
                {
                    QuickRestartRun();
                    return;
                }
            }

            // Smart Escape routing
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (MenuUI.ShowExitConfirm) { MenuUI.ShowExitConfirm = false; return; }
                if (MenuUI.ShowResetSaveConfirm) { MenuUI.ShowResetSaveConfirm = false; return; }
                if (MenuUI.IsMenuOpen) { MenuUI.CloseMenu(Config); return; }

                if (TryReturnSubPanel()) return;

                if (gc != null && !gc.IsIntroScene && !gc.IsGameOver && gc.IsGameStarted)
                {
                    if (gc.IsPaused && PauseMenu.Instance != null)
                    {
                        PauseMenu.Instance.SendMessage("ResumeClicked", SendMessageOptions.DontRequireReceiver);
                    }
                    else if (!gc.IsPaused && PauseMenu.Instance != null)
                    {
                        PauseMenu.Instance.Show();
                    }
                    return;
                }

                if (MainMenu.Instance != null && MainMenu.Instance.gameObject.activeInHierarchy)
                {
                    MenuUI.ActiveTab = 5;
                    MenuUI.OpenMenu();
                    return;
                }
            }

            // Pause key (P) or Gamepad Start (Button 7)
            bool padStart = Config.EnableGamepad && Input.GetKeyDown(KeyCode.JoystickButton7);
            if (!MenuUI.IsInputBlocked && (Input.GetKeyDown(Config.GetKey(ControlAction.Pause)) || padStart) &&
                gc != null && gc.IsGameStarted && !gc.IsIntroScene && !gc.IsGameOver)
            {
                if (!gc.IsPaused && PauseMenu.Instance != null)
                {
                    PauseMenu.Instance.Show();
                }
                else if (gc.IsPaused && PauseMenu.Instance != null)
                {
                    PauseMenu.Instance.SendMessage("ResumeClicked", SendMessageOptions.DontRequireReceiver);
                }
            }
        }

        public void QuickRestartRun()
        {
            GameController gc = GameController.SharedInstance;
            if (gc == null) return;
            if (FreeCamera != null && FreeCamera.IsActive) FreeCamera.Exit(Config);
            if (MenuUI != null) MenuUI.CloseMenu(Config);
            HideAllMenuPanels();
            gc.ResetTutorial();
            gc.RestartGame();
            gc.GameStart();
        }

        public void RestartFromIntroCutscene()
        {
            GameController gc = GameController.SharedInstance;
            if (gc == null) return;
            if (FreeCamera != null && FreeCamera.IsActive) FreeCamera.Exit(Config);
            if (MenuUI != null) MenuUI.CloseMenu(Config);
            HideAllMenuPanels();

            // Force TutorialID = 0 + IsTutorialMode = false / reset so GameController triggers full Temple Intro + Demon Monkeys!
            gc.ResetTutorial();
            gc.RestartGame();
            gc.GameStart();
        }

        public void ReplayTitleFlyIn()
        {
            GameController gc = GameController.SharedInstance;
            if (gc == null) return;
            if (FreeCamera != null && FreeCamera.IsActive) FreeCamera.Exit(Config);
            if (MenuUI != null) MenuUI.CloseMenu(Config);
            HideAllMenuPanels();

            m_suppressIntroSkipOnce = true;
            gc.ResetTutorial();
            gc.IsIntroScene = true;
            gc.RestartGame();
            gc.SetMainMenuAnimation();
        }

        private static void HideAllMenuPanels()
        {
            if (MainMenu.Instance != null) MainMenu.Instance.HideAll();
            if (PauseMenu.Instance != null) PauseMenu.Instance.HideAll();
            if (EndGameUI.Instance != null) EndGameUI.Instance.HideAll();
            if (StoreGUI.Instance != null) StoreGUI.Instance.HideAll();
            Type[] extra = new Type[] { typeof(OptionsGUI), typeof(StatsGUI), typeof(ObjectivesGUI), typeof(VCGUI) };
            for (int i = 0; i < extra.Length; i++)
            {
                try
                {
                    BasePanel bp = UnityEngine.Object.FindObjectOfType(extra[i]) as BasePanel;
                    if (bp != null) bp.HideAll();
                }
                catch {}
            }
        }

        private static bool TryReturnSubPanel()
        {
            Type[] panelTypes = new Type[] {
                typeof(OptionsGUI), typeof(StoreGUI), typeof(StatsGUI),
                typeof(ObjectivesGUI), typeof(VCGUI)
            };
            for (int i = 0; i < panelTypes.Length; i++)
            {
                try
                {
                    BasePanel bp = UnityEngine.Object.FindObjectOfType(panelTypes[i]) as BasePanel;
                    if (bp != null && bp.gameObject.activeInHierarchy)
                    {
                        bp.ReturnMenu();
                        return true;
                    }
                }
                catch {}
            }
            return false;
        }

        public void CaptureTimestampedScreenshot(string toastKey)
        {
            try
            {
                string shotsDir = Path.Combine(PCConfig.GetExecutableDirectory(), "Screenshots");
                Directory.CreateDirectory(shotsDir);
                string fileName = "TempleRun_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
                string fullPath = Path.Combine(shotsDir, fileName);
                Application.CaptureScreenshot(fullPath);
                if (MenuUI != null && !string.IsNullOrEmpty(toastKey))
                {
                    MenuUI.ShowToast(PCLocale.T(Config, toastKey, fileName));
                }
            }
            catch {}
        }

        private void TickVerifyShots()
        {
            double elapsed = (DateTime.UtcNow - m_stageStart).TotalSeconds;
            GameController gc = GameController.SharedInstance;

            if (m_verifyStage == 0 && elapsed >= 1.5)
            {
                Config.Language = "zh";
                Config.ShowCornerMenuButton = true;
                if (MainMenu.Instance != null) MainMenu.Instance.SlideIn(null);
                m_verifyStage = 1;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 1 && elapsed >= 1.4)
            {
                Application.CaptureScreenshot(Path.Combine(m_verifyDir, "01_mainmenu_v12.png"));
                m_verifyStage = 2;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 2 && elapsed >= 0.3)
            {
                ModManager.AddCoinsToRecord(2500);
                SaveManager.CreateSlotSnapshot("verify_test");
                MenuUI.ActiveTab = 4; // Mod tab
                MenuUI.OpenMenu();
                m_verifyStage = 3;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 3 && elapsed >= 0.4)
            {
                Application.CaptureScreenshot(Path.Combine(m_verifyDir, "02_pcmenu_mod.png"));
                m_verifyStage = 4;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 4 && elapsed >= 0.2)
            {
                MenuUI.InvalidateSlots();
                MenuUI.ActiveTab = 3; // Save Manager tab
                m_verifyStage = 5;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 5 && elapsed >= 0.4)
            {
                Application.CaptureScreenshot(Path.Combine(m_verifyDir, "03_pcmenu_saves.png"));
                m_verifyStage = 6;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 6 && elapsed >= 0.2)
            {
                RestartFromIntroCutscene();
                m_verifyStage = 7;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 7 && elapsed >= 0.8)
            {
                Application.CaptureScreenshot(Path.Combine(m_verifyDir, "04_intro_restart.png"));
                m_verifyStage = 8;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 8 && elapsed >= 1.2)
            {
                FreeCamera.Enter(Config);
                if (gc != null && gc.GamePlayer != null)
                {
                    Vector3 p = gc.GamePlayer.transform.position;
                    Vector3 camPos = p + new Vector3(16f, 22f, 48f);
                    Quaternion rot = Quaternion.LookRotation((p + new Vector3(0f, 5f, -5f)) - camPos);
                    FreeCamera.SetPoseForTesting(camPos, rot, 58f);
                }
                m_verifyStage = 9;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 9 && elapsed >= 0.4)
            {
                Application.CaptureScreenshot(Path.Combine(m_verifyDir, "05_freecam_frozen.png"));
                m_verifyStage = 10;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 10 && elapsed >= 0.3)
            {
                FreeCamera.Exit(Config);
                Config.WindowMode = WindowModeType.Windowed;
                Config.WindowWidth = 1280;
                Config.WindowHeight = 720;
                Config.AspectMode = AspectModeType.AdaptiveWidescreen;
                Config.ShowFpsHud = true;
                DisplayAdapter.ApplyWindowMode(Config);
                m_verifyStage = 11;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 11 && elapsed >= 3.2)
            {
                Application.CaptureScreenshot(Path.Combine(m_verifyDir, "06_freecam_exit_widescreen.png"));
                m_verifyStage = 12;
                m_stageStart = DateTime.UtcNow;
            }
            else if (m_verifyStage == 12 && elapsed >= 0.2)
            {
                Config.WindowWidth = 540;
                Config.WindowHeight = 960;
                Config.ShowFpsHud = false;
                Config.Save();
                if (gc != null && gc.IsGameStarted) gc.Pause();
                Application.Quit();
                m_verifyStage = 13;
            }
        }
    }
}
