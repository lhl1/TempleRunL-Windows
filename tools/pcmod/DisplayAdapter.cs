using System;
using UnityEngine;

namespace TempleRunPCMod
{
    public static class DisplayAdapter
    {
        private static Camera s_backdropCam = null;
        private static Camera s_cachedGuiCam = null;
        private static int s_pendingWinFrames = 0;
        private static float s_nextScrollScanTime = 0f;

        private static readonly Rect s_fullRect = new Rect(0f, 0f, 1f, 1f);

        public static void ApplyGraphics(PCConfig cfg)
        {
            if (cfg == null) return;
            try
            {
                Application.runInBackground = true;
                QualitySettings.vSyncCount = cfg.VSync ? 1 : 0;
                Application.targetFrameRate = cfg.VSync ? -1 : (cfg.TargetFPS <= 0 ? -1 : cfg.TargetFPS);
                QualitySettings.antiAliasing = cfg.MSAA;
                QualitySettings.anisotropicFiltering = cfg.Anisotropic
                    ? AnisotropicFiltering.ForceEnable
                    : AnisotropicFiltering.Disable;
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] ApplyGraphics warning: " + ex.Message);
            }
        }

        public static void ApplyWindowMode(PCConfig cfg)
        {
            if (cfg == null) return;
            try
            {
                if (cfg.WindowMode == WindowModeType.Windowed)
                {
                    if (Screen.fullScreen) Screen.SetResolution(cfg.WindowWidth, cfg.WindowHeight, false);
                    else if (Screen.width != cfg.WindowWidth || Screen.height != cfg.WindowHeight)
                        Screen.SetResolution(cfg.WindowWidth, cfg.WindowHeight, false);
                    s_pendingWinFrames = 2;
                }
                else if (cfg.WindowMode == WindowModeType.Borderless)
                {
                    int mw, mh;
                    if (!Win32Window.GetCurrentMonitorSize(out mw, out mh))
                    {
                        Resolution desk = Screen.currentResolution;
                        mw = desk.width > 100 ? desk.width : 1920;
                        mh = desk.height > 100 ? desk.height : 1080;
                    }
                    Screen.SetResolution(mw, mh, false);
                    s_pendingWinFrames = 2;
                }
                else if (cfg.WindowMode == WindowModeType.Fullscreen)
                {
                    Win32Window.ApplyBorderless(false, cfg.WindowWidth, cfg.WindowHeight, false);
                    int fw = cfg.WindowWidth;
                    int fh = cfg.WindowHeight;
                    if (fw < 800 || fh < 600)
                    {
                        Resolution desk = Screen.currentResolution;
                        fw = desk.width > 100 ? desk.width : 1920;
                        fh = desk.height > 100 ? desk.height : 1080;
                    }
                    Screen.SetResolution(fw, fh, true);
                    s_pendingWinFrames = 0;
                }
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] ApplyWindowMode warning: " + ex.Message);
            }
        }

        public static void TickPendingWindowAdjust(PCConfig cfg)
        {
            if (cfg == null) return;
            if (s_pendingWinFrames > 0)
            {
                s_pendingWinFrames--;
                if (s_pendingWinFrames == 0)
                {
                    if (cfg.WindowMode == WindowModeType.Borderless)
                    {
                        Win32Window.ApplyBorderless(true, cfg.WindowWidth, cfg.WindowHeight, cfg.AlwaysOnTop);
                    }
                    else if (cfg.WindowMode == WindowModeType.Windowed)
                    {
                        Win32Window.ApplyBorderless(false, cfg.WindowWidth, cfg.WindowHeight, cfg.AlwaysOnTop);
                    }
                }
            }
        }

        public static void EnforceCamerasAndScroll(PCConfig cfg)
        {
            if (cfg == null) return;

            Camera mainCam = null;
            if (GameController.SharedInstance != null && GameController.SharedInstance.MainCamera != null)
            {
                mainCam = GameController.SharedInstance.MainCamera.camera;
            }
            if (mainCam == null) mainCam = Camera.main;

            Camera guiCam = s_cachedGuiCam;
            if (guiCam == null)
            {
                UICamera uc = UnityEngine.Object.FindObjectOfType(typeof(UICamera)) as UICamera;
                if (uc != null) guiCam = uc.camera;
                if (guiCam == null)
                {
                    GameObject guiGo = GameObject.Find("GUI Camera");
                    if (guiGo != null) guiCam = guiGo.camera;
                }
                s_cachedGuiCam = guiCam;
            }

            if (mainCam != null)
            {
                if (Mathf.Abs(mainCam.fieldOfView - cfg.CameraFOV) > 0.05f)
                {
                    mainCam.fieldOfView = cfg.CameraFOV;
                }
            }

            Rect targetRect = s_fullRect;
            if (cfg.AspectMode == AspectModeType.Classic9x16 && Screen.height > 0)
            {
                float curAspect = (float)Screen.width / (float)Screen.height;
                float targetAspect = 9f / 16f;
                if (curAspect > targetAspect + 0.01f)
                {
                    float w = targetAspect / curAspect;
                    targetRect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
                    EnsureBackdropCamera(true);
                }
                else if (curAspect < targetAspect - 0.01f)
                {
                    float h = curAspect / targetAspect;
                    targetRect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
                    EnsureBackdropCamera(true);
                }
                else
                {
                    EnsureBackdropCamera(false);
                }
            }
            else
            {
                EnsureBackdropCamera(false);
            }

            if (mainCam != null && !RectApprox(mainCam.rect, targetRect))
            {
                mainCam.rect = targetRect;
            }
            if (guiCam != null && !RectApprox(guiCam.rect, targetRect))
            {
                guiCam.rect = targetRect;
            }

            if (Time.realtimeSinceStartup >= s_nextScrollScanTime)
            {
                s_nextScrollScanTime = Time.realtimeSinceStartup + 0.35f;
                try
                {
                    UnityEngine.Object[] panels = UnityEngine.Object.FindObjectsOfType(typeof(UIDraggablePanel));
                    if (panels != null)
                    {
                        for (int i = 0; i < panels.Length; i++)
                        {
                            UIDraggablePanel dp = panels[i] as UIDraggablePanel;
                            if (dp != null && Mathf.Abs(dp.scrollWheelFactor - cfg.MouseScrollSpeed) > 0.01f)
                            {
                                dp.scrollWheelFactor = cfg.MouseScrollSpeed;
                            }
                        }
                    }
                }
                catch {}
            }
        }

        private static bool RectApprox(Rect a, Rect b)
        {
            return Mathf.Abs(a.x - b.x) < 0.002f &&
                   Mathf.Abs(a.y - b.y) < 0.002f &&
                   Mathf.Abs(a.width - b.width) < 0.002f &&
                   Mathf.Abs(a.height - b.height) < 0.002f;
        }

        private static void EnsureBackdropCamera(bool enabled)
        {
            if (s_backdropCam == null)
            {
                if (!enabled) return;
                GameObject go = new GameObject("TR_PC_BackdropCamera");
                UnityEngine.Object.DontDestroyOnLoad(go);
                s_backdropCam = go.AddComponent<Camera>();
                s_backdropCam.depth = -100f;
                s_backdropCam.clearFlags = CameraClearFlags.SolidColor;
                s_backdropCam.backgroundColor = Color.black;
                s_backdropCam.cullingMask = 0;
                s_backdropCam.rect = s_fullRect;
            }
            if (s_backdropCam.enabled != enabled)
            {
                s_backdropCam.enabled = enabled;
            }
        }
    }
}
