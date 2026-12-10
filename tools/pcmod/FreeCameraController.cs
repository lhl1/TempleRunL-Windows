using System;
using UnityEngine;

namespace TempleRunPCMod
{
    public sealed class FreeCameraController
    {
        public bool IsActive = false;
        public int TimeMode = 0; // 0 = Freeze (0x), 1 = SlowMo (0.25x), 2 = Live (1.0x)
        public bool HideGameUI = false;
        public bool MouseLookLocked = false;
        public float MoveSpeed = 65f;
        public float Fov = 50f;

        private float m_yaw = 0f;
        private float m_pitch = 0f;

        private Vector3 m_origPos;
        private Quaternion m_origRot;
        private float m_origFov = 50f;
        private float m_origTimeScale = 1f;
        private bool m_origAudioPause = false;
        private bool m_origGameCamEnabled = true;
        private bool m_origGuiCamEnabled = true;

        private Vector2 m_lastMousePos;
        private bool m_draggingLook = false;
        private bool m_mouseAxisBroken = false;

        private Rect m_topBarRect = new Rect(0f, 0f, 0f, 0f);
        private Rect m_bottomBarRect = new Rect(0f, 0f, 0f, 0f);

        public void Enter(PCConfig cfg)
        {
            if (IsActive) return;
            Camera mainCam = GetMainCamera();
            if (mainCam == null) return;

            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.MainCamera != null)
            {
                m_origGameCamEnabled = gc.MainCamera.enabled;
                gc.MainCamera.enabled = false;
            }

            Camera guiCam = GetGuiCamera();
            if (guiCam != null)
            {
                m_origGuiCamEnabled = guiCam.enabled;
            }

            m_origPos = mainCam.transform.position;
            m_origRot = mainCam.transform.rotation;
            m_origFov = mainCam.fieldOfView;
            m_origTimeScale = Time.timeScale;
            m_origAudioPause = AudioListener.pause;

            Vector3 euler = mainCam.transform.eulerAngles;
            m_yaw = euler.y;
            m_pitch = NormalizeAngle(euler.x);
            m_pitch = Mathf.Clamp(m_pitch, -88f, 88f);
            Fov = m_origFov;

            TimeMode = 0;
            HideGameUI = false;
            MouseLookLocked = false;
            m_draggingLook = false;

            ApplyTimeMode();
            IsActive = true;
        }

        public void Exit(PCConfig cfg)
        {
            if (!IsActive) return;
            IsActive = false;
            Screen.lockCursor = false;

            Camera mainCam = GetMainCamera();
            if (mainCam != null)
            {
                mainCam.transform.position = m_origPos;
                mainCam.transform.rotation = m_origRot;
                mainCam.fieldOfView = (cfg != null) ? cfg.CameraFOV : m_origFov;
            }

            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.MainCamera != null)
            {
                gc.MainCamera.enabled = m_origGameCamEnabled;
            }

            Camera guiCam = GetGuiCamera();
            if (guiCam != null)
            {
                guiCam.enabled = m_origGuiCamEnabled;
            }

            if (ModManager.IsPausedByExternalMenu)
            {
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            else
            {
                Time.timeScale = (gc != null && gc.IsPaused) ? 0f : ModManager.TimeScale;
                AudioListener.pause = false;
            }
        }

        public void Toggle(PCConfig cfg, PCMenuUI menuUi)
        {
            if (IsActive)
            {
                Exit(cfg);
                if (menuUi != null) menuUi.ShowToast(PCLocale.T(cfg, "toast_freecam_off"));
            }
            else
            {
                Enter(cfg);
                if (IsActive && menuUi != null) menuUi.ShowToast(PCLocale.T(cfg, "toast_freecam_on"));
            }
        }

        public void ResetToOrigin()
        {
            Camera mainCam = GetMainCamera();
            if (mainCam == null) return;
            mainCam.transform.position = m_origPos;
            mainCam.transform.rotation = m_origRot;
            Vector3 euler = m_origRot.eulerAngles;
            m_yaw = euler.y;
            m_pitch = Mathf.Clamp(NormalizeAngle(euler.x), -88f, 88f);
            Fov = m_origFov;
            mainCam.fieldOfView = Fov;
        }

        public void SetPoseForTesting(Vector3 pos, Quaternion rot, float fov)
        {
            Camera mainCam = GetMainCamera();
            if (mainCam == null) return;
            mainCam.transform.position = pos;
            mainCam.transform.rotation = rot;
            Vector3 euler = rot.eulerAngles;
            m_yaw = euler.y;
            m_pitch = Mathf.Clamp(NormalizeAngle(euler.x), -88f, 88f);
            Fov = fov;
            mainCam.fieldOfView = fov;
        }

