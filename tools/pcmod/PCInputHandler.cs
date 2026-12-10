using System;
using System.Reflection;
using UnityEngine;

namespace TempleRunPCMod
{
    public static class PCInputHandler
    {
        private static float s_lastSpaceTime = -10f;
        private static FieldInfo s_tiltField = null;
        private static bool s_tiltFieldChecked = false;

        // Mouse swipe state
        private static bool s_swipeActive = false;
        private static Vector2 s_swipeStartPos = Vector2.zero;
        private static bool s_swipeTriggered = false;
        private static float s_lastMouseLeftTime = -10f;

        // Gamepad state
        private static bool s_axisBroken = false;
        private static float s_prevPadAxisX = 0f;

        private static FieldInfo GetTiltField()
        {
            if (!s_tiltFieldChecked)
            {
                s_tiltFieldChecked = true;
                s_tiltField = typeof(PCInput).GetField("SimulatedTiltAmount",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            }
            return s_tiltField;
        }

        public static void HandlePCInput(PCInput pc, PCConfig cfg, bool inputBlocked)
        {
            if (pc == null || GameController.SharedInstance == null) return;
            GameController gc = GameController.SharedInstance;
            if (gc.IsIntroScene || pc.BypassInput) return;
            if (inputBlocked || gc.IsPaused || gc.IsGameOver)
            {
                s_swipeActive = false;
                return;
            }

            float dt = Time.smoothDeltaTime;

            // Keep base Turn/Jump/Slide timers expiring identically to GameInput.Update()
            if (pc.ShouldTurnRight || pc.ShouldTurnLeft)
            {
                pc.TimeSinceShouldTurn += dt;
                if (pc.TimeSinceShouldTurn > 1.0f)
                {
                    pc.ShouldTurnRight = false;
                    pc.ShouldTurnLeft = false;
                    pc.TimeSinceShouldTurn = 0f;
                }
            }
            if (pc.ShouldJump)
            {
                pc.TimeSinceShouldJump += dt;
                if (pc.TimeSinceShouldJump > 0.5f)
                {
                    pc.ShouldJump = false;
                    pc.TimeSinceShouldJump = 0f;
                }
            }
            if (pc.ShouldSlide)
            {
                pc.TimeSinceShouldSlide += dt;
                if (pc.TimeSinceShouldSlide > 0.5f)
                {
                    pc.ShouldSlide = false;
                    pc.TimeSinceShouldSlide = 0f;
                }
            }

            PathElement turn = null;
            if (gc.PathRoot != null && pc.GamePlayer != null)
            {
                turn = gc.PathRoot.GetPathElementIfPointOverTurn(
                    pc.GamePlayer.transform.position, 50.0f, gc.PathRootOrigin, true, 3);
            }

            // 1. Keyboard bindings
            KeyCode kJump = cfg.GetKey(ControlAction.Jump);
            KeyCode kJumpAlt = cfg.GetKey(ControlAction.JumpAlt);
            bool spaceAsJump = (kJump == KeyCode.Space || kJumpAlt == KeyCode.Space || !cfg.IsKeyBoundAnywhere(KeyCode.Space));
            bool spaceDown = Input.GetKeyDown(KeyCode.Space);
            if (KeyDown(kJump) || KeyDown(kJumpAlt) || (spaceAsJump && spaceDown))
            {
                if (spaceAsJump && spaceDown)
                {
                    if (Time.time - s_lastSpaceTime < 0.28f)
                    {
                        gc.UseAngelWings();
                        s_lastSpaceTime = -10f;
                    }
                    else
                    {
                        s_lastSpaceTime = Time.time;
                    }
                }
                pc.ShouldJump = true;
                pc.TimeSinceShouldJump = 0f;
            }

            if (KeyDown(cfg.GetKey(ControlAction.AngelWings)) || KeyDown(cfg.GetKey(ControlAction.AngelWingsAlt)))
            {
                gc.UseAngelWings();
            }

            KeyCode kSlide = cfg.GetKey(ControlAction.Slide);
            KeyCode kSlideAlt = cfg.GetKey(ControlAction.SlideAlt);
            bool lCtrlFallback = (!cfg.IsKeyBoundAnywhere(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.LeftControl));
            bool rCtrlFallback = (!cfg.IsKeyBoundAnywhere(KeyCode.RightControl) && Input.GetKeyDown(KeyCode.RightControl));
            if (KeyDown(kSlide) || KeyDown(kSlideAlt) || lCtrlFallback || rCtrlFallback)
            {
                pc.ShouldSlide = true;
                pc.TimeSinceShouldSlide = 0f;
            }

            KeyCode kLeft = cfg.GetKey(ControlAction.Left);
            KeyCode kLeftAlt = cfg.GetKey(ControlAction.LeftAlt);
            KeyCode kRight = cfg.GetKey(ControlAction.Right);
            KeyCode kRightAlt = cfg.GetKey(ControlAction.RightAlt);
            KeyCode kTiltLeft = cfg.GetKey(ControlAction.TiltLeft);
            KeyCode kTiltLeftAlt = cfg.GetKey(ControlAction.TiltLeftAlt);
            KeyCode kTiltRight = cfg.GetKey(ControlAction.TiltRight);
            KeyCode kTiltRightAlt = cfg.GetKey(ControlAction.TiltRightAlt);

            bool wantRightDown = KeyDown(kRight) || KeyDown(kRightAlt);
            bool wantLeftDown = KeyDown(kLeft) || KeyDown(kLeftAlt);

            if (wantRightDown && turn != null)
            {
                pc.ShouldTurnRight = true;
                pc.ShouldTurnLeft = false;
                pc.TimeSinceShouldTurn = 0f;
            }
            else if (wantLeftDown && turn != null)
            {
                pc.ShouldTurnLeft = true;
                pc.ShouldTurnRight = false;
                pc.TimeSinceShouldTurn = 0f;
            }

            float tiltTarget = 0f;
            float maxTilt = 0.75f * Mathf.Clamp(cfg.TiltSensitivity, 0.4f, 2.5f);
            if (KeyHeld(kTiltLeft) || KeyHeld(kTiltLeftAlt) ||
                (!cfg.SeparateTurnAndTilt && turn == null && (KeyHeld(kLeft) || KeyHeld(kLeftAlt))))
            {
                tiltTarget -= maxTilt;
            }
            if (KeyHeld(kTiltRight) || KeyHeld(kTiltRightAlt) ||
                (!cfg.SeparateTurnAndTilt && turn == null && (KeyHeld(kRight) || KeyHeld(kRightAlt))))
            {
                tiltTarget += maxTilt;
            }

            // 2. Optional Mouse Swipe Gestures
            if (cfg.EnableMouseSwipe)
            {
                if (Input.GetMouseButtonDown(0))
                {
                    bool overNGUI = (UICamera.hoveredObject != null);
                    if (!overNGUI)
                    {
                        s_swipeActive = true;
                        s_swipeTriggered = false;
                        s_swipeStartPos = Input.mousePosition;
                        if (Time.time - s_lastMouseLeftTime < 0.28f)
                        {
                            gc.UseAngelWings();
                            s_lastMouseLeftTime = -10f;
                        }
                        else
                        {
                            s_lastMouseLeftTime = Time.time;
                        }
                    }
                }
                if (Input.GetMouseButton(0) && s_swipeActive && !s_swipeTriggered)
                {
                    Vector2 cur = Input.mousePosition;
                    Vector2 delta = cur - s_swipeStartPos;
                    if (turn == null && Mathf.Abs(delta.x) > 16f && Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                    {
                        tiltTarget = Mathf.Clamp(delta.x / 85f, -1f, 1f) * maxTilt;
                    }
                    if (delta.magnitude >= 30f)
                    {
                        s_swipeTriggered = true;
                        if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                        {
                            if (delta.x < 0f)
                            {
                                if (turn != null)
                                {
                                    pc.ShouldTurnLeft = true;
                                    pc.ShouldTurnRight = false;
                                    pc.TimeSinceShouldTurn = 0f;
                                }
                                else
                                {
                                    tiltTarget = -maxTilt;
                                }
                            }
                            else
                            {
                                if (turn != null)
                                {
                                    pc.ShouldTurnRight = true;
                                    pc.ShouldTurnLeft = false;
                                    pc.TimeSinceShouldTurn = 0f;
                                }
                                else
                                {
                                    tiltTarget = maxTilt;
                                }
                            }
                        }
                        else
                        {
                            if (delta.y > 0f)
                            {
                                pc.ShouldJump = true;
                                pc.TimeSinceShouldJump = 0f;
                            }
                            else
                            {
                                pc.ShouldSlide = true;
                                pc.TimeSinceShouldSlide = 0f;
                            }
                        }
                    }
                }
                if (Input.GetMouseButtonUp(0))
                {
                    s_swipeActive = false;
                }
                if (Input.GetMouseButtonDown(1))
                {
                    gc.UseAngelWings();
                }
            }

            // 3. Optional Gamepad Support
            if (cfg.EnableGamepad)
            {
                if (Input.GetKeyDown(KeyCode.JoystickButton0))
                {
                    pc.ShouldJump = true;
                    pc.TimeSinceShouldJump = 0f;
                }
                if (Input.GetKeyDown(KeyCode.JoystickButton1))
                {
                    pc.ShouldSlide = true;
                    pc.TimeSinceShouldSlide = 0f;
                }
                if (Input.GetKeyDown(KeyCode.JoystickButton2) ||
                    Input.GetKeyDown(KeyCode.JoystickButton3) ||
                    Input.GetKeyDown(KeyCode.JoystickButton4) ||
                    Input.GetKeyDown(KeyCode.JoystickButton5))
                {
                    gc.UseAngelWings();
                }
                if (!s_axisBroken)
                {
                    try
                    {
                        float ax = Input.GetAxisRaw("Horizontal");
                        if (Mathf.Abs(ax) > 0.25f)
                        {
                            if (turn != null)
                            {
                                if (ax < -0.65f && s_prevPadAxisX >= -0.65f)
                                {
                                    pc.ShouldTurnLeft = true;
                                    pc.ShouldTurnRight = false;
                                    pc.TimeSinceShouldTurn = 0f;
                                }
                                else if (ax > 0.65f && s_prevPadAxisX <= 0.65f)
                                {
                                    pc.ShouldTurnRight = true;
                                    pc.ShouldTurnLeft = false;
                                    pc.TimeSinceShouldTurn = 0f;
                                }
                            }
                            else
                            {
                                tiltTarget = ax * maxTilt;
                            }
                        }
                        s_prevPadAxisX = ax;
                    }
                    catch
                    {
                        s_axisBroken = true;
                    }
                }
            }

            tiltTarget = Mathf.Clamp(tiltTarget, -1.25f, 1.25f);
            pc.joystickPosition = (tiltTarget < -0.1f) ? -1 : ((tiltTarget > 0.1f) ? 1 : 0);

            try
            {
                FieldInfo fld = GetTiltField();
                if (fld != null)
                {
                    float cur = (float)fld.GetValue(pc);
                    float spd = 5.0f * Mathf.Clamp(cfg.TiltSensitivity, 0.5f, 2.0f);
                    float next = Mathf.MoveTowards(cur, tiltTarget, dt * spd);
                    fld.SetValue(pc, next);
                }
            }
            catch {}
        }

        private static bool KeyDown(KeyCode k)
        {
            return k != KeyCode.None && Input.GetKeyDown(k);
        }

        private static bool KeyHeld(KeyCode k)
        {
            return k != KeyCode.None && Input.GetKey(k);
        }
    }
}
