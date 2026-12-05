using System;
using System.Collections.Generic;
using UnityEngine;

namespace IndianRailSim.Save
{
    public enum DifficultyLevel
    {
        Easy = 0,
        Normal = 1,
        Expert = 2
    }

    [Serializable]
    public struct DifficultyParameters
    {
        public DifficultyLevel level;
        public float brakeAssistMultiplier;
        public float signalWarningDistanceMeters;
        public float overspeedToleranceKmh;
        public float penaltyMultiplier;
        public bool autoOverspeedWarning;

        public static DifficultyParameters For(DifficultyLevel level)
        {
            switch (level)
            {
                case DifficultyLevel.Easy:
                    return new DifficultyParameters
                    {
                        level = DifficultyLevel.Easy,
                        brakeAssistMultiplier = 1.25f,
                        signalWarningDistanceMeters = 320f,
                        overspeedToleranceKmh = 6.0f,
                        penaltyMultiplier = 0.5f,
                        autoOverspeedWarning = true
                    };
                case DifficultyLevel.Expert:
                    return new DifficultyParameters
                    {
                        level = DifficultyLevel.Expert,
                        brakeAssistMultiplier = 0.85f,
                        signalWarningDistanceMeters = 140f,
                        overspeedToleranceKmh = 0.5f,
                        penaltyMultiplier = 1.5f,
                        autoOverspeedWarning = false
                    };
                default:
                    return new DifficultyParameters
                    {
                        level = DifficultyLevel.Normal,
                        brakeAssistMultiplier = 1.0f,
                        signalWarningDistanceMeters = 220f,
                        overspeedToleranceKmh = 2.0f,
                        penaltyMultiplier = 1.0f,
                        autoOverspeedWarning = true
                    };
            }
        }
    }

    [Serializable]
    public class MissionSaveRecord
    {
        public string missionId;
        public bool isUnlocked;
        public bool completed;
        public int bestScore;
        public string bestGrade = "-";
    }

    [Serializable]
    public class SettingsSaveData
    {
        public float masterVolume = 0.85f;
        public float engineVolume = 0.85f;
        public float hornVolume = 0.90f;
        public float environmentVolume = 0.80f;
        public int qualityLevel = 2;
        public int resolutionWidth = 1920;
        public int resolutionHeight = 1080;
        public bool fullscreen = true;
        public float cameraSensitivity = 1.0f;
        public bool hudVisible = true;
        public bool showOperationsBoard = true;
    }

    [Serializable]
    public class GameSaveData
    {
        public const int CurrentSaveVersion = 2;

        public int saveVersion = CurrentSaveVersion;
        public int xp;
        public int credits;
        public int playerLevel = 1;
        public int difficultyLevel = (int)DifficultyLevel.Normal;
        public int lastGameMode;
        public bool hasSavedSession;
        public string selectedTrainId = "FM_WAP7_LHB_Express";
        public string selectedRouteId = "ROUTE_01";
        public List<string> unlockedTrainIds = new List<string>();
        public List<MissionSaveRecord> missionRecords = new List<MissionSaveRecord>();
        public SettingsSaveData settings = new SettingsSaveData();

        public static GameSaveData CreateDefault()
        {
            var data = new GameSaveData
            {
                saveVersion = CurrentSaveVersion,
                xp = 0,
                credits = 0,
                playerLevel = 1,
                difficultyLevel = (int)DifficultyLevel.Normal,
                lastGameMode = 0,
                hasSavedSession = false,
                selectedTrainId = "FM_WAP7_LHB_Express",
                selectedRouteId = "ROUTE_01",
                settings = new SettingsSaveData()
            };
            data.unlockedTrainIds.AddRange(new[]
            {
                "FM_WAP7_LHB_Express",
                "FM_WAP4_Passenger",
                "FM_WDM3A_DieselPassenger",
                "FM_MEMU_8Car",
                "FM_DEMU_6Car"
            });
            return data;
        }
    }
}
