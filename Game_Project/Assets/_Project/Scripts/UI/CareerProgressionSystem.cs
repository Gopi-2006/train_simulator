using System;
using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Gameplay;
using IndianRailSim.Save;

namespace IndianRailSim.UI
{
    public enum GameModeType
    {
        Career = 0,
        FreeRoam = 1
    }

    public enum WeatherPreset
    {
        ClearDay = 0,
        Overcast = 1,
        MonsoonRain = 2,
        Night = 3
    }

    [Serializable]
    public class CareerMissionEntry
    {
        public string missionId;
        public string title;
        public string description;
        public string routeId;
        public string sceneName;
        public string formationId;
        public WeatherPreset weather;
        public string difficulty;
        public int targetScore;
        public bool unlockedByDefault;
        public bool isUnlocked;
        public bool completed;
        public int bestScore;
        public string bestGrade;
    }

    /// <summary>
    /// Manages versioned JSON-backed Career Mode progression (XP, Credits, Level,
    /// unlocked trains, completed missions, and Continue session state).
    /// </summary>
    public class CareerProgressionSystem
    {
        public GameSaveData SaveData { get; private set; }
        public int CareerPoints => SaveData != null ? SaveData.xp : 0;
        public int Credits => SaveData != null ? SaveData.credits : 0;
        public int PlayerLevel => SaveData != null ? SaveData.playerLevel : 1;
        public bool HasSavedSession => SaveData != null && SaveData.hasSavedSession;
        public string LastRouteId => SaveData != null ? SaveData.selectedRouteId : "ROUTE_01";
        public string LastFormationId => SaveData != null ? SaveData.selectedTrainId : "FM_WAP7_LHB_Express";
        public GameModeType LastGameMode => SaveData != null ? (GameModeType)SaveData.lastGameMode : GameModeType.Career;

        public List<CareerMissionEntry> Missions { get; } = new List<CareerMissionEntry>();

        private readonly string _customSavePath;
        private readonly HashSet<string> _unlockedFormations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public CareerProgressionSystem(string customSavePath = null)
        {
            _customSavePath = customSavePath;
            InitializeMissionCatalog();
            Load();
        }

        private void InitializeMissionCatalog()
        {
            Missions.Clear();
            Missions.Add(new CareerMissionEntry
            {
                missionId = "CAREER_01",
                title = "BNC - KJM Shatabdi Express",
                description = "Operate WAP-7 + 8 LHB Express from Bengaluru Cant. to Krishnarajapuram under strict signal compliance.",
                routeId = "ROUTE_01",
                sceneName = "Route_01_Gameplay",
                formationId = "FM_WAP7_LHB_Express",
                weather = WeatherPreset.ClearDay,
                difficulty = "Standard",
                targetScore = 900,
                unlockedByDefault = true,
                isUnlocked = true
            });
            Missions.Add(new CareerMissionEntry
            {
                missionId = "CAREER_02",
                title = "Suburban MEMU Morning Peak",
                description = "Run an 8-Car MEMU commuter service across the 10 km electrified corridor with AI traffic ahead.",
                routeId = "ROUTE_02_10KM",
                sceneName = "Route_02_Long_10km",
                formationId = "FM_MEMU_8Car",
                weather = WeatherPreset.Overcast,
                difficulty = "Standard",
                targetScore = 950,
                unlockedByDefault = true,
                isUnlocked = true
            });
            Missions.Add(new CareerMissionEntry
            {
                missionId = "CAREER_03",
                title = "Heavy BOXN Freight Haul",
                description = "Haul a 12-wagon WAG-9 freight consist across 10 km while managing long braking distances.",
                routeId = "ROUTE_02_10KM",
                sceneName = "Route_02_Long_10km",
                formationId = "FM_WAG9_Freight",
                weather = WeatherPreset.MonsoonRain,
                difficulty = "Hard",
                targetScore = 1000,
                unlockedByDefault = false,
                isUnlocked = false
            });
            Missions.Add(new CareerMissionEntry
            {
                missionId = "CAREER_04",
                title = "Vande Bharat Flagship Run",
                description = "Command the 16-Coach Vande Bharat EMU on a high-speed night run along the 10 km corridor.",
                routeId = "ROUTE_02_10KM",
                sceneName = "Route_02_Long_10km",
                formationId = "FM_VandeBharat_16Coach",
                weather = WeatherPreset.Night,
                difficulty = "Expert",
                targetScore = 1050,
                unlockedByDefault = false,
                isUnlocked = false
            });
        }

