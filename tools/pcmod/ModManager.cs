using System;
using UnityEngine;

namespace TempleRunPCMod
{
    public static class ModManager
    {
        // All gameplay cheats/mods default to OFF
        public static bool GodMode = false;
        public static bool InfiniteWings = false;
        public static bool NoStumble = false;
        public static bool AutoTurn = false;
        public static bool PermanentMagnet = false;
        public static bool SuperJump = false;
        public static bool HyperCoins = false;
        public static float TimeScale = 1.0f;
        public static float SpeedMultiplier = 1.0f;

        public static bool IsPausedByExternalMenu = false;

        private static bool s_bypassKillHook = false;
        private static int s_lastCoinCount = 0;

        public static void ResetAll()
        {
            GodMode = false;
            InfiniteWings = false;
            NoStumble = false;
            AutoTurn = false;
            PermanentMagnet = false;
            SuperJump = false;
            HyperCoins = false;
            TimeScale = 1.0f;
            SpeedMultiplier = 1.0f;
            ApplyPhysicsModifiers(GameController.SharedInstance, false);
        }

        public static void Tick(GameController gc, bool externalFrozen)
        {
            if (gc == null) return;
            IsPausedByExternalMenu = externalFrozen;

            if (!externalFrozen && !gc.IsPaused)
            {
                if (Mathf.Abs(Time.timeScale - TimeScale) > 0.01f)
                {
                    Time.timeScale = TimeScale;
                }
            }

            CharacterPlayer player = gc.GamePlayer;
            if (player == null) return;

            ApplyPhysicsModifiers(gc, player);

            if (!gc.IsGameStarted || gc.IsGameOver || gc.IsPaused || gc.IsIntroScene || externalFrozen)
            {
                s_lastCoinCount = player.CoinCountTotal;
                return;
            }

            if (InfiniteWings)
            {
                if (player.AngelWingsCount < 99) player.AngelWingsCount = 99;
                player.AngelWingsRechargeTimeLeft = 0f;
            }

            if (PermanentMagnet)
            {
                if (!player.HasVacuum)
                {
                    player.StartVacuum(15f);
                }
                else if (player.VacuumTimeLeft < 5f)
                {
                    player.VacuumTimeLeft = 15f;
                }
            }

            if (SuperJump && player.IsJumping && !player.IsDead)
            {
                // Mid-air double jump when pressing jump again
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                {
                    if (player.Velocity.y < 30f)
                    {
                        Vector3 v = player.Velocity;
                        v.y = 68f;
                        player.Velocity = v;
                        player.PlayAnimation("Jump", false);
                    }
                }
            }

            if (HyperCoins)
            {
                int delta = player.CoinCountTotal - s_lastCoinCount;
                if (delta > 0 && delta < 50)
                {
                    player.AddCoins(delta * 9); // Total 10x coins per pickup + triggers totem bonus!
                }
            }
            s_lastCoinCount = player.CoinCountTotal;

            if (AutoTurn && gc.PathRoot != null && gc.GameInput != null)
            {
                PathElement turn = gc.PathRoot.GetPathElementIfPointOverTurn(
                    player.transform.position, 22.0f, gc.PathRootOrigin, true, 3);
                if (turn != null && turn != gc.LastTurnPathPiece)
                {
                    bool canL = turn.CanTurnLeft(gc.PathRootOrigin);
                    bool canR = turn.CanTurnRight(gc.PathRootOrigin);
                    if (canL && canR)
                    {
                        if (!gc.GameInput.ShouldTurnLeft && !gc.GameInput.ShouldTurnRight)
                        {
                            if (UnityEngine.Random.Range(0, 2) == 0) gc.GameInput.ShouldTurnLeft = true;
                            else gc.GameInput.ShouldTurnRight = true;
                        }
                    }
                    else if (canL)
                    {
                        gc.GameInput.ShouldTurnLeft = true;
                        gc.GameInput.ShouldTurnRight = false;
                    }
                    else if (canR)
                    {
                        gc.GameInput.ShouldTurnRight = true;
                        gc.GameInput.ShouldTurnLeft = false;
                    }
                }
            }
        }

        private static void ApplyPhysicsModifiers(GameController gc, CharacterPlayer player)
        {
            if (player == null) return;
            float desiredStart = 100f * SpeedMultiplier;
            float desiredMax = 210f * SpeedMultiplier;
            if (Mathf.Abs(player.StartRunVelocity - desiredStart) > 0.1f)
            {
                player.StartRunVelocity = desiredStart;
            }
            if (Mathf.Abs(player.MaxRunVelocity - desiredMax) > 0.1f)
            {
                player.MaxRunVelocity = desiredMax;
            }
            if (gc != null)
            {
                gc.DebugHyperCoins = HyperCoins;
            }
        }

