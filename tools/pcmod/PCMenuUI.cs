using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TempleRunPCMod
{
    public sealed class PCMenuUI
    {
        public bool IsMenuOpen = false;
        public int ActiveTab = 0;

        public bool ShowExitConfirm = false;
        public bool ShowResetSaveConfirm = false;

        private bool m_pausedByMenu = false;
        private ControlAction? m_rebinding = null;
        private int m_suppressHotkeysUntilFrame = -1;
        private Vector2 m_scrollPos = Vector2.zero;

        private string m_newSlotLabel = "run1";
        private List<SaveSlotInfo> m_cachedSlots = null;
        private float m_nextSlotRefreshTime = 0f;
        private SaveSlotInfo m_pendingDeleteSlot = null;

        private string m_toastText = null;
        private float m_toastExpire = 0f;

        private readonly List<Rect> m_overlayRects = new List<Rect>();

        private static readonly int[] s_presetW = new int[] { 450, 540, 720, 1080, 1280, 1600, 1920 };
        private static readonly int[] s_presetH = new int[] { 800, 960, 1280, 1920, 720, 900, 1080 };
        private static readonly int[] s_fpsChoices = new int[] { 30, 60, 120, 144, 0 };
        private static readonly int[] s_msaaChoices = new int[] { 0, 2, 4, 8 };
        private static readonly float[] s_timeScaleChoices = new float[] { 0.25f, 0.5f, 1.0f, 1.5f, 2.0f };
        private static readonly string[] s_charNames = new string[] {
            "Guy", "Scarlett", "Barry", "Karma", "Montana", "Francisco", "Zack"
        };
        private static readonly KeyCode[] s_bindableKeys = new KeyCode[] {
            KeyCode.A, KeyCode.B, KeyCode.C, KeyCode.D, KeyCode.E, KeyCode.F, KeyCode.G,
            KeyCode.H, KeyCode.I, KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.M, KeyCode.N,
            KeyCode.O, KeyCode.P, KeyCode.Q, KeyCode.R, KeyCode.S, KeyCode.T, KeyCode.U,
            KeyCode.V, KeyCode.W, KeyCode.X, KeyCode.Y, KeyCode.Z,
            KeyCode.Alpha0, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4,
            KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9,
            KeyCode.Keypad0, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4,
            KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9,
            KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
            KeyCode.Space, KeyCode.Return, KeyCode.Tab, KeyCode.Backspace, KeyCode.Delete,
            KeyCode.Insert, KeyCode.Home, KeyCode.End, KeyCode.PageUp, KeyCode.PageDown,
            KeyCode.LeftShift, KeyCode.RightShift,
            KeyCode.LeftControl, KeyCode.RightControl,
            KeyCode.LeftAlt, KeyCode.RightAlt,
            KeyCode.F1, KeyCode.F2, KeyCode.F3, KeyCode.F4, KeyCode.F5, KeyCode.F6,
            KeyCode.F7, KeyCode.F8, KeyCode.F9, KeyCode.F10, KeyCode.F11, KeyCode.F12,
            KeyCode.Comma, KeyCode.Period, KeyCode.Slash, KeyCode.Semicolon, KeyCode.Quote,
            KeyCode.LeftBracket, KeyCode.RightBracket, KeyCode.Backslash,
            KeyCode.Minus, KeyCode.Equals, KeyCode.BackQuote
        };

        public bool SuppressGlobalHotkeys
        {
            get { return m_rebinding.HasValue || Time.frameCount <= m_suppressHotkeysUntilFrame; }
        }

        public void StartRebindForTesting(ControlAction act)
        {
            m_rebinding = act;
        }

        public void CancelRebind(PCConfig cfg)
        {
            if (!m_rebinding.HasValue) return;
            m_rebinding = null;
            m_suppressHotkeysUntilFrame = Time.frameCount + 2;
            if (cfg != null) ShowToast(PCLocale.T(cfg, "toast_rebind_cancel"));
        }

        public void TickRebind(PCConfig cfg)
        {
            if (!m_rebinding.HasValue || cfg == null) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelRebind(cfg);
                return;
            }

            if (!Input.anyKeyDown) return;

            for (int i = 0; i < s_bindableKeys.Length; i++)
            {
                KeyCode k = s_bindableKeys[i];
                if (Input.GetKeyDown(k))
                {
                    ControlAction target = m_rebinding.Value;
                    ControlAction? displaced = cfg.ClearDuplicateKey(target, k);
                    cfg.SetKey(target, k);
                    cfg.Save();
                    m_rebinding = null;
                    m_suppressHotkeysUntilFrame = Time.frameCount + 2;
                    if (displaced.HasValue)
                    {
                        ShowToast(PCLocale.T(cfg, "toast_key_swapped",
                            PCLocale.FormatKey(k),
                            PCLocale.T(cfg, "act_" + displaced.Value.ToString())));
                    }
                    return;
                }
            }
        }

        public bool IsInputBlocked
        {
            get
            {
                return IsMenuOpen || ShowExitConfirm || ShowResetSaveConfirm ||
                       m_pendingDeleteSlot != null || m_rebinding.HasValue ||
                       V194Features.IsSaveMeShowing;
            }
        }

        public void RegisterExternalOverlayRect(Rect r)
        {
            m_overlayRects.Add(r);
        }

        public bool IsRebinding
        {
            get { return m_rebinding.HasValue; }
        }

        public bool IsMouseOverOverlay()
        {
            if (IsInputBlocked) return true;
            Vector2 guiMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            for (int i = 0; i < m_overlayRects.Count; i++)
            {
                if (m_overlayRects[i].Contains(guiMouse)) return true;
            }
            return false;
        }

        public void ShowToast(string msg)
        {
            m_toastText = msg;
            m_toastExpire = Time.realtimeSinceStartup + 2.8f;
        }

        public void InvalidateSlots()
        {
            m_cachedSlots = null;
        }

        public void OpenMenu()
        {
            if (IsMenuOpen) return;
            IsMenuOpen = true;
            m_rebinding = null;
            m_cachedSlots = null;
            if (UICamera.selectedObject != null) UICamera.selectedObject = null;

            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.IsGameStarted && !gc.IsGameOver && !gc.IsPaused && !gc.IsIntroScene)
            {
                m_pausedByMenu = true;
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            else
            {
                m_pausedByMenu = false;
            }
        }

        public void CloseMenu(PCConfig cfg)
        {
            if (!IsMenuOpen) return;
            IsMenuOpen = false;
            m_rebinding = null;
            if (m_pausedByMenu)
            {
                m_pausedByMenu = false;
                Time.timeScale = ModManager.TimeScale;
                AudioListener.pause = false;
            }
            if (cfg != null) cfg.Save();
        }

        public void ToggleMenu(PCConfig cfg)
        {
            if (IsMenuOpen) CloseMenu(cfg);
            else OpenMenu();
        }

        public void Draw(PCConfig cfg, float fps, PCModHost host)
        {
            if (cfg == null) return;
            m_overlayRects.Clear();

            GUISkin prevSkin = PCMenuTheme.BeginSkin();
            try
            {
                HandleRebindEvent(cfg);

                if (host != null && host.FreeCamera != null && host.FreeCamera.IsActive)
                {
                    host.FreeCamera.DrawOverlay(cfg, this, host);
                    DrawToast(92f);
                    return;
                }

                if (!IsInputBlocked)
                {
                    DrawInGameOrMenuOverlays(cfg, fps, host);
                }

                if (IsMenuOpen)
                {
                    DrawMainModal(cfg, host);
                }

                if (ShowExitConfirm)
                {
                    DrawConfirmDialog(
                        PCLocale.T(cfg, "dlg_exit_title"),
                        PCLocale.T(cfg, "dlg_exit_body"),
                        PCLocale.T(cfg, "btn_confirm"),
                        PCLocale.T(cfg, "btn_cancel"),
                        delegate
                        {
                            ShowExitConfirm = false;
                            cfg.Save();
                            Application.Quit();
                        },
                        delegate { ShowExitConfirm = false; }
                    );
                }
                else if (ShowResetSaveConfirm)
                {
                    DrawConfirmDialog(
                        PCLocale.T(cfg, "dlg_reset_title"),
                        PCLocale.T(cfg, "dlg_reset_body"),
                        PCLocale.T(cfg, "btn_confirm"),
                        PCLocale.T(cfg, "btn_cancel"),
                        delegate
                        {
                            ShowResetSaveConfirm = false;
                            SaveManager.DeleteCurrentSave();
                            InvalidateSlots();
                            ShowToast(PCLocale.T(cfg, "toast_reset_ok"));
                        },
                        delegate { ShowResetSaveConfirm = false; }
                    );
                }
                else if (m_pendingDeleteSlot != null)
                {
                    SaveSlotInfo target = m_pendingDeleteSlot;
                    DrawConfirmDialog(
                        PCLocale.T(cfg, "dlg_delslot_title"),
                        PCLocale.T(cfg, "dlg_delslot_body", target.Name),
                        PCLocale.T(cfg, "btn_confirm"),
                        PCLocale.T(cfg, "btn_cancel"),
                        delegate
                        {
                            m_pendingDeleteSlot = null;
                            if (SaveManager.DeleteSlot(target))
                            {
                                InvalidateSlots();
                                ShowToast(PCLocale.T(cfg, "toast_slot_deleted", target.Name));
                            }
                        },
                        delegate { m_pendingDeleteSlot = null; }
                    );
                }

                DrawToast(46f);
            }
            finally
            {
                GUI.skin = prevSkin;
            }
        }

        private void HandleRebindEvent(PCConfig cfg)
        {
            if (!m_rebinding.HasValue) return;
            Event ev = Event.current;
            if (ev != null && (ev.type == EventType.KeyDown || ev.type == EventType.KeyUp))
            {
                ev.Use();
            }
        }

        private void DrawInGameOrMenuOverlays(PCConfig cfg, float fps, PCModHost host)
        {
            GameController gc = GameController.SharedInstance;
            bool inActiveRun = (gc != null && gc.IsGameStarted && !gc.IsGameOver && !gc.IsPaused);

            bool onMainMenu = (MainMenu.Instance != null && MainMenu.Instance.gameObject.activeInHierarchy);
            bool onPause = (PauseMenu.Instance != null && PauseMenu.Instance.gameObject.activeInHierarchy);
            bool onEndGame = (EndGameUI.Instance != null && EndGameUI.Instance.gameObject.activeInHierarchy);
            bool onOptions = IsPanelActive(typeof(OptionsGUI));

            if (cfg.ShowCornerMenuButton && (onMainMenu || onPause || onEndGame || onOptions))
            {
                float scale = PCMenuTheme.GetUiScale();
                float btnH = 29f * scale;
                float pad = 8f;
                float curX = Screen.width - pad;

                if (onMainMenu)
                {
                    float quitW = 64f * scale;
                    float introW = 64f * scale;
                    float fcW = 104f * scale;
                    float menuW = 92f * scale;
                    float langW = 80f * scale;

                    curX -= quitW;
                    Rect rQuit = new Rect(curX, pad, quitW, btnH);
                    curX -= (introW + 4f);
                    Rect rIntro = new Rect(curX, pad, introW, btnH);
                    curX -= (fcW + 4f);
                    Rect rFc = new Rect(curX, pad, fcW, btnH);
                    curX -= (menuW + 4f);
                    Rect rMenu = new Rect(curX, pad, menuW, btnH);
                    curX -= (langW + 4f);
                    Rect rLang = new Rect(curX, pad, langW, btnH);

                    m_overlayRects.Add(rQuit);
                    m_overlayRects.Add(rIntro);
                    m_overlayRects.Add(rFc);
                    m_overlayRects.Add(rMenu);
                    m_overlayRects.Add(rLang);

                    if (GUI.Button(rLang, PCLocale.T(cfg, cfg.GameLanguage == "zh" ? "btn_gamelang_to_en" : "btn_gamelang_to_zh"), PCMenuTheme.StyleCornerButton))
                    {
                        cfg.GameLanguage = (cfg.GameLanguage == "zh") ? "en" : "zh";
                        cfg.Save();
                        GameLocalization.ApplyLanguage(cfg.GameLanguage);
                        ShowToast(PCLocale.T(cfg, cfg.GameLanguage == "zh" ? "toast_game_lang_zh" : "toast_game_lang_en"));
                    }
                    if (GUI.Button(rMenu, PCLocale.T(cfg, "btn_pc_settings"), PCMenuTheme.StyleCornerButton))
                    {
                        OpenMenu();
                    }
                    if (GUI.Button(rFc, PCLocale.T(cfg, "btn_freecam_short"), PCMenuTheme.StyleCornerButton))
                    {
                        if (host != null && host.FreeCamera != null) host.FreeCamera.Toggle(cfg, this);
                    }
                    if (GUI.Button(rIntro, PCLocale.T(cfg, "btn_replay_flyin"), PCMenuTheme.StyleCornerButton))
                    {
                        if (host != null) host.ReplayTitleFlyIn();
                    }
                    if (GUI.Button(rQuit, PCLocale.T(cfg, "btn_exit_short"), PCMenuTheme.StyleCornerDanger))
                    {
                        ShowExitConfirm = true;
                    }
                }
                else if (onPause || onEndGame)
                {
                    float rstW = 96f * scale;
                    float fcW = 104f * scale;
                    float menuW = 92f * scale;
                    float langW = 80f * scale;

                    curX -= rstW;
                    Rect rRst = new Rect(curX, pad, rstW, btnH);
                    curX -= (fcW + 4f);
                    Rect rFc = new Rect(curX, pad, fcW, btnH);
                    curX -= (menuW + 4f);
                    Rect rMenu = new Rect(curX, pad, menuW, btnH);
                    curX -= (langW + 4f);
                    Rect rLang = new Rect(curX, pad, langW, btnH);

                    m_overlayRects.Add(rRst);
                    m_overlayRects.Add(rFc);
                    m_overlayRects.Add(rMenu);
                    m_overlayRects.Add(rLang);

                    if (GUI.Button(rLang, PCLocale.T(cfg, cfg.GameLanguage == "zh" ? "btn_gamelang_to_en" : "btn_gamelang_to_zh"), PCMenuTheme.StyleCornerButton))
                    {
                        cfg.GameLanguage = (cfg.GameLanguage == "zh") ? "en" : "zh";
                        cfg.Save();
                        GameLocalization.ApplyLanguage(cfg.GameLanguage);
                        ShowToast(PCLocale.T(cfg, cfg.GameLanguage == "zh" ? "toast_game_lang_zh" : "toast_game_lang_en"));
                    }
                    if (GUI.Button(rMenu, PCLocale.T(cfg, "btn_pc_settings"), PCMenuTheme.StyleCornerButton))
                    {
                        OpenMenu();
                    }
                    if (GUI.Button(rFc, PCLocale.T(cfg, "btn_freecam_short"), PCMenuTheme.StyleCornerButton))
                    {
                        if (host != null && host.FreeCamera != null) host.FreeCamera.Toggle(cfg, this);
                    }
                    if (GUI.Button(rRst, PCLocale.T(cfg, "btn_restart_intro"), PCMenuTheme.StyleCornerButton))
                    {
                        if (host != null) host.RestartFromIntroCutscene();
                    }
                }
                else
                {
                    float menuW = 100f * scale;
                    Rect rMenu = new Rect(Screen.width - menuW - pad, pad, menuW, btnH);
                    m_overlayRects.Add(rMenu);
                    if (GUI.Button(rMenu, PCLocale.T(cfg, "btn_pc_settings"), PCMenuTheme.StyleCornerButton))
                    {
                        OpenMenu();
                    }
                }
            }

            if (cfg.ShowFpsHud)
            {
                string hudText = "FPS: " + Mathf.RoundToInt(fps);
                if (gc != null && gc.IsGameStarted && gc.GamePlayer != null)
                {
                    float spd = gc.GamePlayer.Velocity.magnitude;
                    hudText += "  |  " + Mathf.RoundToInt(spd) + " m/s  |  " + Mathf.RoundToInt(gc.DistanceTraveled) + "m";
                }
                GUIContent content = new GUIContent(hudText);
                Vector2 sz = PCMenuTheme.StyleHud.CalcSize(content);
                GUI.Label(new Rect(10f, 10f, sz.x + 8f, sz.y + 4f), content, PCMenuTheme.StyleHud);
            }

            if (cfg.ShowKeyHints && inActiveRun && !gc.IsIntroScene)
            {
                string hint = PCLocale.T(cfg, "hint_bar");
                GUIContent hc = new GUIContent(hint);
                Vector2 hsz = PCMenuTheme.StyleHintBar.CalcSize(hc);
                float leftEdge = 10f;
                float reservedRight = 105f * PCMenuTheme.GetUiScale();
                float maxW = Mathf.Max(180f, Screen.width - leftEdge - reservedRight - 8f);
                if (cfg.AspectMode == AspectModeType.Classic9x16 && Screen.height > 0)
                {
                    float frameW = Screen.height * (9f / 16f);
                    float frameLeft = (Screen.width - frameW) * 0.5f;
                    if (frameLeft >= 200f)
                    {
                        maxW = frameLeft - 20f;
                    }
                }
                float hw = Mathf.Min(maxW, hsz.x + 12f);
                float hh = PCMenuTheme.StyleHintBar.CalcHeight(hc, hw);
                Rect hr = new Rect(leftEdge, Screen.height - hh - 8f, hw, hh + 2f);
                GUI.Label(hr, hc, PCMenuTheme.StyleHintBar);
            }
        }

        private static bool IsPanelActive(Type panelType)
        {
            try
            {
                UnityEngine.Object obj = UnityEngine.Object.FindObjectOfType(panelType);
                MonoBehaviour mb = obj as MonoBehaviour;
                return mb != null && mb.gameObject.activeInHierarchy;
            }
            catch
            {
                return false;
            }
        }

        private void DrawMainModal(PCConfig cfg, PCModHost host)
        {
            PCMenuTheme.DrawBackdrop(new Rect(0f, 0f, Screen.width, Screen.height));

            float w = Mathf.Clamp(Screen.width * 0.95f, 440f, 690f);
            float h = Mathf.Clamp(Screen.height * 0.89f, 440f, 770f);
            Rect winRect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

            GUILayout.BeginArea(winRect, PCMenuTheme.StyleWindow);

            // Header
            GUILayout.BeginHorizontal();
            GUILayout.Label(PCLocale.T(cfg, "title"), PCMenuTheme.StyleTitle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(PCLocale.T(cfg, "btn_close"), PCMenuTheme.StyleButtonDanger, GUILayout.Width(76f)))
            {
                CloseMenu(cfg);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            // 6 Tabs on one clean row
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 6; i++)
            {
                GUIStyle st = (ActiveTab == i) ? PCMenuTheme.StyleTabActive : PCMenuTheme.StyleTab;
                if (GUILayout.Button(PCLocale.T(cfg, "tab_" + i), st, GUILayout.Height(30f)))
                {
                    if (ActiveTab != i)
                    {
                        ActiveTab = i;
                        m_scrollPos = Vector2.zero;
                        m_rebinding = null;
                        if (i == 3) InvalidateSlots();
                    }
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);

            // Scrollable Body
            m_scrollPos = GUILayout.BeginScrollView(m_scrollPos, false, true);
            if (ActiveTab == 0) DrawTabDisplay(cfg);
            else if (ActiveTab == 1) DrawTabControls(cfg);
            else if (ActiveTab == 2) DrawTabAudioAndUX(cfg);
            else if (ActiveTab == 3) DrawTabSaveManager(cfg, host);
            else if (ActiveTab == 4) DrawTabMods(cfg);
            else DrawTabSystem(cfg, host);
            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        private void DrawTabDisplay(PCConfig cfg)
        {
            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            DrawCardHeaderWithReset(cfg, "sec_window", delegate
            {
                cfg.ResetWindowDefaults();
                DisplayAdapter.ApplyWindowMode(cfg);
                cfg.Save();
            });
            GUILayout.Space(4f);

            GUILayout.Label(PCLocale.T(cfg, "lbl_win_mode"), PCMenuTheme.StyleLabelMuted);
            GUILayout.BeginHorizontal();
            DrawModeBtn(cfg, WindowModeType.Windowed, "mode_windowed");
            DrawModeBtn(cfg, WindowModeType.Borderless, "mode_borderless");
            DrawModeBtn(cfg, WindowModeType.Fullscreen, "mode_fullscreen");
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            GUILayout.Label(PCLocale.T(cfg, "lbl_res_preset"), PCMenuTheme.StyleLabelMuted);
            for (int i = 0; i < s_presetW.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                DrawResPresetBtn(cfg, s_presetW[i], s_presetH[i], s_presetW[i] + " x " + s_presetH[i]);
                if (i + 1 < s_presetW.Length)
                {
                    DrawResPresetBtn(cfg, s_presetW[i + 1], s_presetH[i + 1], s_presetW[i + 1] + " x " + s_presetH[i + 1]);
                }
                else
                {
                    Resolution desk = Screen.currentResolution;
                    int dw = desk.width > 100 ? desk.width : 1920;
                    int dh = desk.height > 100 ? desk.height : 1080;
                    DrawResPresetBtn(cfg, dw, dh, PCLocale.T(cfg, "res_native", dw, dh));
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6f);

            GUILayout.Label(PCLocale.T(cfg, "lbl_aspect"), PCMenuTheme.StyleLabelMuted);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(PCLocale.T(cfg, "aspect_wide"),
                cfg.AspectMode == AspectModeType.AdaptiveWidescreen ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
            {
                cfg.AspectMode = AspectModeType.AdaptiveWidescreen;
                cfg.Save();
            }
            if (GUILayout.Button(PCLocale.T(cfg, "aspect_classic"),
                cfg.AspectMode == AspectModeType.Classic9x16 ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
            {
                cfg.AspectMode = AspectModeType.Classic9x16;
                cfg.Save();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            DrawCardHeaderWithReset(cfg, "sec_quality", delegate
            {
                cfg.ResetQualityDefaults();
                DisplayAdapter.ApplyGraphics(cfg);
                Win32Window.SetAlwaysOnTop(cfg.AlwaysOnTop);
                cfg.Save();
            });
            GUILayout.Space(4f);

            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_vsync"), cfg.VSync, delegate(bool v)
            {
                cfg.VSync = v;
                DisplayAdapter.ApplyGraphics(cfg);
                cfg.Save();
            });

            GUILayout.Label(PCLocale.T(cfg, "lbl_fps_cap"), PCMenuTheme.StyleLabelMuted);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < s_fpsChoices.Length; i++)
            {
                int cap = s_fpsChoices[i];
                string capLbl = (cap == 0) ? PCLocale.T(cfg, "fps_unlim") : cap.ToString();
                if (GUILayout.Button(capLbl, (!cfg.VSync && cfg.TargetFPS == cap) ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
                {
                    cfg.VSync = false;
                    cfg.TargetFPS = cap;
                    DisplayAdapter.ApplyGraphics(cfg);
                    cfg.Save();
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label(PCLocale.T(cfg, "lbl_msaa"), PCMenuTheme.StyleLabelMuted);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < s_msaaChoices.Length; i++)
            {
                int m = s_msaaChoices[i];
                string ml = (m == 0) ? PCLocale.T(cfg, "msaa_off") : (m + "x");
                if (GUILayout.Button(ml, cfg.MSAA == m ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
                {
                    cfg.MSAA = m;
                    DisplayAdapter.ApplyGraphics(cfg);
                    cfg.Save();
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_aniso"), cfg.Anisotropic, delegate(bool v)
            {
                cfg.Anisotropic = v;
                DisplayAdapter.ApplyGraphics(cfg);
                cfg.Save();
            });

            GUILayout.Label(PCLocale.T(cfg, "lbl_fov", Mathf.RoundToInt(cfg.CameraFOV)), PCMenuTheme.StyleLabel);
            float newFov = GUILayout.HorizontalSlider(cfg.CameraFOV, 42f, 68f);
            if (Mathf.Abs(newFov - cfg.CameraFOV) > 0.2f)
            {
                cfg.CameraFOV = Mathf.Round(newFov);
            }

            GUILayout.Space(4f);
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_topmost"), cfg.AlwaysOnTop, delegate(bool v)
            {
                cfg.AlwaysOnTop = v;
                Win32Window.SetAlwaysOnTop(v);
                cfg.Save();
            });
            GUILayout.EndVertical();
        }

        private void DrawModeBtn(PCConfig cfg, WindowModeType mode, string labelKey)
        {
            bool active = (cfg.WindowMode == mode);
            if (GUILayout.Button(PCLocale.T(cfg, labelKey), active ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
            {
                cfg.WindowMode = mode;
                DisplayAdapter.ApplyWindowMode(cfg);
                cfg.Save();
            }
        }

        private void DrawResPresetBtn(PCConfig cfg, int w, int h, string label)
        {
            bool isCur = (Screen.width == w && Screen.height == h && cfg.WindowMode != WindowModeType.Borderless);
            if (GUILayout.Button(label, isCur ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
            {
                cfg.WindowWidth = w;
                cfg.WindowHeight = h;
                if (cfg.WindowMode == WindowModeType.Borderless) cfg.WindowMode = WindowModeType.Windowed;
                DisplayAdapter.ApplyWindowMode(cfg);
                cfg.Save();
            }
        }

        private void DrawTabControls(PCConfig cfg)
        {
            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            DrawCardHeaderWithReset(cfg, "sec_input_opts", delegate
            {
                cfg.ResetInputOptionsDefaults();
                cfg.Save();
            });
            GUILayout.Space(4f);

            GUILayout.Label(PCLocale.T(cfg, "lbl_tilt_sens", cfg.TiltSensitivity.ToString("0.00")), PCMenuTheme.StyleLabel);
            float ts = GUILayout.HorizontalSlider(cfg.TiltSensitivity, 0.5f, 2.0f);
            if (Mathf.Abs(ts - cfg.TiltSensitivity) > 0.02f) cfg.TiltSensitivity = Mathf.Round(ts * 20f) / 20f;

            GUILayout.Label(PCLocale.T(cfg, "lbl_scroll_spd", cfg.MouseScrollSpeed.ToString("0.0")), PCMenuTheme.StyleLabel);
            float ss = GUILayout.HorizontalSlider(cfg.MouseScrollSpeed, 0.5f, 4.0f);
            if (Mathf.Abs(ss - cfg.MouseScrollSpeed) > 0.05f) cfg.MouseScrollSpeed = Mathf.Round(ss * 10f) / 10f;

            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_mouse_swipe"), cfg.EnableMouseSwipe, delegate(bool v)
            {
                cfg.EnableMouseSwipe = v;
                cfg.Save();
            });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_gamepad"), cfg.EnableGamepad, delegate(bool v)
            {
                cfg.EnableGamepad = v;
                cfg.Save();
            });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_separate_turn_tilt"), cfg.SeparateTurnAndTilt, delegate(bool v)
            {
                cfg.SeparateTurnAndTilt = v;
                cfg.Save();
            });
            GUILayout.EndVertical();

            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            DrawCardHeaderWithReset(cfg, "sec_keybinds", delegate
            {
                cfg.ResetKeyBindings();
                m_rebinding = null;
                cfg.Save();
            });
            GUILayout.Space(4f);

            // 4 Quick Presets (2x2 Grid)
            GUILayout.Label(PCLocale.T(cfg, "lbl_key_presets"), PCMenuTheme.StyleLabelMuted);
            GUILayout.BeginHorizontal();
            DrawPresetButton(cfg, 0);
            DrawPresetButton(cfg, 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawPresetButton(cfg, 2);
            DrawPresetButton(cfg, 3);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label(PCLocale.T(cfg, "key_hint_tip"), PCMenuTheme.StyleLabelMuted);

            // Active Rebinding Banner (supports Clear or Cancel without Esc closing menu)
            if (m_rebinding.HasValue)
            {
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal(PCMenuTheme.StyleCard);
                GUILayout.Label(PCLocale.T(cfg, "rebind_banner", PCLocale.T(cfg, "act_" + m_rebinding.Value.ToString())), PCMenuTheme.StyleSectionHeader);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(PCLocale.T(cfg, "btn_clear_key"), PCMenuTheme.StyleButton, GUILayout.Width(82f)))
                {
                    ControlAction clrAct = m_rebinding.Value;
                    cfg.SetKey(clrAct, KeyCode.None);
                    cfg.Save();
                    m_rebinding = null;
                    ShowToast(PCLocale.T(cfg, "toast_key_cleared", PCLocale.T(cfg, "act_" + clrAct.ToString())));
                }
                if (GUILayout.Button(PCLocale.T(cfg, "btn_cancel_rebind"), PCMenuTheme.StyleButtonDanger, GUILayout.Width(82f)))
                {
                    CancelRebind(cfg);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6f);

            // Multi-Column Gameplay Bindings Table (Action | Primary | Secondary)
            GUILayout.BeginHorizontal();
            GUILayout.Label(PCLocale.T(cfg, "col_action"), PCMenuTheme.StyleLabelMuted);
            GUILayout.FlexibleSpace();
            GUILayout.Label(PCLocale.T(cfg, "col_primary"), PCMenuTheme.StyleLabelCenter, GUILayout.Width(104f));
            GUILayout.Label(PCLocale.T(cfg, "col_secondary"), PCMenuTheme.StyleLabelCenter, GUILayout.Width(104f));
            GUILayout.EndHorizontal();

            DrawKeyPairRow(cfg, PCLocale.T(cfg, "row_Jump"), ControlAction.Jump, ControlAction.JumpAlt);
            DrawKeyPairRow(cfg, PCLocale.T(cfg, "row_Slide"), ControlAction.Slide, ControlAction.SlideAlt);
            DrawKeyPairRow(cfg, PCLocale.T(cfg, cfg.SeparateTurnAndTilt ? "row_Left_split" : "row_Left_comb"), ControlAction.Left, ControlAction.LeftAlt);
            DrawKeyPairRow(cfg, PCLocale.T(cfg, cfg.SeparateTurnAndTilt ? "row_Right_split" : "row_Right_comb"), ControlAction.Right, ControlAction.RightAlt);
            DrawKeyPairRow(cfg, PCLocale.T(cfg, "row_TiltLeft"), ControlAction.TiltLeft, ControlAction.TiltLeftAlt);
            DrawKeyPairRow(cfg, PCLocale.T(cfg, "row_TiltRight"), ControlAction.TiltRight, ControlAction.TiltRightAlt);
            DrawKeyPairRow(cfg, PCLocale.T(cfg, "row_AngelWings"), ControlAction.AngelWings, ControlAction.AngelWingsAlt);

            GUILayout.Space(8f);
            GUILayout.Label(PCLocale.T(cfg, "sec_sys_keys"), PCMenuTheme.StyleSectionHeader);
            GUILayout.Space(3f);

            // 2-Column System Hotkeys Grid
            DrawSysKeyGridRow(cfg, ControlAction.Pause, "sys_Pause", ControlAction.QuickRestart, "sys_QuickRestart");
            DrawSysKeyGridRow(cfg, ControlAction.RestartFromIntro, "sys_RestartFromIntro", ControlAction.FreeCamera, "sys_FreeCamera");
            DrawSysKeyGridRow(cfg, ControlAction.Fullscreen, "sys_Fullscreen", ControlAction.Screenshot, "sys_Screenshot");
            DrawSysKeyGridRow(cfg, ControlAction.OpenMenu, "sys_OpenMenu", ControlAction.Mute, "sys_Mute");
            GUILayout.EndVertical();
        }

        private void DrawPresetButton(PCConfig cfg, int idx)
        {
            if (GUILayout.Button(PCLocale.T(cfg, "preset_" + idx), PCMenuTheme.StyleButton, GUILayout.Height(28f)))
            {
                cfg.ApplyKeyPreset(idx);
                m_rebinding = null;
                cfg.Save();
                ShowToast(PCLocale.T(cfg, "toast_preset_applied", PCLocale.T(cfg, "preset_" + idx)));
            }
        }

        private void DrawKeyPairRow(PCConfig cfg, string label, ControlAction pri, ControlAction sec)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, PCMenuTheme.StyleLabel);
            GUILayout.FlexibleSpace();
            DrawKeyCell(cfg, pri, 104f);
            DrawKeyCell(cfg, sec, 104f);
            GUILayout.EndHorizontal();
        }

        private void DrawSysKeyGridRow(PCConfig cfg, ControlAction leftAct, string leftKey, ControlAction rightAct, string rightKey)
        {
            GUILayout.BeginHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label(PCLocale.T(cfg, leftKey), PCMenuTheme.StyleLabel);
            GUILayout.FlexibleSpace();
            DrawKeyCell(cfg, leftAct, 80f);
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            GUILayout.Label(PCLocale.T(cfg, rightKey), PCMenuTheme.StyleLabel);
            GUILayout.FlexibleSpace();
            DrawKeyCell(cfg, rightAct, 80f);
            GUILayout.EndHorizontal();
            GUILayout.EndHorizontal();
        }

        private void DrawKeyCell(PCConfig cfg, ControlAction act, float width)
        {
            bool waiting = (m_rebinding.HasValue && m_rebinding.Value == act);
            string btnTxt = waiting ? PCLocale.T(cfg, "press_key_short") : PCLocale.FormatKey(cfg.GetKey(act));
            GUIStyle st = waiting ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton;
            if (GUILayout.Button(btnTxt, st, GUILayout.Width(width), GUILayout.Height(26f)))
            {
                m_rebinding = waiting ? (ControlAction?)null : act;
            }
            Event ev = Event.current;
            if (ev != null && ev.type == EventType.MouseDown && ev.button == 1)
            {
                Rect lastRect = GUILayoutUtility.GetLastRect();
                if (lastRect.Contains(ev.mousePosition))
                {
                    if (waiting) m_rebinding = null;
                    cfg.SetKey(act, KeyCode.None);
                    cfg.Save();
                    ShowToast(PCLocale.T(cfg, "toast_key_cleared", PCLocale.T(cfg, "act_" + act.ToString())));
                    ev.Use();
                }
            }
        }

        private void DrawTabAudioAndUX(PCConfig cfg)
        {
            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            DrawCardHeaderWithReset(cfg, "sec_audio", delegate
            {
                AudioManager audioMgr = AudioManager.Instance;
                if (audioMgr != null)
                {
                    audioMgr.MusicVolume = 0.5f;
                    if (audioMgr.MusicVolumeSlider != null) audioMgr.MusicVolumeSlider.sliderValue = 0.5f;
                    audioMgr.SoundVolume = 0.75f;
                    if (audioMgr.SoundVolumeSlider != null) audioMgr.SoundVolumeSlider.sliderValue = 0.75f;
                }
                cfg.MasterMuted = false;
                cfg.Save();
            });
            GUILayout.Space(4f);

            AudioManager am = AudioManager.Instance;
            float musicV = (am != null) ? am.MusicVolume : 0.5f;
            float sfxV = (am != null) ? am.SoundVolume : 0.75f;

            GUILayout.Label(PCLocale.T(cfg, "lbl_music_vol", Mathf.RoundToInt(musicV * 100f)), PCMenuTheme.StyleLabel);
            float newMusicV = GUILayout.HorizontalSlider(musicV, 0f, 1f);
            if (am != null && Mathf.Abs(newMusicV - musicV) > 0.01f)
            {
                am.MusicVolume = newMusicV;
                if (am.MusicVolumeSlider != null) am.MusicVolumeSlider.sliderValue = newMusicV;
            }

            GUILayout.Label(PCLocale.T(cfg, "lbl_sfx_vol", Mathf.RoundToInt(sfxV * 100f)), PCMenuTheme.StyleLabel);
            float newSfxV = GUILayout.HorizontalSlider(sfxV, 0f, 1f);
            if (am != null && Mathf.Abs(newSfxV - sfxV) > 0.01f)
            {
                am.SoundVolume = newSfxV;
                if (am.SoundVolumeSlider != null) am.SoundVolumeSlider.sliderValue = newSfxV;
            }

            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_master_mute", PCLocale.FormatKey(cfg.GetKey(ControlAction.Mute))), cfg.MasterMuted, delegate(bool v)
            {
                cfg.MasterMuted = v;
                cfg.Save();
            });
            GUILayout.EndVertical();

            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            DrawCardHeaderWithReset(cfg, "sec_windows_ux", delegate
            {
                cfg.ResetWindowsUxDefaults();
                GameLocalization.ApplyLanguage(cfg.GameLanguage);
                cfg.Save();
            });
            GUILayout.Space(4f);

            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_focus_pause"), cfg.PauseOnFocusLoss, delegate(bool v) { cfg.PauseOnFocusLoss = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_bg_mute"), cfg.MuteInBackground, delegate(bool v) { cfg.MuteInBackground = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_skip_intro"), cfg.SkipIntroCamera, delegate(bool v) { cfg.SkipIntroCamera = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_show_fps"), cfg.ShowFpsHud, delegate(bool v) { cfg.ShowFpsHud = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_key_hints"), cfg.ShowKeyHints, delegate(bool v) { cfg.ShowKeyHints = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_corner_btn"), cfg.ShowCornerMenuButton, delegate(bool v) { cfg.ShowCornerMenuButton = v; cfg.Save(); });

            GUILayout.Space(6f);
            GUILayout.Label(PCLocale.T(cfg, "lbl_menu_lang"), PCMenuTheme.StyleLabelMuted);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("简体中文", cfg.Language == "zh" ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
            {
                cfg.Language = "zh";
                cfg.Save();
                ShowToast(PCLocale.T(cfg, "toast_menu_lang_zh"));
            }
            if (GUILayout.Button("English", cfg.Language == "en" ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
            {
                cfg.Language = "en";
                cfg.Save();
                ShowToast(PCLocale.T(cfg, "toast_menu_lang_en"));
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label(PCLocale.T(cfg, "lbl_game_lang"), PCMenuTheme.StyleLabelMuted);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("简体中文", cfg.GameLanguage == "zh" ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
            {
                cfg.GameLanguage = "zh";
                cfg.Save();
                GameLocalization.ApplyLanguage("zh");
                ShowToast(PCLocale.T(cfg, "toast_game_lang_zh"));
            }
            if (GUILayout.Button("English", cfg.GameLanguage == "en" ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
            {
                cfg.GameLanguage = "en";
                cfg.Save();
                GameLocalization.ApplyLanguage("en");
                ShowToast(PCLocale.T(cfg, "toast_game_lang_en"));
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(6f);
            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            DrawCardHeaderWithReset(cfg, "sec_v194", delegate
            {
                cfg.ResetV194Defaults();
                cfg.Save();
            });
            GUILayout.Space(4f);

            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_enable_saveme"), cfg.EnableSaveMe, delegate(bool v) { cfg.EnableSaveMe = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_enable_milestones"), cfg.EnableMilestones, delegate(bool v) { cfg.EnableMilestones = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_spawn_megacoin"), cfg.EnableSpawnMegaCoin, delegate(bool v) { cfg.EnableSpawnMegaCoin = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_spawn_magnet"), cfg.EnableSpawnMagnet, delegate(bool v) { cfg.EnableSpawnMagnet = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_spawn_invinc"), cfg.EnableSpawnInvisibility, delegate(bool v) { cfg.EnableSpawnInvisibility = v; cfg.Save(); });
            DrawToggleRow(cfg, PCLocale.T(cfg, "lbl_spawn_boost"), cfg.EnableSpawnBoost, delegate(bool v) { cfg.EnableSpawnBoost = v; cfg.Save(); });

            GUILayout.Space(4f);
            bool canClaim = V194Features.CanClaimDailySupply(cfg);
            if (GUILayout.Button(
                PCLocale.T(cfg, canClaim ? "btn_daily_supply" : "btn_daily_claimed"),
                canClaim ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton,
                GUILayout.Height(30f)))
            {
                if (V194Features.ClaimDailySupply(cfg))
                {
                    ShowToast(PCLocale.T(cfg, "toast_daily_claimed"));
                }
            }
            GUILayout.EndVertical();
        }

        private void DrawTabSaveManager(PCConfig cfg, PCModHost host)
        {
            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            GUILayout.Label(PCLocale.T(cfg, "sec_save"), PCMenuTheme.StyleSectionHeader);
            GUILayout.Space(4f);

            int coins = 0, bestScore = 0, bestDist = 0, plays = 0;
            try
            {
                if (RecordManager.Instance != null && PlayerManager.Instance != null)
                {
                    int pid = PlayerManager.Instance.GetActivePlayer();
                    RecordManager.cPlayerRecord rec = RecordManager.Instance.FindOrCreatePlayerRecord(pid);
                    if (rec != null)
                    {
                        coins = rec.coinCount;
                        bestScore = rec.bestScore;
                        bestDist = rec.bestDistanceScore;
                        plays = rec.lifetimePlays;
                    }
                }
            }
            catch {}

            GUILayout.Label(PCLocale.T(cfg, "lbl_stats_line", coins, bestScore, bestDist, plays), PCMenuTheme.StyleLabel);
            GUILayout.Label(PCLocale.T(cfg, "lbl_save_path", SaveManager.GetSavesDirectory()), PCMenuTheme.StyleLabelMuted);
            GUILayout.Label(PCLocale.T(cfg, "lbl_ini_path", cfg.IniPath), PCMenuTheme.StyleLabelMuted);
            GUILayout.Space(6f);

            GUILayout.BeginHorizontal();
            GUILayout.Label(PCLocale.T(cfg, "lbl_slot_name"), PCMenuTheme.StyleLabelMuted, GUILayout.Width(86f));
            m_newSlotLabel = GUILayout.TextField(m_newSlotLabel, 24);
            if (GUILayout.Button(PCLocale.T(cfg, "btn_new_slot"), PCMenuTheme.StyleButtonAccent, GUILayout.Width(115f)))
            {
                string created = SaveManager.CreateSlotSnapshot(m_newSlotLabel);
                if (!string.IsNullOrEmpty(created))
                {
                    InvalidateSlots();
                    ShowToast(PCLocale.T(cfg, "toast_slot_saved", created));
                }
                else
                {
                    ShowToast(PCLocale.T(cfg, "toast_no_save"));
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(PCLocale.T(cfg, "btn_open_save"), PCMenuTheme.StyleButton))
            {
                Win32Window.OpenFolder(SaveManager.GetSavesDirectory());
            }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_del_cur_save"), PCMenuTheme.StyleButtonDanger))
            {
                ShowResetSaveConfirm = true;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            // Slots List
            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            GUILayout.Label(PCLocale.T(cfg, "sec_slots"), PCMenuTheme.StyleSectionHeader);
            GUILayout.Space(4f);

            if (m_cachedSlots == null || Time.realtimeSinceStartup >= m_nextSlotRefreshTime)
            {
                m_cachedSlots = SaveManager.ListSlots();
                m_nextSlotRefreshTime = Time.realtimeSinceStartup + 2.0f;
            }

            if (m_cachedSlots == null || m_cachedSlots.Count == 0)
            {
                GUILayout.Label(PCLocale.T(cfg, "lbl_no_slots"), PCMenuTheme.StyleLabelMuted);
            }
            else
            {
                for (int i = 0; i < m_cachedSlots.Count; i++)
                {
                    SaveSlotInfo slot = m_cachedSlots[i];
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(
                        slot.Name + " (" + slot.Modified.ToString("MM-dd HH:mm") + ")",
                        PCMenuTheme.StyleLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button(PCLocale.T(cfg, "btn_slot_load"), PCMenuTheme.StyleButtonAccent, GUILayout.Width(58f)))
                    {
                        if (SaveManager.LoadSlot(slot))
                        {
                            ShowToast(PCLocale.T(cfg, "toast_slot_loaded", slot.Name));
                        }
                    }
                    if (GUILayout.Button(PCLocale.T(cfg, "btn_slot_del"), PCMenuTheme.StyleButtonDanger, GUILayout.Width(58f)))
                    {
                        m_pendingDeleteSlot = slot;
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndVertical();

            // Screenshots Tool
            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            GUILayout.Label(PCLocale.T(cfg, "sec_tools"), PCMenuTheme.StyleSectionHeader);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(PCLocale.T(cfg, "btn_take_shot", PCLocale.FormatKey(cfg.GetKey(ControlAction.Screenshot))), PCMenuTheme.StyleButton))
            {
                CloseMenu(cfg);
                if (host != null) host.CaptureTimestampedScreenshot("toast_shot");
            }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_open_shots"), PCMenuTheme.StyleButton))
            {
                string shotsDir = Path.Combine(PCConfig.GetExecutableDirectory(), "Screenshots");
                Win32Window.OpenFolder(shotsDir);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawTabMods(PCConfig cfg)
        {
            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            DrawCardHeaderWithReset(cfg, "sec_mod_survival", delegate
            {
                ModManager.GodMode = false;
                ModManager.InfiniteWings = false;
                ModManager.NoStumble = false;
                ModManager.AutoTurn = false;
            });
            GUILayout.Space(4f);

            DrawToggleRow(cfg, PCLocale.T(cfg, "mod_god"), ModManager.GodMode, delegate(bool v) { ModManager.GodMode = v; });
            DrawToggleRow(cfg, PCLocale.T(cfg, "mod_inf_wings"), ModManager.InfiniteWings, delegate(bool v) { ModManager.InfiniteWings = v; });
            DrawToggleRow(cfg, PCLocale.T(cfg, "mod_no_stumble"), ModManager.NoStumble, delegate(bool v) { ModManager.NoStumble = v; });
            DrawToggleRow(cfg, PCLocale.T(cfg, "mod_auto_turn"), ModManager.AutoTurn, delegate(bool v) { ModManager.AutoTurn = v; });
            GUILayout.EndVertical();

            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            DrawCardHeaderWithReset(cfg, "sec_mod_physics", delegate
            {
                ModManager.PermanentMagnet = false;
                ModManager.SuperJump = false;
                ModManager.HyperCoins = false;
                ModManager.TimeScale = 1.0f;
                ModManager.SpeedMultiplier = 1.0f;
            });
            GUILayout.Space(4f);

            DrawToggleRow(cfg, PCLocale.T(cfg, "mod_perm_magnet"), ModManager.PermanentMagnet, delegate(bool v) { ModManager.PermanentMagnet = v; });
            DrawToggleRow(cfg, PCLocale.T(cfg, "mod_super_jump"), ModManager.SuperJump, delegate(bool v) { ModManager.SuperJump = v; });
            DrawToggleRow(cfg, PCLocale.T(cfg, "mod_hyper_coins"), ModManager.HyperCoins, delegate(bool v) { ModManager.HyperCoins = v; });

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(PCLocale.T(cfg, "btn_boost"), PCMenuTheme.StyleButton)) { ModManager.TriggerBoost(false); ShowToast(PCLocale.T(cfg, "toast_mod_updated")); }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_megaboost"), PCMenuTheme.StyleButton)) { ModManager.TriggerBoost(true); ShowToast(PCLocale.T(cfg, "toast_mod_updated")); }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_magnet"), PCMenuTheme.StyleButton)) { ModManager.TriggerMagnet(); ShowToast(PCLocale.T(cfg, "toast_mod_updated")); }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_invinc"), PCMenuTheme.StyleButton)) { ModManager.TriggerInvincibility(); ShowToast(PCLocale.T(cfg, "toast_mod_updated")); }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_wings"), PCMenuTheme.StyleButton)) { ModManager.TriggerAngelWings(); ShowToast(PCLocale.T(cfg, "toast_mod_updated")); }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label(PCLocale.T(cfg, "mod_timescale"), PCMenuTheme.StyleLabelMuted);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < s_timeScaleChoices.Length; i++)
            {
                float ts = s_timeScaleChoices[i];
                bool cur = Mathf.Abs(ModManager.TimeScale - ts) < 0.05f;
                if (GUILayout.Button(ts.ToString("0.##") + "x", cur ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
                {
                    ModManager.TimeScale = ts;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label(PCLocale.T(cfg, "mod_speedmult", ModManager.SpeedMultiplier.ToString("0.0")), PCMenuTheme.StyleLabel);
            float sm = GUILayout.HorizontalSlider(ModManager.SpeedMultiplier, 0.5f, 2.5f);
            if (Mathf.Abs(sm - ModManager.SpeedMultiplier) > 0.04f)
            {
                ModManager.SpeedMultiplier = Mathf.Round(sm * 10f) / 10f;
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            GUILayout.Label(PCLocale.T(cfg, "sec_mod_econ"), PCMenuTheme.StyleSectionHeader);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1,000 金币", PCMenuTheme.StyleButton)) { ModManager.AddCoinsToRecord(1000); ShowToast(PCLocale.T(cfg, "toast_mod_updated")); }
            if (GUILayout.Button("+10,000 金币", PCMenuTheme.StyleButton)) { ModManager.AddCoinsToRecord(10000); ShowToast(PCLocale.T(cfg, "toast_mod_updated")); }
            if (GUILayout.Button("+100,000 金币", PCMenuTheme.StyleButton)) { ModManager.AddCoinsToRecord(100000); ShowToast(PCLocale.T(cfg, "toast_mod_updated")); }
            GUILayout.EndHorizontal();

            if (GUILayout.Button(PCLocale.T(cfg, "btn_unlock_all"), PCMenuTheme.StyleButtonAccent, GUILayout.Height(30f)))
            {
                ModManager.UnlockAllAndMaxUpgrades();
                ShowToast(PCLocale.T(cfg, "toast_mod_updated"));
            }

            GUILayout.Space(4f);
            GUILayout.Label(PCLocale.T(cfg, "lbl_switch_char"), PCMenuTheme.StyleLabelMuted);
            int activeChar = 0;
            try
            {
                if (RecordManager.Instance != null && PlayerManager.Instance != null)
                {
                    activeChar = RecordManager.Instance.GetActiveCharacter(PlayerManager.Instance.GetActivePlayer());
                }
            }
            catch {}

            GUILayout.BeginHorizontal();
            for (int i = 0; i < 4; i++)
            {
                if (GUILayout.Button(s_charNames[i], activeChar == i ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
                {
                    ModManager.SwitchCharacter(i);
                    ShowToast(PCLocale.T(cfg, "toast_mod_updated"));
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (int i = 4; i < s_charNames.Length; i++)
            {
                if (GUILayout.Button(s_charNames[i], activeChar == i ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton))
                {
                    ModManager.SwitchCharacter(i);
                    ShowToast(PCLocale.T(cfg, "toast_mod_updated"));
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            GUILayout.Label(PCLocale.T(cfg, "sec_mod_death"), PCMenuTheme.StyleSectionHeader);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(PCLocale.T(cfg, "btn_death_unknown"), PCMenuTheme.StyleButton))
            {
                CloseMenu(cfg);
                ModManager.TriggerDeathPreview(CharacterPlayer.DeathTypes.kDeathTypeUnknown);
            }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_death_burnt"), PCMenuTheme.StyleButton))
            {
                CloseMenu(cfg);
                ModManager.TriggerDeathPreview(CharacterPlayer.DeathTypes.kDeathTypeBurnt);
            }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_death_eaten"), PCMenuTheme.StyleButton))
            {
                CloseMenu(cfg);
                ModManager.TriggerDeathPreview(CharacterPlayer.DeathTypes.kDeathTypeEaten);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawTabSystem(PCConfig cfg, PCModHost host)
        {
            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            GUILayout.Label(PCLocale.T(cfg, "sec_restart"), PCMenuTheme.StyleSectionHeader);
            GUILayout.Space(4f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(PCLocale.T(cfg, "btn_restart_from_intro"), PCMenuTheme.StyleButtonAccent, GUILayout.Height(32f)))
            {
                if (host != null) host.RestartFromIntroCutscene();
            }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_replay_title"), PCMenuTheme.StyleButton, GUILayout.Height(32f)))
            {
                if (host != null) host.ReplayTitleFlyIn();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(PCLocale.T(cfg, "btn_enter_freecam", PCLocale.FormatKey(cfg.GetKey(ControlAction.FreeCamera))), PCMenuTheme.StyleButtonAccent, GUILayout.Height(30f)))
            {
                CloseMenu(cfg);
                if (host != null && host.FreeCamera != null) host.FreeCamera.Toggle(cfg, this);
            }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_quick_run"), PCMenuTheme.StyleButton, GUILayout.Height(30f)))
            {
                if (host != null) host.QuickRestartRun();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            GUILayout.Label(PCLocale.T(cfg, "sec_guide"), PCMenuTheme.StyleSectionHeader);
            GUILayout.Space(4f);
            GUILayout.Label(PCLocale.T(cfg, "guide_text"), PCMenuTheme.StyleLabel);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            GUILayout.Label(PCLocale.T(cfg, "sec_diag"), PCMenuTheme.StyleSectionHeader);
            GUILayout.Space(4f);
            string diag = string.Format("Author: {0}  |  Version: {1}  |  Unity {2}\nGPU: {3} ({4})\nViewport: {5}x{6}  |  CJK Font: {7}",
                PCConfig.AppAuthor,
                PCConfig.AppVersion,
                Application.unityVersion,
                SystemInfo.graphicsDeviceName,
                SystemInfo.graphicsDeviceVersion,
                Screen.width, Screen.height,
                PCMenuTheme.IsCJKSupported ? "OK" : "Fallback");
            GUILayout.Label(diag, PCMenuTheme.StyleLabelMuted);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(PCMenuTheme.StyleCard);
            GUILayout.BeginHorizontal();
            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.IsGameStarted)
            {
                if (GUILayout.Button(PCLocale.T(cfg, "btn_to_mainmenu"), PCMenuTheme.StyleButton, GUILayout.Height(34f)))
                {
                    CloseMenu(cfg);
                    if (PauseMenu.Instance != null) PauseMenu.Instance.HideAll();
                    if (EndGameUI.Instance != null) EndGameUI.Instance.HideAll();
                    gc.ResetTutorial();
                    gc.SnapMainMenu();
                }
            }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_reset_cfg"), PCMenuTheme.StyleButton, GUILayout.Height(34f)))
            {
                cfg.ResetAllDefaults();
                GameLocalization.ApplyLanguage(cfg.GameLanguage);
                DisplayAdapter.ApplyGraphics(cfg);
                DisplayAdapter.ApplyWindowMode(cfg);
                Win32Window.SetAlwaysOnTop(cfg.AlwaysOnTop);
                cfg.Save();
                ShowToast(PCLocale.T(cfg, "toast_cfg_reset"));
            }
            if (GUILayout.Button(PCLocale.T(cfg, "btn_exit_game"), PCMenuTheme.StyleButtonDanger, GUILayout.Height(34f)))
            {
                ShowExitConfirm = true;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawCardHeaderWithReset(PCConfig cfg, string titleKey, Action onReset)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(PCLocale.T(cfg, titleKey), PCMenuTheme.StyleSectionHeader);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(PCLocale.T(cfg, "btn_reset_section"), PCMenuTheme.StyleButton, GUILayout.Width(76f), GUILayout.Height(24f)))
            {
                onReset();
                ShowToast(PCLocale.T(cfg, "toast_section_reset"));
            }
            GUILayout.EndHorizontal();
        }

        private void DrawToggleRow(PCConfig cfg, string label, bool current, Action<bool> onChanged)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, PCMenuTheme.StyleLabel);
            GUILayout.FlexibleSpace();
            GUIStyle st = current ? PCMenuTheme.StyleToggleOn : PCMenuTheme.StyleToggleOff;
            string txt = PCLocale.T(cfg, current ? "on" : "off");
            if (GUILayout.Button(txt, st, GUILayout.Width(74f)))
            {
                onChanged(!current);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawConfirmDialog(string title, string body, string okText, string cancelText, Action onOk, Action onCancel)
        {
            PCMenuTheme.DrawBackdrop(new Rect(0f, 0f, Screen.width, Screen.height));
            float dw = Mathf.Clamp(Screen.width * 0.80f, 300f, 440f);
            float dh = 195f;
            Rect r = new Rect((Screen.width - dw) * 0.5f, (Screen.height - dh) * 0.5f, dw, dh);
            GUILayout.BeginArea(r, PCMenuTheme.StyleWindow);
            GUILayout.Label(title, PCMenuTheme.StyleTitle);
            GUILayout.Space(8f);
            GUILayout.Label(body, PCMenuTheme.StyleLabel);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(cancelText, PCMenuTheme.StyleButton, GUILayout.Height(34f)))
            {
                onCancel();
            }
            GUILayout.Space(10f);
            if (GUILayout.Button(okText, PCMenuTheme.StyleButtonDanger, GUILayout.Height(34f)))
            {
                onOk();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawToast(float yOffset)
        {
            if (string.IsNullOrEmpty(m_toastText)) return;
            if (Time.realtimeSinceStartup > m_toastExpire)
            {
                m_toastText = null;
                return;
            }
            GUIContent content = new GUIContent(m_toastText);
            Vector2 sz = PCMenuTheme.StyleToast.CalcSize(content);
            float tw = Mathf.Min(Screen.width - 24f, sz.x + 12f);
            Rect r = new Rect((Screen.width - tw) * 0.5f, yOffset, tw, sz.y + 4f);
            GUI.Label(r, content, PCMenuTheme.StyleToast);
        }
    }
}