        public void Load()
        {
            SaveData = GameSaveSystem.Load(_customSavePath);
            SyncFromSaveData();
        }

        public void Save()
        {
            if (SaveData != null)
                GameSaveSystem.Save(SaveData, _customSavePath);
        }

        private void SyncFromSaveData()
        {
            _unlockedFormations.Clear();
            if (SaveData.unlockedTrainIds != null)
            {
                foreach (string id in SaveData.unlockedTrainIds)
                {
                    if (!string.IsNullOrEmpty(id)) _unlockedFormations.Add(id);
                }
            }

            foreach (var m in Missions)
            {
                var rec = FindRecord(m.missionId);
                m.isUnlocked = m.unlockedByDefault || (rec != null && rec.isUnlocked);
                m.completed = rec != null && rec.completed;
                m.bestScore = rec != null ? rec.bestScore : 0;
                m.bestGrade = rec != null && !string.IsNullOrEmpty(rec.bestGrade) ? rec.bestGrade : "-";
            }
        }

        private MissionSaveRecord FindRecord(string missionId)
        {
            if (SaveData?.missionRecords == null) return null;
            foreach (var r in SaveData.missionRecords)
            {
                if (r != null && r.missionId == missionId) return r;
            }
            return null;
        }

        private MissionSaveRecord GetOrCreateRecord(string missionId)
        {
            var rec = FindRecord(missionId);
            if (rec != null) return rec;
            rec = new MissionSaveRecord { missionId = missionId };
            SaveData.missionRecords.Add(rec);
            return rec;
        }

        public void SaveLastSession(string routeId, string formationId, GameModeType mode)
        {
            if (SaveData == null) Load();
            SaveData.hasSavedSession = true;
            SaveData.selectedRouteId = string.IsNullOrEmpty(routeId) ? "ROUTE_01" : routeId;
            SaveData.selectedTrainId = string.IsNullOrEmpty(formationId) ? "FM_WAP7_LHB_Express" : formationId;
            SaveData.lastGameMode = (int)mode;
            Save();
        }

        public void ResetCareerProgress()
        {
            SaveData = GameSaveSystem.ResetProgress(true, _customSavePath);
            InitializeMissionCatalog();
            SyncFromSaveData();
        }

        public bool IsFormationUnlocked(string formationId, GameModeType mode)
        {
            if (mode == GameModeType.FreeRoam) return true;
            if (string.IsNullOrEmpty(formationId)) return true;
            return _unlockedFormations.Contains(formationId);
        }

        public void UnlockFormation(string formationId)
        {
            if (string.IsNullOrEmpty(formationId) || SaveData == null) return;
            if (!SaveData.unlockedTrainIds.Contains(formationId))
                SaveData.unlockedTrainIds.Add(formationId);
            _unlockedFormations.Add(formationId);
        }

        public void RecordMissionResult(string missionId, MissionResultData result)
        {
            if (!result.completed) return;
            if (SaveData == null) Load();

            int xpGain = result.xpAwarded > 0 ? result.xpAwarded : Mathf.Max(100, result.finalScore / 2);
            int creditGain = result.creditsAwarded > 0 ? result.creditsAwarded : Mathf.Max(50, result.finalScore / 4);

            SaveData.xp += xpGain;
            SaveData.credits += creditGain;
            SaveData.playerLevel = Mathf.Max(1, 1 + (SaveData.xp / 1000));

            if (SaveData.xp >= 500)
            {
                UnlockFormation("FM_WAP5_Express");
                UnlockFormation("FM_WAG9_Freight");
            }
            if (SaveData.xp >= 1200)
            {
                UnlockFormation("FM_DoubleHeaded_WAG9");
                UnlockFormation("FM_TopAndTail_WAP5");
                UnlockFormation("FM_VandeBharat_16Coach");
            }

            for (int i = 0; i < Missions.Count; i++)
            {
                var m = Missions[i];
                if (m.missionId == missionId)
                {
                    var rec = GetOrCreateRecord(m.missionId);
                    rec.isUnlocked = true;
                    rec.completed = true;
                    if (result.finalScore > rec.bestScore)
                    {
                        rec.bestScore = result.finalScore;
                        rec.bestGrade = result.performanceGrade;
                    }

                    if (i + 1 < Missions.Count)
                    {
                        var nextRec = GetOrCreateRecord(Missions[i + 1].missionId);
                        nextRec.isUnlocked = true;
                    }
                    break;
                }
            }

            Save();
            SyncFromSaveData();
        }
    }
}
