using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace TempleRunPCMod
{
    public sealed class MilestoneEntry
    {
        public string LabelZh;
        public string LabelEn;
        public float Distance;
    }

    public static class V194Features
    {
        // Save Me! State (ported from v1.9.4 SaveMeGUI / SaveMeManager)
        public static bool IsSaveMeShowing = false;
        private static float s_saveMeTimer = 0f;
        private const float kSaveMeMaxSeconds = 4.8f;
        private static int s_saveMeCountThisRun = 0;
        private static bool s_bypassNextEndGame = false;
        private static bool s_wasGameStarted = false;

        // Scarlett Portrait & Progress Bar Texture
        private static Texture2D s_scarlettTex = null;
        private static bool s_scarlettLoaded = false;
        private static Texture2D s_barTex = null;

        // Milestone / Friend Distance Markers (ported from v1.9.4 FriendMarker)
        private static readonly List<MilestoneEntry> s_milestones = new List<MilestoneEntry>();
        private static int s_nextMilestoneIdx = 0;
        private static string s_milestoneBanner = null;
        private static float s_milestoneBannerExpire = 0f;

        // EndGame x2 Coin Doubler (offline adaptation of RAD_EndGameDoubleWatch)
        private static bool s_doubledThisRun = false;

        public static void OnRunStarted(GameController gc)
        {
            s_saveMeCountThisRun = 0;
            s_bypassNextEndGame = false;
            IsSaveMeShowing = false;
            s_doubledThisRun = false;
            BuildMilestones();
        }

        public static void ApplyPowerupToggles(PCConfig cfg)
        {
            if (cfg == null) return;
            if (!cfg.EnableSpawnMegaCoin) PathElement.sProbabilityCoinBonus = 0f;
            if (!cfg.EnableSpawnMagnet) PathElement.sProbabilityVacuum = 0f;
            if (!cfg.EnableSpawnInvisibility) PathElement.sProbabilityInvincibility = 0f;
            if (!cfg.EnableSpawnBoost) PathElement.sProbabilityBoost = 0f;
        }

        public static void Tick(float realDt, GameController gc, PCConfig cfg, PCMenuUI menuUi)
        {
            if (gc == null || cfg == null) return;

            if (gc.IsGameStarted && !s_wasGameStarted)
            {
                s_wasGameStarted = true;
                OnRunStarted(gc);
                ApplyPowerupToggles(cfg);
            }
            else if (!gc.IsGameStarted)
            {
                s_wasGameStarted = false;
            }

            if (gc.IsGameStarted && !gc.IsGameOver && !gc.IsPaused)
            {
                ApplyPowerupToggles(cfg);
                if (cfg.EnableMilestones && !gc.IsIntroScene)
                {
                    TickMilestones(gc, cfg);
                }
            }

            if (IsSaveMeShowing)
            {
                Time.timeScale = 0f;
                AudioListener.pause = true;
                s_saveMeTimer -= realDt;

                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    TriggerSaveMeRevive(gc, cfg, menuUi);
                    return;
                }
                if (Input.GetKeyDown(KeyCode.Escape) || s_saveMeTimer <= 0f)
                {
                    DismissSaveMe(gc);
                }
            }
        }

        public static bool OnBeforeEndGame(GameController gc, PCConfig cfg)
        {
            if (gc == null || cfg == null) return false;
            if (IsSaveMeShowing) return true;
            if (!cfg.EnableSaveMe || s_bypassNextEndGame || gc.IsTutorialMode || gc.IsIntroScene)
            {
                return false;
            }
            if (s_saveMeCountThisRun >= 3) return false;

            if (!CanAffordSaveMe(gc, cfg)) return false;

            IsSaveMeShowing = true;
            s_saveMeTimer = kSaveMeMaxSeconds;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (UICamera.selectedObject != null) UICamera.selectedObject = null;
            return true;
        }

        private static bool CanAffordSaveMe(GameController gc, PCConfig cfg)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (cfg.LastFreeSaveDate != today && s_saveMeCountThisRun == 0) return true;
            if (gc.GamePlayer != null && gc.GamePlayer.AngelWingsCount > 0) return true;

            int cost = GetSaveMeCoinCost();
            if (RecordManager.Instance != null && PlayerManager.Instance != null)
            {
                int coins = RecordManager.Instance.GetCoinCount(PlayerManager.Instance.GetActivePlayer());
                if (coins >= cost) return true;
            }
            return false;
        }

        private static int GetSaveMeCoinCost()
        {
            if (s_saveMeCountThisRun == 0) return 500;
            if (s_saveMeCountThisRun == 1) return 1000;
            return 2000;
        }

        public static void TriggerSaveMeRevive(GameController gc, PCConfig cfg, PCMenuUI menuUi)
        {
            if (!IsSaveMeShowing || gc == null) return;

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (cfg.LastFreeSaveDate != today && s_saveMeCountThisRun == 0)
            {
                cfg.LastFreeSaveDate = today;
                cfg.Save();
            }
            else if (gc.GamePlayer != null && gc.GamePlayer.AngelWingsCount > 0)
            {
                gc.GamePlayer.AngelWingsCount--;
                if (RecordManager.Instance != null && PlayerManager.Instance != null)
                {
                    RecordManager.Instance.SetPlayerLevelForUpgradeType(
                        PlayerManager.Instance.GetActivePlayer(),
                        RecordManager.StoreItemType.kStoreItemAngelWings,
                        gc.GamePlayer.AngelWingsCount);
                    RecordManager.Instance.SaveRecords();
                }
            }
            else if (RecordManager.Instance != null && PlayerManager.Instance != null)
            {
                int pid = PlayerManager.Instance.GetActivePlayer();
                int cur = RecordManager.Instance.GetCoinCount(pid);
                int cost = GetSaveMeCoinCost();
                RecordManager.Instance.SetCoinCount(pid, Math.Max(0, cur - cost));
                RecordManager.Instance.SaveRecords();
            }

            s_saveMeCountThisRun++;
            IsSaveMeShowing = false;
            Time.timeScale = ModManager.TimeScale;
            AudioListener.pause = false;

            try
            {
                MethodInfo resM = typeof(GameController).GetMethod("ResurrectPlayer",
                    BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                bool ok = false;
                if (resM != null)
                {
                    object ret = resM.Invoke(gc, null);
                    ok = (ret is bool) ? (bool)ret : true;
                }
                if (ok && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayFX(AudioManager.Effects.angelWings, 0.8f);
                    AudioManager.Instance.PlayFX(AudioManager.Effects.bonusPickup, 0.7f);
                }
                if (!ok)
                {
                    DismissSaveMe(gc);
                }
                else if (menuUi != null)
                {
                    menuUi.ShowToast(PCLocale.T(cfg, "toast_saveme_revive"));
                }
            }
            catch
            {
                DismissSaveMe(gc);
            }
        }

        public static void DismissSaveMe(GameController gc)
        {
            IsSaveMeShowing = false;
            s_bypassNextEndGame = true;
            Time.timeScale = ModManager.TimeScale;
            AudioListener.pause = false;
            if (gc != null)
            {
                try
                {
                    MethodInfo endM = typeof(GameController).GetMethod("EndGame",
                        BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                    if (endM != null)
                    {
                        endM.Invoke(gc, new object[] { 0.2f, false });
                    }
                }
                catch {}
            }
        }

        public static void DrawOverlays(PCConfig cfg, PCMenuUI menuUi, GameController gc)
        {
            if (cfg == null) return;

            if (IsSaveMeShowing)
            {
                DrawSaveMeModal(cfg, menuUi, gc);
                return;
            }

            if (cfg.EnableMilestones && gc != null && gc.IsGameStarted && !gc.IsGameOver && !gc.IsPaused && !gc.IsIntroScene)
            {
                DrawMilestoneHud(cfg, gc);
            }

            if (EndGameUI.Instance != null && EndGameUI.Instance.gameObject.activeInHierarchy)
            {
                DrawEndGameDoubleCoinsButton(cfg, menuUi, gc);
            }
        }

        private static void DrawSaveMeModal(PCConfig cfg, PCMenuUI menuUi, GameController gc)
        {
            GUISkin prev = PCMenuTheme.BeginSkin();
            try
            {
                PCMenuTheme.DrawBackdrop(new Rect(0f, 0f, Screen.width, Screen.height));
                float w = Mathf.Clamp(Screen.width * 0.84f, 340f, 460f);
                float h = 325f;
                Rect r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

                GUILayout.BeginArea(r, PCMenuTheme.StyleWindow);
                GUILayout.Label(PCLocale.T(cfg, "saveme_title"), PCMenuTheme.StyleTitle);
                GUILayout.Space(4f);

                GUILayout.BeginHorizontal();
                Texture2D scarlett = GetScarlettPortrait();
                if (scarlett != null)
                {
                    GUILayout.Label(scarlett, GUILayout.Width(136f), GUILayout.Height(112f));
                }
                GUILayout.BeginVertical();
                GUILayout.Space(12f);
                GUILayout.Label(PCLocale.T(cfg, "saveme_desc", s_saveMeTimer.ToString("0.0")), PCMenuTheme.StyleLabel);
                GUILayout.Space(6f);

                string costDesc = GetSaveMeCostLabel(gc, cfg);
                GUILayout.Label(costDesc, PCMenuTheme.StyleSectionHeader);
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();

                GUILayout.Space(8f);

                // Countdown progress bar
                float frac = Mathf.Clamp01(s_saveMeTimer / kSaveMeMaxSeconds);
                Rect barBg = GUILayoutUtility.GetRect(w - 36f, 16f);
                GUI.Box(barBg, "", PCMenuTheme.StyleCard);
                Rect barFill = new Rect(barBg.x + 2f, barBg.y + 2f, Mathf.Max(4f, (barBg.width - 4f) * frac), barBg.height - 4f);
                Color oldCol = GUI.color;
                GUI.color = new Color(0.95f, 0.72f, 0.18f, 1f);
                GUI.DrawTexture(barFill, GetWhiteTex());
                GUI.color = oldCol;

                GUILayout.FlexibleSpace();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(PCLocale.T(cfg, "saveme_btn_skip"), PCMenuTheme.StyleButton, GUILayout.Height(38f)))
                {
                    DismissSaveMe(gc);
                }
                GUILayout.Space(10f);
                if (GUILayout.Button(PCLocale.T(cfg, "saveme_btn_revive"), PCMenuTheme.StyleButtonAccent, GUILayout.Height(38f)))
                {
                    TriggerSaveMeRevive(gc, cfg, menuUi);
                }
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }
            finally
            {
                GUI.skin = prev;
            }
        }

        private static string GetSaveMeCostLabel(GameController gc, PCConfig cfg)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (cfg.LastFreeSaveDate != today && s_saveMeCountThisRun == 0)
            {
                return PCLocale.T(cfg, "saveme_cost_free");
            }
            if (gc != null && gc.GamePlayer != null && gc.GamePlayer.AngelWingsCount > 0)
            {
                return PCLocale.T(cfg, "saveme_cost_wing", gc.GamePlayer.AngelWingsCount);
            }
            return PCLocale.T(cfg, "saveme_cost_coins", GetSaveMeCoinCost());
        }

        private static void BuildMilestones()
        {
            s_milestones.Clear();
            s_nextMilestoneIdx = 0;
            s_milestoneBanner = null;

            int bestDist = 0;
            try
            {
                if (RecordManager.Instance != null && PlayerManager.Instance != null)
                {
                    bestDist = RecordManager.Instance.GetBestDistanceScore(PlayerManager.Instance.GetActivePlayer());
                }
            }
            catch {}

            AddMilestone("盖伊·丹杰勒斯", "Guy Dangerous", 500f);
            AddMilestone("斯嘉丽·福克斯", "Scarlett Fox", 1000f);
            AddMilestone("巴里·伯恩斯", "Barry Bones", 2000f);
            AddMilestone("卡玛·李", "Karma Lee", 3500f);
            AddMilestone("蒙大拿·史密斯", "Montana Smith", 5000f);
            AddMilestone("弗朗西斯科", "Francisco", 7500f);
            AddMilestone("扎克·旺德", "Zack Wonder", 10000f);

            if (bestDist >= 250)
            {
                AddMilestone("个人最佳纪录", "Personal Best", (float)bestDist);
            }

            s_milestones.Sort(delegate(MilestoneEntry a, MilestoneEntry b)
            {
                return a.Distance.CompareTo(b.Distance);
            });
        }

        private static void AddMilestone(string zh, string en, float dist)
        {
            MilestoneEntry m = new MilestoneEntry();
            m.LabelZh = zh;
            m.LabelEn = en;
            m.Distance = dist;
            s_milestones.Add(m);
        }

        private static void TickMilestones(GameController gc, PCConfig cfg)
        {
            while (s_nextMilestoneIdx < s_milestones.Count &&
                   gc.DistanceTraveled >= s_milestones[s_nextMilestoneIdx].Distance)
            {
                MilestoneEntry passed = s_milestones[s_nextMilestoneIdx];
                s_nextMilestoneIdx++;
                string name = (cfg.Language == "zh") ? passed.LabelZh : passed.LabelEn;
                s_milestoneBanner = PCLocale.T(cfg, "milestone_passed", name, Mathf.RoundToInt(passed.Distance));
                s_milestoneBannerExpire = Time.realtimeSinceStartup + 2.6f;
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayFX(AudioManager.Effects.bonusPickup, 0.7f);
                }
            }
        }

        private static void DrawMilestoneHud(PCConfig cfg, GameController gc)
        {
            GUISkin prev = PCMenuTheme.BeginSkin();
            try
            {
                if (!string.IsNullOrEmpty(s_milestoneBanner) && Time.realtimeSinceStartup <= s_milestoneBannerExpire)
                {
                    GUIContent bc = new GUIContent(s_milestoneBanner);
                    Vector2 bsz = PCMenuTheme.StyleToast.CalcSize(bc);
                    float bw = Mathf.Min(Screen.width - 24f, bsz.x + 14f);
                    Rect br = new Rect((Screen.width - bw) * 0.5f, 44f, bw, bsz.y + 4f);
                    GUI.Label(br, bc, PCMenuTheme.StyleToast);
                }
                else if (s_nextMilestoneIdx < s_milestones.Count)
                {
                    MilestoneEntry next = s_milestones[s_nextMilestoneIdx];
                    float remain = next.Distance - gc.DistanceTraveled;
                    if (remain > 0f && remain <= 350f)
                    {
                        string name = (cfg.Language == "zh") ? next.LabelZh : next.LabelEn;
                        string txt = PCLocale.T(cfg, "milestone_ahead", name, Mathf.RoundToInt(remain));
                        GUIContent nc = new GUIContent(txt);
                        Vector2 nsz = PCMenuTheme.StyleHud.CalcSize(nc);
                        float nw = Mathf.Min(Screen.width - 40f, nsz.x + 10f);
                        Rect nr = new Rect((Screen.width - nw) * 0.5f, 12f, nw, nsz.y + 4f);
                        GUI.Label(nr, nc, PCMenuTheme.StyleHud);
                    }
                }
            }
            finally
            {
                GUI.skin = prev;
            }
        }

        private static void DrawEndGameDoubleCoinsButton(PCConfig cfg, PCMenuUI menuUi, GameController gc)
        {
            if (s_doubledThisRun || gc == null || gc.GamePlayer == null) return;
            int runCoins = gc.GamePlayer.CoinCountTotal;
            if (runCoins <= 0) return;

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (cfg.LastDoubleCoinDate != today)
            {
                cfg.LastDoubleCoinDate = today;
                cfg.DoubleCoinsUsedToday = 0;
            }
            int left = 3 - cfg.DoubleCoinsUsedToday;
            if (left <= 0) return;

            GUISkin prev = PCMenuTheme.BeginSkin();
            try
            {
                float w = Mathf.Min(Screen.width - 24f, 235f);
                Rect r = new Rect(Screen.width - w - 10f, 46f, w, 30f);
                if (menuUi != null) menuUi.RegisterExternalOverlayRect(r);
                if (GUI.Button(r, PCLocale.T(cfg, "btn_double_coins", runCoins, left), PCMenuTheme.StyleButtonAccent))
                {
                    s_doubledThisRun = true;
                    cfg.DoubleCoinsUsedToday++;
                    cfg.Save();

                    if (RecordManager.Instance != null && PlayerManager.Instance != null)
                    {
                        int pid = PlayerManager.Instance.GetActivePlayer();
                        int cur = RecordManager.Instance.GetCoinCount(pid);
                        RecordManager.Instance.SetCoinCount(pid, cur + runCoins);
                        RecordManager.Instance.SaveRecords();
                    }
                    gc.GamePlayer.CoinCountTotal += runCoins;
                    if (EndGameUI.Instance != null && EndGameUI.Instance.CoinsLabel != null)
                    {
                        EndGameUI.Instance.CoinsLabel.text = gc.GamePlayer.CoinCountTotal.ToString("##,0");
                    }
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlayFX(AudioManager.Effects.cashRegister, 0.85f);
                    }
                    if (menuUi != null) menuUi.ShowToast(PCLocale.T(cfg, "toast_doubled_coins", runCoins));
                }
            }
            finally
            {
                GUI.skin = prev;
            }
        }

        public static bool CanClaimDailySupply(PCConfig cfg)
        {
            if (cfg == null) return false;
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            return cfg.LastDailyRewardDate != today;
        }

        public static bool ClaimDailySupply(PCConfig cfg)
        {
            if (!CanClaimDailySupply(cfg)) return false;
            cfg.LastDailyRewardDate = DateTime.Now.ToString("yyyy-MM-dd");
            cfg.Save();

            if (RecordManager.Instance != null && PlayerManager.Instance != null)
            {
                int pid = PlayerManager.Instance.GetActivePlayer();
                int curCoins = RecordManager.Instance.GetCoinCount(pid);
                RecordManager.Instance.FindOrCreatePlayerRecord(pid);
                RecordManager.Instance.SetCoinCount(pid, curCoins + 500);
                int curWings = RecordManager.Instance.GetPlayerLevelForUpgradeType(pid, RecordManager.StoreItemType.kStoreItemAngelWings);
                RecordManager.Instance.SetPlayerLevelForUpgradeType(pid, RecordManager.StoreItemType.kStoreItemAngelWings, curWings + 1);
                RecordManager.Instance.SaveRecords();
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayFX(AudioManager.Effects.cashRegister, 0.8f);
            }
            return true;
        }

        private static Texture2D GetWhiteTex()
        {
            if (s_barTex == null)
            {
                s_barTex = new Texture2D(1, 1, TextureFormat.ARGB32, false);
                s_barTex.hideFlags = HideFlags.HideAndDontSave;
                s_barTex.SetPixel(0, 0, Color.white);
                s_barTex.Apply();
            }
            return s_barTex;
        }

        public static Texture2D GetScarlettPortrait()
        {
            if (s_scarlettLoaded) return s_scarlettTex;
            s_scarlettLoaded = true;
            try
            {
                string p = Path.Combine(Path.Combine(Application.dataPath, "Localization"), "scarlett_idol.png");
                if (File.Exists(p))
                {
                    byte[] b = File.ReadAllBytes(p);
                    s_scarlettTex = new Texture2D(4, 4, TextureFormat.ARGB32, false);
                    s_scarlettTex.hideFlags = HideFlags.HideAndDontSave;
                    if (!s_scarlettTex.LoadImage(b)) s_scarlettTex = null;
                }
            }
            catch { s_scarlettTex = null; }
            return s_scarlettTex;
        }
    }
}