        public void Update(float realDt, PCConfig cfg, PCMenuUI menuUi, PCModHost host)
        {
            if (!IsActive) return;

            // Keep GameCamera disabled while FreeCam owns the camera
            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.MainCamera != null && gc.MainCamera.enabled)
            {
                gc.MainCamera.enabled = false;
            }

            Camera mainCam = GetMainCamera();
            if (mainCam == null)
            {
                Exit(cfg);
                return;
            }

            Camera guiCam = GetGuiCamera();
            if (guiCam != null)
            {
                bool desiredGui = !HideGameUI;
                if (guiCam.enabled != desiredGui) guiCam.enabled = desiredGui;
            }

            // Hotkeys inside FreeCam
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(cfg.GetKey(ControlAction.FreeCamera)))
            {
                Exit(cfg);
                if (menuUi != null) menuUi.ShowToast(PCLocale.T(cfg, "toast_freecam_off"));
                return;
            }
            if (Input.GetKeyDown(KeyCode.T))
            {
                TimeMode = (TimeMode + 1) % 3;
                ApplyTimeMode();
            }
            if (Input.GetKeyDown(KeyCode.H))
            {
                HideGameUI = !HideGameUI;
            }
            if (Input.GetKeyDown(KeyCode.L))
            {
                MouseLookLocked = !MouseLookLocked;
                Screen.lockCursor = MouseLookLocked;
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetToOrigin();
            }
            if (Input.GetKeyDown(cfg.GetKey(ControlAction.Screenshot)) && host != null)
            {
                host.CaptureTimestampedScreenshot("toast_shot");
            }

            // Mouse look rotation (Right-drag OR Left-drag outside toolbar OR Locked FPS mode)
            Vector2 guiMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            bool overBar = !HideGameUI && (m_topBarRect.Contains(guiMouse) || m_bottomBarRect.Contains(guiMouse));

            if (MouseLookLocked)
            {
                if (!m_mouseAxisBroken)
                {
                    try
                    {
                        float mx = Input.GetAxis("Mouse X");
                        float my = Input.GetAxis("Mouse Y");
                        m_yaw += mx * 2.5f;
                        m_pitch = Mathf.Clamp(m_pitch - my * 2.5f, -88f, 88f);
                    }
                    catch
                    {
                        m_mouseAxisBroken = true;
                        MouseLookLocked = false;
                        Screen.lockCursor = false;
                    }
                }
            }
            else
            {
                bool rmbDown = Input.GetMouseButtonDown(1);
                bool lmbDown = Input.GetMouseButtonDown(0) && !overBar;
                if (rmbDown || lmbDown)
                {
                    m_draggingLook = true;
                    m_lastMousePos = Input.mousePosition;
                }
                if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1))
                {
                    m_draggingLook = false;
                }
                if (m_draggingLook)
                {
                    Vector2 cur = Input.mousePosition;
                    Vector2 delta = cur - m_lastMousePos;
                    m_lastMousePos = cur;
                    m_yaw += delta.x * 0.28f;
                    m_pitch = Mathf.Clamp(m_pitch - delta.y * 0.28f, -88f, 88f);
                }
            }

            mainCam.transform.rotation = Quaternion.Euler(m_pitch, m_yaw, 0f);

            // Scroll wheel: Ctrl+Wheel adjusts FOV, normal Wheel adjusts Fly Speed
            float scroll = 0f;
            try { scroll = Input.GetAxis("Mouse ScrollWheel"); }
            catch {}
            if (Mathf.Abs(scroll) > 0.001f)
            {
                bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                if (ctrl)
                {
                    Fov = Mathf.Clamp(Fov - scroll * 25f, 15f, 110f);
                }
                else
                {
                    MoveSpeed = Mathf.Clamp(MoveSpeed * (scroll > 0f ? 1.2f : 0.83f), 8f, 350f);
                }
            }
            mainCam.fieldOfView = Fov;

            // Movement using unscaled realDt
            float speed = MoveSpeed;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) speed *= 2.8f;
            if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) speed *= 0.25f;

            Vector3 move = Vector3.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move += mainCam.transform.forward;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move -= mainCam.transform.forward;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move += mainCam.transform.right;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move -= mainCam.transform.right;
            if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space)) move += Vector3.up;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl)) move -= Vector3.up;

            if (move.sqrMagnitude > 0.0001f)
            {
                mainCam.transform.position += move.normalized * speed * realDt;
            }

            ApplyTimeMode();
        }

        private void ApplyTimeMode()
        {
            if (TimeMode == 0)
            {
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            else if (TimeMode == 1)
            {
                Time.timeScale = 0.25f;
                AudioListener.pause = false;
            }
            else
            {
                Time.timeScale = 1.0f;
                AudioListener.pause = false;
            }
        }

        public void DrawOverlay(PCConfig cfg, PCMenuUI menuUi, PCModHost host)
        {
            if (!IsActive || HideGameUI)
            {
                m_topBarRect = new Rect(0f, 0f, 0f, 0f);
                m_bottomBarRect = new Rect(0f, 0f, 0f, 0f);
                return;
            }

            GUISkin prev = PCMenuTheme.BeginSkin();
            try
            {
                float w = Mathf.Min(Screen.width - 16f, 640f);
                float h = 76f;
                m_topBarRect = new Rect((Screen.width - w) * 0.5f, 8f, w, h);

                GUILayout.BeginArea(m_topBarRect, PCMenuTheme.StyleWindow);
                string timeTxt = (TimeMode == 0) ? PCLocale.T(cfg, "fc_time_freeze")
                    : (TimeMode == 1 ? PCLocale.T(cfg, "fc_time_slow") : PCLocale.T(cfg, "fc_time_live"));

                // Row 1: Banner + Exit
                GUILayout.BeginHorizontal();
                GUILayout.Label(
                    PCLocale.T(cfg, "fc_banner", Mathf.RoundToInt(MoveSpeed), Mathf.RoundToInt(Fov)),
                    PCMenuTheme.StyleSectionHeader);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(PCLocale.T(cfg, "fc_btn_exit"), PCMenuTheme.StyleButtonDanger, GUILayout.Width(82f), GUILayout.Height(26f)))
                {
                    Exit(cfg);
                    if (menuUi != null) menuUi.ShowToast(PCLocale.T(cfg, "toast_freecam_off"));
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(2f);

                // Row 2: Action buttons
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(timeTxt, TimeMode == 0 ? PCMenuTheme.StyleButtonAccent : PCMenuTheme.StyleButton, GUILayout.Height(26f)))
                {
                    TimeMode = (TimeMode + 1) % 3;
                    ApplyTimeMode();
                }
                if (GUILayout.Button(PCLocale.T(cfg, "fc_btn_hideui"), PCMenuTheme.StyleButton, GUILayout.Height(26f)))
                {
                    HideGameUI = true;
                }
                if (GUILayout.Button(PCLocale.T(cfg, "fc_btn_reset"), PCMenuTheme.StyleButton, GUILayout.Height(26f)))
                {
                    ResetToOrigin();
                }
                if (GUILayout.Button(PCLocale.T(cfg, "fc_btn_shot"), PCMenuTheme.StyleButton, GUILayout.Height(26f)))
                {
                    if (host != null) host.CaptureTimestampedScreenshot("toast_shot");
                }
                GUILayout.EndHorizontal();
                GUILayout.EndArea();

                string help = PCLocale.T(cfg, "fc_help");
                GUIContent hc = new GUIContent(help);
                float hw = Mathf.Min(Screen.width - 16f, 680f);
                float hh = PCMenuTheme.StyleHintBar.CalcHeight(hc, hw) + 6f;
                m_bottomBarRect = new Rect((Screen.width - hw) * 0.5f, Screen.height - hh - 8f, hw, hh);
                GUI.Label(m_bottomBarRect, hc, PCMenuTheme.StyleHintBar);
            }
            finally
            {
                GUI.skin = prev;
            }
        }

        private static Camera GetMainCamera()
        {
            if (GameController.SharedInstance != null && GameController.SharedInstance.MainCamera != null)
            {
                return GameController.SharedInstance.MainCamera.camera;
            }
            return Camera.main;
        }

        private static Camera GetGuiCamera()
        {
            UICamera uc = UnityEngine.Object.FindObjectOfType(typeof(UICamera)) as UICamera;
            if (uc != null) return uc.camera;
            GameObject go = GameObject.Find("GUI Camera");
            return (go != null) ? go.camera : null;
        }

        private static float NormalizeAngle(float deg)
        {
            while (deg > 180f) deg -= 360f;
            while (deg < -180f) deg += 360f;
            return deg;
        }
    }
}