        private static void ApplyPhysicsModifiers(GameController gc, bool resetOnly)
        {
            if (gc != null && gc.GamePlayer != null)
            {
                ApplyPhysicsModifiers(gc, gc.GamePlayer);
            }
        }

        public static bool OnBeforePlayerKill(CharacterPlayer player, CharacterPlayer.DeathTypes deathType)
        {
            if (s_bypassKillHook || !GodMode) return true;
            if (player == null) return true;

            if (deathType == CharacterPlayer.DeathTypes.kDeathTypeFall)
            {
                // Auto-rescue with Angel Wings so falling off cliffs snaps back onto safe track!
                player.HasAngelWings = true;
                return true;
            }

            // Block obstacle / fire / demon monkey kills completely in God Mode
            player.StumbleKillTimer = 10f;
            player.IsStumbling = false;
            return false;
        }

        public static bool OnBeforePlayerStumble(CharacterPlayer player)
        {
            if (NoStumble || GodMode) return false;
            return true;
        }

        public static void TriggerBoost(bool mega)
        {
            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.GamePlayer != null)
            {
                gc.GamePlayer.StartBoost(mega ? 1000f : 250f, mega);
            }
        }

        public static void TriggerMagnet()
        {
            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.GamePlayer != null)
            {
                gc.GamePlayer.StartVacuum(25f);
            }
        }

        public static void TriggerInvincibility()
        {
            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.GamePlayer != null)
            {
                gc.GamePlayer.StartInvcibility(20f);
            }
        }

        public static void TriggerAngelWings()
        {
            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.GamePlayer != null)
            {
                gc.GamePlayer.StartAngelWings(30f, false);
            }
        }

        public static void AddCoinsToRecord(int amount)
        {
            if (RecordManager.Instance == null || PlayerManager.Instance == null) return;
            int pid = PlayerManager.Instance.GetActivePlayer();
            int cur = RecordManager.Instance.GetCoinCount(pid);
            RecordManager.Instance.FindOrCreatePlayerRecord(pid);
            RecordManager.Instance.SetCoinCount(pid, cur + amount);
            RecordManager.Instance.SaveRecords();
        }

        public static void UnlockAllAndMaxUpgrades()
        {
            RecordManager rm = RecordManager.Instance;
            if (rm == null || PlayerManager.Instance == null) return;
            int pid = PlayerManager.Instance.GetActivePlayer();
            RecordManager.cPlayerRecord rec = rm.FindOrCreatePlayerRecord(pid);
            if (rec == null) return;

            Array items = Enum.GetValues(typeof(RecordManager.StoreItemType));
            for (int i = 0; i < items.Length; i++)
            {
                RecordManager.StoreItemType t = (RecordManager.StoreItemType)items.GetValue(i);
                if (t == RecordManager.StoreItemType.kStoreItemCount) continue;
                int full = rm.GetFullLevel(t);
                int idx = (int)t;
                if (idx >= 0 && idx < rec.storeItemLevel.Length)
                {
                    if (full == int.MaxValue)
                    {
                        if (rec.storeItemLevel[idx] < 10) rec.storeItemLevel[idx] = 10;
                    }
                    else
                    {
                        rec.storeItemLevel[idx] = full;
                    }
                }
            }
            rm.SaveRecords();
        }

        public static void SwitchCharacter(int charId)
        {
            if (RecordManager.Instance != null && PlayerManager.Instance != null)
            {
                int pid = PlayerManager.Instance.GetActivePlayer();
                RecordManager.Instance.SetActiveCharacter(pid, charId);
                RecordManager.Instance.SaveRecords();
            }
            GameController gc = GameController.SharedInstance;
            if (gc != null && gc.GamePlayer != null)
            {
                gc.GamePlayer.SetupCharacter();
                gc.GamePlayer.ApplyPlayerTexture();
            }
        }

        public static void TriggerDeathPreview(CharacterPlayer.DeathTypes dt)
        {
            GameController gc = GameController.SharedInstance;
            if (gc == null || gc.GamePlayer == null) return;
            s_bypassKillHook = true;
            try
            {
                gc.GamePlayer.Kill(dt);
            }
            finally
            {
                s_bypassKillHook = false;
            }
        }
    }
}
