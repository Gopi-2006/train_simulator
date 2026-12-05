using System;
using UnityEngine;

namespace IndianRailSim.Save
{
    /// <summary>
    /// Migrates missing or older save file schemas (v0 / v1) forward to GameSaveData.CurrentSaveVersion.
    /// </summary>
    public static class SaveMigrationHandler
    {
        public static bool NeedsMigration(GameSaveData data)
        {
            return data == null || data.saveVersion < GameSaveData.CurrentSaveVersion;
        }

        public static GameSaveData Migrate(GameSaveData data)
        {
            if (data == null)
                return GameSaveData.CreateDefault();

            int startVersion = data.saveVersion;
            if (startVersion <= 0)
            {
                // Legacy/unversioned save -> normalize to v1 first
                data.saveVersion = 1;
                if (data.unlockedTrainIds == null) data.unlockedTrainIds = new System.Collections.Generic.List<string>();
                if (data.unlockedTrainIds.Count == 0)
                    data.unlockedTrainIds.AddRange(GameSaveData.CreateDefault().unlockedTrainIds);
                if (data.missionRecords == null) data.missionRecords = new System.Collections.Generic.List<MissionSaveRecord>();
                if (data.settings == null) data.settings = new SettingsSaveData();
            }

            if (data.saveVersion == 1)
            {
                // v1 -> v2: add credits, playerLevel, difficulty, expanded audio/display/camera settings
                data.playerLevel = Mathf.Max(1, 1 + (data.xp / 1000));
                data.credits = Mathf.Max(0, data.credits);
                if (data.settings == null) data.settings = new SettingsSaveData();
                if (data.settings.engineVolume <= 0.001f && data.settings.masterVolume > 0.01f)
                    data.settings.engineVolume = 0.85f;
                if (data.settings.hornVolume <= 0.001f && data.settings.masterVolume > 0.01f)
                    data.settings.hornVolume = 0.90f;
                if (data.settings.environmentVolume <= 0.001f && data.settings.masterVolume > 0.01f)
                    data.settings.environmentVolume = 0.80f;
                if (data.settings.resolutionWidth <= 0) data.settings.resolutionWidth = 1920;
                if (data.settings.resolutionHeight <= 0) data.settings.resolutionHeight = 1080;
                if (data.settings.cameraSensitivity <= 0.05f) data.settings.cameraSensitivity = 1.0f;
                data.saveVersion = 2;
            }

            if (data.unlockedTrainIds == null) data.unlockedTrainIds = new System.Collections.Generic.List<string>();
            if (data.missionRecords == null) data.missionRecords = new System.Collections.Generic.List<MissionSaveRecord>();
            if (data.settings == null) data.settings = new SettingsSaveData();
            data.saveVersion = GameSaveData.CurrentSaveVersion;
            return data;
        }
    }
}
