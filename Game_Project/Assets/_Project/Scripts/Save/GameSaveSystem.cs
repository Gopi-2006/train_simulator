using System;
using System.IO;
using UnityEngine;

namespace IndianRailSim.Save
{
    /// <summary>
    /// Versioned local JSON save system with automatic pre-overwrite backup (.bak),
    /// corruption detection, backup recovery, and schema migration.
    /// </summary>
    public static class GameSaveSystem
    {
        public static string DefaultSavePath => Path.Combine(Application.persistentDataPath, "IndianRailSim_Save.json");
        public static string GetBackupPath(string savePath) => savePath + ".bak";

        public static bool LastLoadRecoveredFromBackup { get; private set; }
        public static bool LastLoadMigrated { get; private set; }

        public static GameSaveData Load(string customSavePath = null)
        {
            string path = string.IsNullOrEmpty(customSavePath) ? DefaultSavePath : customSavePath;
            string bakPath = GetBackupPath(path);
            LastLoadRecoveredFromBackup = false;
            LastLoadMigrated = false;

            if (TryReadAndValidate(path, out var data))
            {
                if (SaveMigrationHandler.NeedsMigration(data))
                {
                    data = SaveMigrationHandler.Migrate(data);
                    LastLoadMigrated = true;
                    Save(data, path);
                }
                return data;
            }

            // Primary missing or corrupted -> try backup recovery
            if (TryReadAndValidate(bakPath, out var bakData))
            {
                LastLoadRecoveredFromBackup = true;
                if (SaveMigrationHandler.NeedsMigration(bakData))
                {
                    bakData = SaveMigrationHandler.Migrate(bakData);
                    LastLoadMigrated = true;
                }
                Save(bakData, path);
                Debug.LogWarning($"[GameSaveSystem] Primary save missing/corrupted; recovered from backup: {bakPath}");
                return bakData;
            }

            // Fresh default save
            var fresh = GameSaveData.CreateDefault();
            Save(fresh, path);
            return fresh;
        }

        public static void Save(GameSaveData data, string customSavePath = null)
        {
            if (data == null) return;
            string path = string.IsNullOrEmpty(customSavePath) ? DefaultSavePath : customSavePath;
            string bakPath = GetBackupPath(path);

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            data.saveVersion = GameSaveData.CurrentSaveVersion;

            // Backup existing valid save before overwriting
            if (File.Exists(path) && TryReadAndValidate(path, out _))
            {
                File.Copy(path, bakPath, true);
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(path, json);
        }

        public static GameSaveData ResetProgress(bool preserveSettings = true, string customSavePath = null)
        {
            string path = string.IsNullOrEmpty(customSavePath) ? DefaultSavePath : customSavePath;
            SettingsSaveData keptSettings = null;
            if (preserveSettings && TryReadAndValidate(path, out var existing) && existing.settings != null)
                keptSettings = existing.settings;

            var fresh = GameSaveData.CreateDefault();
            if (keptSettings != null)
                fresh.settings = keptSettings;

            Save(fresh, path);
            return fresh;
        }

        private static bool TryReadAndValidate(string filePath, out GameSaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(filePath)) return false;
                string json = File.ReadAllText(filePath);
                if (string.IsNullOrWhiteSpace(json)) return false;

                var parsed = JsonUtility.FromJson<GameSaveData>(json);
                if (parsed == null) return false;
                // Must have at least a valid version or recognizable fields
                if (parsed.saveVersion <= 0 && (parsed.unlockedTrainIds == null || parsed.unlockedTrainIds.Count == 0))
                    return false;

                data = parsed;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
