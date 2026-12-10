using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace TempleRunPCMod
{
    public static class GameLocalization
    {
        private static bool s_loaded = false;
        private static bool s_assetsReady = false;
        private static string s_currentLang = "";

        private static UIFont s_zhFont = null;
        private static Texture2D s_zhFontTex = null;
        private static readonly Dictionary<string, Texture2D> s_zhAtlases = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Texture> s_enAtlasTexByKey = new Dictionary<string, Texture>();
        private static readonly Dictionary<Material, string> s_matAtlasKey = new Dictionary<Material, string>();
        private static readonly List<UIAtlas> s_matchedAtlases = new List<UIAtlas>();

        private static readonly List<UIFont> s_textFonts = new List<UIFont>();
        private static readonly Dictionary<string, string> s_zhStrings = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> s_zhStaticUi = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> s_enStringsBackup = new Dictionary<string, string>();
        private static readonly Dictionary<string, string[]> s_enAchievementsBackup = new Dictionary<string, string[]>();
        private static readonly Dictionary<int, string> s_enLabelBackup = new Dictionary<int, string>();

        private static float s_nextPeriodicSync = 0f;

        public static string CurrentLanguage
        {
            get { return s_currentLang; }
        }

        public static void EnsureInitialized(string targetLang)
        {
            if (Strings.sharedInstance == null || Strings.sharedInstance.Store == null) return;
            if (RecordManager.Instance == null || RecordManager.Instance.TRAchievements == null) return;

            if (!s_loaded)
            {
                s_loaded = true;
                LoadAssetsFromDisk();
                BackupOriginalEnglish();
            }

            if (s_currentLang != targetLang)
            {
                ApplyLanguage(targetLang);
            }
        }

        public static void PeriodicSync(string targetLang)
        {
            if (!s_loaded)
            {
                EnsureInitialized(targetLang);
                return;
            }
            if (Time.realtimeSinceStartup < s_nextPeriodicSync) return;
            s_nextPeriodicSync = Time.realtimeSinceStartup + 0.35f;

            // Catch dynamically spawned StoreItem/ObjectiveItem labels and lazy Material instances
            if (s_assetsReady)
            {
                SyncMaterials(targetLang);
                if (targetLang == "zh")
                {
                    TranslateAllSceneLabels("zh");
                }
            }
        }

        public static void ApplyLanguage(string lang)
        {
            if (lang != "zh" && lang != "en") lang = "zh";
            s_currentLang = lang;
            if (!s_loaded)
            {
                EnsureInitialized(lang);
                return;
            }

            // 1. Update Strings.sharedInstance.Store
            if (Strings.sharedInstance != null && Strings.sharedInstance.Store != null)
            {
                Dictionary<string, string> store = Strings.sharedInstance.Store;
                foreach (KeyValuePair<string, string> kv in s_enStringsBackup)
                {
                    if (lang == "zh")
                    {
                        string zhVal;
                        if (s_zhStrings.TryGetValue(kv.Key, out zhVal))
                        {
                            store[kv.Key] = zhVal;
                        }
                    }
                    else
                    {
                        store[kv.Key] = kv.Value;
                    }
                }
            }

            // 2. Update RecordManager.TRAchievements
            if (RecordManager.Instance != null && RecordManager.Instance.TRAchievements != null)
            {
                List<RecordManager.cAchievement> list = RecordManager.Instance.TRAchievements;
                for (int i = 0; i < list.Count; i++)
                {
                    RecordManager.cAchievement ach = list[i];
                    if (ach == null || string.IsNullOrEmpty(ach.achievementId)) continue;
                    if (lang == "zh")
                    {
                        string v;
                        if (s_zhStrings.TryGetValue("ach_" + ach.achievementId + "_name", out v)) ach.name = v;
                        if (s_zhStrings.TryGetValue("ach_" + ach.achievementId + "_pre", out v)) ach.preDescription = v;
                        if (s_zhStrings.TryGetValue("ach_" + ach.achievementId + "_post", out v)) ach.postDescription = v;
                    }
                    else
                    {
                        string[] orig;
                        if (s_enAchievementsBackup.TryGetValue(ach.achievementId, out orig))
                        {
                            ach.name = orig[0];
                            ach.preDescription = orig[1];
                            ach.postDescription = orig[2];
                        }
                    }
                }
            }

            // 3. Swap UIFont replacement & UIAtlas textures
            if (s_assetsReady)
            {
                for (int i = 0; i < s_textFonts.Count; i++)
                {
                    UIFont uf = s_textFonts[i];
                    if (uf != null)
                    {
                        uf.replacement = (lang == "zh") ? s_zhFont : null;
                        uf.MarkAsDirty();
                    }
                }

                SyncMaterials(lang);

                // 4. Refresh UILabels & update material cleanly
                TranslateAllSceneLabels(lang);

                // Refresh Store / Objectives / Stats / EndGame if active
                if (StoreGUI.Instance != null && StoreGUI.Instance.gameObject.activeInHierarchy && StoreGUI.Instance.Scroller != null)
                {
                    StoreGUI.Instance.Scroller.BroadcastMessage("Reconfigure", SendMessageOptions.DontRequireReceiver);
                }
            }
        }

        private static void TranslateAllSceneLabels(string lang)
        {
            UnityEngine.Object[] labels = Resources.FindObjectsOfTypeAll(typeof(UILabel));
            if (labels == null) return;

            for (int i = 0; i < labels.Length; i++)
            {
                UILabel lbl = labels[i] as UILabel;
                if (lbl == null) continue;

                // Ensure label material matches its (possibly replaced) font material!
                if (lbl.font != null && s_textFonts.Contains(lbl.font))
                {
                    Material expectedMat = lbl.font.material;
                    if (expectedMat != null && lbl.material != expectedMat)
                    {
                        lbl.material = expectedMat;
                    }
                }

                int id = lbl.GetInstanceID();
                string cur = lbl.text;
                if (!s_enLabelBackup.ContainsKey(id))
                {
                    // Remember original English text if not already translated
                    if (!string.IsNullOrEmpty(cur) && s_zhStaticUi.ContainsKey(cur.Trim()))
                    {
                        s_enLabelBackup[id] = cur;
                    }
                }

                string origEn;
                if (s_enLabelBackup.TryGetValue(id, out origEn))
                {
                    if (lang == "zh")
                    {
                        string zhTxt;
                        if (s_zhStaticUi.TryGetValue(origEn.Trim(), out zhTxt) && cur != zhTxt)
                        {
                            lbl.text = zhTxt;
                        }
                    }
                    else if (cur != origEn)
                    {
                        lbl.text = origEn;
                    }
                }
                else if (lang == "zh" && !string.IsNullOrEmpty(cur))
                {
                    string zhTxt;
                    if (s_zhStaticUi.TryGetValue(cur.Trim(), out zhTxt))
                    {
                        s_enLabelBackup[id] = cur;
                        lbl.text = zhTxt;
                    }
                }

                lbl.MarkAsChanged();
            }
        }

        private static void BackupOriginalEnglish()
        {
            if (Strings.sharedInstance != null && Strings.sharedInstance.Store != null)
            {
                foreach (KeyValuePair<string, string> kv in Strings.sharedInstance.Store)
                {
                    if (!s_enStringsBackup.ContainsKey(kv.Key))
                    {
                        s_enStringsBackup[kv.Key] = kv.Value;
                    }
                }
            }

            if (RecordManager.Instance != null && RecordManager.Instance.TRAchievements != null)
            {
                List<RecordManager.cAchievement> list = RecordManager.Instance.TRAchievements;
                for (int i = 0; i < list.Count; i++)
                {
                    RecordManager.cAchievement a = list[i];
                    if (a != null && !string.IsNullOrEmpty(a.achievementId) && !s_enAchievementsBackup.ContainsKey(a.achievementId))
                    {
                        s_enAchievementsBackup[a.achievementId] = new string[] {
                            a.name, a.preDescription, a.postDescription
                        };
                    }
                }
            }

            // Collect all scene UIFonts that render alphabetical text (skip digit-only golden HUD fonts!)
            UnityEngine.Object[] fonts = Resources.FindObjectsOfTypeAll(typeof(UIFont));
            Material templateMat = null;
            if (fonts != null)
            {
                for (int i = 0; i < fonts.Length; i++)
                {
                    UIFont uf = fonts[i] as UIFont;
                    if (uf == null || uf == s_zhFont) continue;
                    if (uf.bmFont != null && uf.bmFont.GetGlyph('a') != null)
                    {
                        if (!s_textFonts.Contains(uf)) s_textFonts.Add(uf);
                        if (templateMat == null && uf.material != null) templateMat = uf.material;
                    }
                }
            }

            if (s_zhFont != null && templateMat != null)
            {
                Material zhMat = new Material(templateMat);
                zhMat.hideFlags = HideFlags.HideAndDontSave;
                zhMat.mainTexture = s_zhFontTex;
                s_zhFont.material = zhMat;
                s_zhFont.uvRect = new Rect(0f, 0f, 1f, 1f);
                s_zhFont.MarkAsDirty();
            }

            // Collect & backup Materials and UIAtlases referencing our 4 UI atlas textures
            SyncMaterials("en");
            Debug.Log("[TempleRunPC] GameLocalization synced materials=" + s_matAtlasKey.Count + ", textFonts=" + s_textFonts.Count);
        }

        private static void SyncMaterials(string lang)
        {
            if (!s_assetsReady) return;

            UnityEngine.Object[] mats = Resources.FindObjectsOfTypeAll(typeof(Material));
            if (mats != null)
            {
                for (int i = 0; i < mats.Length; i++)
                {
                    Material mat = mats[i] as Material;
                    if (mat == null) continue;
                    string key;
                    if (!s_matAtlasKey.TryGetValue(mat, out key))
                    {
                        Texture mt = mat.mainTexture;
                        if (mt != null && !string.IsNullOrEmpty(mt.name) && s_zhAtlases.ContainsKey(mt.name))
                        {
                            key = mt.name;
                            s_matAtlasKey[mat] = key;
                            if (mt != s_zhAtlases[key] && !s_enAtlasTexByKey.ContainsKey(key))
                            {
                                s_enAtlasTexByKey[key] = mt;
                            }
                        }
                    }
                    if (!string.IsNullOrEmpty(key))
                    {
                        Texture desired = null;
                        if (lang == "zh")
                        {
                            Texture2D zt;
                            if (s_zhAtlases.TryGetValue(key, out zt)) desired = zt;
                        }
                        else
                        {
                            s_enAtlasTexByKey.TryGetValue(key, out desired);
                        }
                        if (desired != null && mat.mainTexture != desired)
                        {
                            mat.mainTexture = desired;
                        }
                    }
                }
            }

            UnityEngine.Object[] atlases = Resources.FindObjectsOfTypeAll(typeof(UIAtlas));
            if (atlases != null)
            {
                for (int i = 0; i < atlases.Length; i++)
                {
                    UIAtlas ua = atlases[i] as UIAtlas;
                    if (ua == null || ua.spriteMaterial == null) continue;
                    if (s_matAtlasKey.ContainsKey(ua.spriteMaterial))
                    {
                        if (!s_matchedAtlases.Contains(ua)) s_matchedAtlases.Add(ua);
                    }
                }
            }
            for (int i = 0; i < s_matchedAtlases.Count; i++)
            {
                if (s_matchedAtlases[i] != null) s_matchedAtlases[i].MarkAsDirty();
            }
        }

        private static void LoadAssetsFromDisk()
        {
            string zhDir = Path.Combine(Path.Combine(Application.dataPath, "Localization"), "zh");
            if (!Directory.Exists(zhDir))
            {
                Debug.Log("[TempleRunPC] Localization/zh not found at: " + zhDir);
                return;
            }

            try
            {
                string strPath = Path.Combine(zhDir, "strings_zh.txt");
                if (File.Exists(strPath))
                {
                    string[] lines = File.ReadAllLines(strPath, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string raw = lines[i];
                        if (string.IsNullOrEmpty(raw)) continue;
                        int eq = raw.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = raw.Substring(0, eq).Trim();
                        string v = raw.Substring(eq + 1).Replace("\\n", "\n");
                        if (k.StartsWith("ui_"))
                        {
                            s_zhStaticUi[k.Substring(3)] = v;
                        }
                        else
                        {
                            s_zhStrings[k] = v;
                        }
                    }
                }

                string fontPng = Path.Combine(zhDir, "tr_zh_font.png");
                string fontTxt = Path.Combine(zhDir, "tr_zh_font.txt");
                if (File.Exists(fontPng) && File.Exists(fontTxt))
                {
                    s_zhFontTex = LoadTexturePNG(fontPng);
                    if (s_zhFontTex != null)
                    {
                        GameObject go = new GameObject("TR_PC_ZHFont");
                        go.hideFlags = HideFlags.HideAndDontSave;
                        UnityEngine.Object.DontDestroyOnLoad(go);
                        s_zhFont = go.AddComponent<UIFont>();

                        string[] flines = File.ReadAllLines(fontTxt, Encoding.UTF8);
                        if (flines.Length > 1)
                        {
                            string[] hdr = flines[0].Split(',');
                            s_zhFont.bmFont.charSize = int.Parse(hdr[0], CultureInfo.InvariantCulture);
                            s_zhFont.bmFont.baseOffset = int.Parse(hdr[1], CultureInfo.InvariantCulture);
                            s_zhFont.bmFont.texWidth = int.Parse(hdr[2], CultureInfo.InvariantCulture);
                            s_zhFont.bmFont.texHeight = int.Parse(hdr[3], CultureInfo.InvariantCulture);

                            for (int i = 1; i < flines.Length; i++)
                            {
                                if (string.IsNullOrEmpty(flines[i])) continue;
                                string[] p = flines[i].Split(',');
                                if (p.Length < 8) continue;
                                int cp = int.Parse(p[0], CultureInfo.InvariantCulture);
                                BMGlyph g = s_zhFont.bmFont.GetGlyph(cp, true);
                                g.x = int.Parse(p[1], CultureInfo.InvariantCulture);
                                g.y = int.Parse(p[2], CultureInfo.InvariantCulture);
                                g.width = int.Parse(p[3], CultureInfo.InvariantCulture);
                                g.height = int.Parse(p[4], CultureInfo.InvariantCulture);
                                g.offsetX = int.Parse(p[5], CultureInfo.InvariantCulture);
                                g.offsetY = int.Parse(p[6], CultureInfo.InvariantCulture);
                                g.advance = int.Parse(p[7], CultureInfo.InvariantCulture);
                                g.channel = 15;
                            }
                        }
                    }
                }

                string[] atlasNames = new string[] {
                    "MainMenu2x", "egUI_Buttons2x", "Tutorial", "InterfaceTexture2x"
                };
                for (int i = 0; i < atlasNames.Length; i++)
                {
                    string ap = Path.Combine(zhDir, atlasNames[i] + ".png");
                    if (File.Exists(ap))
                    {
                        Texture2D tex = LoadTexturePNG(ap);
                        if (tex != null)
                        {
                            tex.name = atlasNames[i];
                            s_zhAtlases[atlasNames[i]] = tex;
                        }
                    }
                }

                s_assetsReady = (s_zhFont != null && s_zhAtlases.Count > 0);
                Debug.Log("[TempleRunPC] GameLocalization loaded zh pack: ready=" + s_assetsReady +
                          ", strings=" + s_zhStrings.Count + ", atlases=" + s_zhAtlases.Count);
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] GameLocalization load error: " + ex.Message);
            }
        }

        private static Texture2D LoadTexturePNG(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D t = new Texture2D(4, 4, TextureFormat.ARGB32, false);
                t.hideFlags = HideFlags.HideAndDontSave;
                if (t.LoadImage(bytes))
                {
                    t.filterMode = FilterMode.Bilinear;
                    t.wrapMode = TextureWrapMode.Clamp;
                    return t;
                }
            }
            catch {}
            return null;
        }
    }
}
