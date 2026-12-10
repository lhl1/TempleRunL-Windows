using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace TempleRunPCMod
{
    public sealed class SaveSlotInfo
    {
        public string Name;
        public string DirPath;
        public string FilePath;
        public DateTime Modified;
        public long SizeBytes;
    }

    public static class SaveManager
    {
        private static bool s_migratedChecked = false;
        private static string s_cachedSavesDir = null;

        public static string GetSavesDirectory()
        {
            if (string.IsNullOrEmpty(s_cachedSavesDir))
            {
                s_cachedSavesDir = Path.Combine(PCConfig.GetExecutableDirectory(), "saves");
            }
            try
            {
                if (!Directory.Exists(s_cachedSavesDir))
                {
                    Directory.CreateDirectory(s_cachedSavesDir);
                }
            }
            catch {}
            EnsureMigratedOnce();
            return s_cachedSavesDir;
        }

        public static string GetSlotsDirectory()
        {
            string dir = Path.Combine(GetSavesDirectory(), "slots");
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            }
            catch {}
            return dir;
        }

        private static void EnsureMigratedOnce()
        {
            if (s_migratedChecked) return;
            s_migratedChecked = true;
            try
            {
                string dstRec = Path.Combine(s_cachedSavesDir, "recordmanager.dat");
                if (File.Exists(dstRec)) return;

                string oldDir = Application.persistentDataPath;
                if (string.IsNullOrEmpty(oldDir) || !Directory.Exists(oldDir)) return;

                string srcRec = Path.Combine(oldDir, "recordmanager.dat");
                if (File.Exists(srcRec) && new FileInfo(srcRec).Length > 0)
                {
                    File.Copy(srcRec, dstRec, false);
                    string srcSaved = Path.Combine(oldDir, "SavedGame.dat");
                    string dstSaved = Path.Combine(s_cachedSavesDir, "SavedGame.dat");
                    if (File.Exists(srcSaved) && !File.Exists(dstSaved))
                    {
                        File.Copy(srcSaved, dstSaved, false);
                    }
                    Debug.Log("[TempleRunPC] Migrated legacy AppData save into portable saves\\ folder.");
                }
            }
            catch {}
        }

        public static string GetRecordFilePath(RecordManager rm)
        {
            string name = (rm != null && !string.IsNullOrEmpty(rm.SaveDataPath)) ? rm.SaveDataPath : "recordmanager.dat";
            return Path.Combine(GetSavesDirectory(), name);
        }

        public static string GetAltRecordFilePath(RecordManager rm)
        {
            string name = (rm != null && !string.IsNullOrEmpty(rm.SaveDataPath)) ? rm.SaveDataPath : "recordmanager.dat";
            return Path.Combine(GetSavesDirectory(), "ALT_" + name);
        }

        public static string GetDummyFilePath()
        {
            return Path.Combine(GetSavesDirectory(), "SpaceHolder.dat");
        }

        public static string GetSavedGamePath()
        {
            return Path.Combine(GetSavesDirectory(), "SavedGame.dat");
        }

        public static List<SaveSlotInfo> ListSlots()
        {
            List<SaveSlotInfo> list = new List<SaveSlotInfo>();
            try
            {
                string slotsDir = GetSlotsDirectory();
                if (!Directory.Exists(slotsDir)) return list;
                string[] dirs = Directory.GetDirectories(slotsDir);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string d = dirs[i];
                    string recFile = Path.Combine(d, "recordmanager.dat");
                    if (!File.Exists(recFile)) continue;
                    FileInfo fi = new FileInfo(recFile);
                    SaveSlotInfo info = new SaveSlotInfo();
                    info.Name = Path.GetFileName(d);
                    info.DirPath = d;
                    info.FilePath = recFile;
                    info.Modified = fi.LastWriteTime;
                    info.SizeBytes = fi.Length;
                    list.Add(info);
                }
                list.Sort(delegate(SaveSlotInfo a, SaveSlotInfo b)
                {
                    return b.Modified.CompareTo(a.Modified);
                });
            }
            catch {}
            return list;
        }

        public static string CreateSlotSnapshot(string label)
        {
            try
            {
                if (RecordManager.Instance != null)
                {
                    RecordManager.Instance.SaveRecords();
                }
                string savesDir = GetSavesDirectory();
                string srcRec = Path.Combine(savesDir, "recordmanager.dat");
                if (!File.Exists(srcRec))
                {
                    return null;
                }
                string safe = SanitizeSlotName(label);
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string slotName = string.IsNullOrEmpty(safe) ? ("slot_" + stamp) : (stamp + "_" + safe);
                string slotDir = Path.Combine(GetSlotsDirectory(), slotName);
                Directory.CreateDirectory(slotDir);
                File.Copy(srcRec, Path.Combine(slotDir, "recordmanager.dat"), true);

                string srcRun = Path.Combine(savesDir, "SavedGame.dat");
                if (File.Exists(srcRun))
                {
                    File.Copy(srcRun, Path.Combine(slotDir, "SavedGame.dat"), true);
                }
                return slotName;
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] CreateSlotSnapshot error: " + ex.Message);
                return null;
            }
        }

        public static bool LoadSlot(SaveSlotInfo slot)
        {
            if (slot == null || !File.Exists(slot.FilePath)) return false;
            try
            {
                string savesDir = GetSavesDirectory();
                string dstRec = Path.Combine(savesDir, "recordmanager.dat");
                string dstAlt = Path.Combine(savesDir, "ALT_recordmanager.dat");
                string dstRun = Path.Combine(savesDir, "SavedGame.dat");

                File.Copy(slot.FilePath, dstRec, true);
                File.Copy(slot.FilePath, dstAlt, true);

                string srcRun = Path.Combine(slot.DirPath, "SavedGame.dat");
                if (File.Exists(srcRun)) File.Copy(srcRun, dstRun, true);
                else if (File.Exists(dstRun)) File.Delete(dstRun);

                ReloadRecordManagerInMemory();
                return true;
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] LoadSlot error: " + ex.Message);
                return false;
            }
        }

        public static bool DeleteSlot(SaveSlotInfo slot)
        {
            if (slot == null || string.IsNullOrEmpty(slot.DirPath)) return false;
            try
            {
                if (Directory.Exists(slot.DirPath))
                {
                    Directory.Delete(slot.DirPath, true);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] DeleteSlot error: " + ex.Message);
            }
            return false;
        }

        public static void DeleteCurrentSave()
        {
            try
            {
                string savesDir = GetSavesDirectory();
                TryDelete(Path.Combine(savesDir, "recordmanager.dat"));
                TryDelete(Path.Combine(savesDir, "ALT_recordmanager.dat"));
                TryDelete(Path.Combine(savesDir, "SavedGame.dat"));
                TryDelete(Path.Combine(savesDir, "SpaceHolder.dat"));

                RecordManager rm = RecordManager.Instance;
                if (rm != null)
                {
                    if (rm.PlayerRecords != null) rm.PlayerRecords.Clear();
                    if (rm.AchievementRecords != null) rm.AchievementRecords.Clear();

                    int pid = (PlayerManager.Instance != null) ? PlayerManager.Instance.GetActivePlayer() : 1;
                    RecordManager.cPlayerRecord rec = rm.FindOrCreatePlayerRecord(pid);
                    if (rec != null) rec.SetDefaults();

                    MethodInfo setupAch = typeof(RecordManager).GetMethod("SetupAchievements",
                        BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                    if (setupAch != null) setupAch.Invoke(rm, null);

                    rm.SaveRecords();
                    RefreshActiveCharacterModel();
                }
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] DeleteCurrentSave error: " + ex.Message);
            }
        }

        public static void ReloadRecordManagerInMemory()
        {
            try
            {
                RecordManager rm = RecordManager.Instance;
                if (rm == null) return;
                MethodInfo deser = typeof(RecordManager).GetMethod("DeserializeRecordManager",
                    BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                if (deser != null)
                {
                    deser.Invoke(rm, null);
                }
                RefreshActiveCharacterModel();
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] ReloadRecordManagerInMemory warning: " + ex.Message);
            }
        }

        private static void RefreshActiveCharacterModel()
        {
            try
            {
                GameController gc = GameController.SharedInstance;
                if (gc != null && gc.GamePlayer != null)
                {
                    gc.GamePlayer.SetupCharacter();
                    gc.GamePlayer.ApplyPlayerTexture();
                }
            }
            catch {}
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch {}
        }

        private static string SanitizeSlotName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            char[] bad = Path.GetInvalidFileNameChars();
            string s = raw.Trim();
            for (int i = 0; i < bad.Length; i++)
            {
                s = s.Replace(bad[i], '_');
            }
            s = s.Replace(' ', '_');
            if (s.Length > 24) s = s.Substring(0, 24);
            return s;
        }
    }
}
