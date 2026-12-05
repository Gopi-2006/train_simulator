using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using IndianRailSim.Core;
using IndianRailSim.Route;
using IndianRailSim.Save;
using IndianRailSim.Camera;
using IndianRailSim.Audio;

namespace IndianRailSim.UI
{
    /// <summary>
    /// Persistent cross-scene session manager bridging MainMenu, Train/Route Selection,
    /// Career/Free Roam mode, Difficulty, versioned JSON Save/Settings, and gameplay scenes.
    /// </summary>
    public class GameSessionManager : MonoBehaviour
    {
        public static GameSessionManager Instance { get; private set; }
        public static bool HasActiveSession => Instance != null && Instance._sessionLaunchRequested;

        [Header("Available Catalogs")]
        public List<TrainFormationConfig> availableFormations = new List<TrainFormationConfig>();
        public List<RouteConfig> availableRoutes = new List<RouteConfig>();

        [Header("Current Selection")]
        public GameModeType currentGameMode = GameModeType.Career;
        public DifficultyLevel currentDifficulty = DifficultyLevel.Normal;
        public WeatherPreset currentWeather = WeatherPreset.ClearDay;
        public TrainFormationConfig selectedFormation;
        public RouteConfig selectedRoute;
        public string selectedSceneName = "Route_01_Gameplay";
        public string activeCareerMissionId = "CAREER_01";

        [Header("Settings")]
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float engineVolume = 0.85f;
        [Range(0f, 1f)] public float hornVolume = 0.90f;
        [Range(0f, 1f)] public float environmentVolume = 0.80f;
        public int qualityLevel = 2;
        public int resolutionWidth = 1920;
        public int resolutionHeight = 1080;
        public bool fullscreen = true;
        [Range(0.2f, 3.0f)] public float cameraSensitivity = 1.0f;
        public bool hudVisible = true;
        public bool showOperationsBoard = true;

        public CareerProgressionSystem Career { get; private set; }
        private bool _sessionLaunchRequested;

        public static GameSessionManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<GameSessionManager>();
            if (existing != null)
            {
                Instance = existing;
                if (Application.isPlaying) DontDestroyOnLoad(existing.gameObject);
                existing.InitializeIfNeeded();
                return existing;
            }
            var go = new GameObject("GameSessionManager");
            var mgr = go.AddComponent<GameSessionManager>();
            if (Application.isPlaying) DontDestroyOnLoad(go);
            mgr.InitializeIfNeeded();
            return mgr;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!_sessionLaunchRequested) return;
            if (scene.name != "Route_01_Gameplay" && scene.name != "Route_02_Long_10km") return;

            if (FindFirstObjectByType<IndianRailSim.Gameplay.GameSessionSceneBridge>() == null)
            {
                var bridgeGo = new GameObject("GameSessionSceneBridge");
                bridgeGo.AddComponent<IndianRailSim.Gameplay.GameSessionSceneBridge>();
            }
        }

        public void InitializeIfNeeded()
        {
            if (Career == null)
                Career = new CareerProgressionSystem();
            LoadSettings();
            ApplySettings();
        }

        public void LoadSettings()
        {
            if (Career == null) Career = new CareerProgressionSystem();
            Career.Load();
            var data = Career.SaveData;
            if (data == null) return;

            currentDifficulty = (DifficultyLevel)Mathf.Clamp(data.difficultyLevel, 0, 2);
            if (data.settings != null)
            {
                masterVolume = Mathf.Clamp01(data.settings.masterVolume);
                engineVolume = Mathf.Clamp01(data.settings.engineVolume);
                hornVolume = Mathf.Clamp01(data.settings.hornVolume);
                environmentVolume = Mathf.Clamp01(data.settings.environmentVolume);
                qualityLevel = Mathf.Clamp(data.settings.qualityLevel, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
                resolutionWidth = data.settings.resolutionWidth > 0 ? data.settings.resolutionWidth : 1920;
                resolutionHeight = data.settings.resolutionHeight > 0 ? data.settings.resolutionHeight : 1080;
                fullscreen = data.settings.fullscreen;
                cameraSensitivity = Mathf.Clamp(data.settings.cameraSensitivity, 0.2f, 3.0f);
                hudVisible = data.settings.hudVisible;
                showOperationsBoard = data.settings.showOperationsBoard;
            }
        }

        public void SaveAndApplySettings(float volume, int qualityIdx, bool opsBoard)
        {
            SaveAndApplyAllSettings(
                volume, engineVolume, hornVolume, environmentVolume,
                qualityIdx, resolutionWidth, resolutionHeight, fullscreen,
                cameraSensitivity, hudVisible, opsBoard, currentDifficulty);
        }

        public void SaveAndApplyAllSettings(
            float masterVol, float engVol, float hornVol, float envVol,
            int qualityIdx, int resW, int resH, bool isFullscreen,
            float camSens, bool isHudVisible, bool opsBoard, DifficultyLevel difficulty)
        {
            masterVolume = Mathf.Clamp01(masterVol);
            engineVolume = Mathf.Clamp01(engVol);
            hornVolume = Mathf.Clamp01(hornVol);
            environmentVolume = Mathf.Clamp01(envVol);
            qualityLevel = Mathf.Clamp(qualityIdx, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            resolutionWidth = Mathf.Max(640, resW);
            resolutionHeight = Mathf.Max(360, resH);
            fullscreen = isFullscreen;
            cameraSensitivity = Mathf.Clamp(camSens, 0.2f, 3.0f);
            hudVisible = isHudVisible;
            showOperationsBoard = opsBoard;
            currentDifficulty = difficulty;

            if (Career == null) Career = new CareerProgressionSystem();
            var data = Career.SaveData ?? GameSaveSystem.Load();
            data.difficultyLevel = (int)currentDifficulty;
            if (data.settings == null) data.settings = new SettingsSaveData();
            data.settings.masterVolume = masterVolume;
            data.settings.engineVolume = engineVolume;
            data.settings.hornVolume = hornVolume;
            data.settings.environmentVolume = environmentVolume;
            data.settings.qualityLevel = qualityLevel;
            data.settings.resolutionWidth = resolutionWidth;
            data.settings.resolutionHeight = resolutionHeight;
            data.settings.fullscreen = fullscreen;
            data.settings.cameraSensitivity = cameraSensitivity;
            data.settings.hudVisible = hudVisible;
            data.settings.showOperationsBoard = showOperationsBoard;

            Career.Save();
            ApplySettings();
        }

        public void ApplySettings()
        {
            AudioListener.volume = masterVolume;

            var audioCtrl = FindFirstObjectByType<TrainAudioController>();
            if (audioCtrl != null)
            {
                audioCtrl.masterVolume = masterVolume;
                audioCtrl.engineVolume = engineVolume;
                audioCtrl.hornVolume = hornVolume;
                audioCtrl.environmentVolume = environmentVolume;
            }

            if (QualitySettings.names != null && QualitySettings.names.Length > 0)
            {
                int clamped = Mathf.Clamp(qualityLevel, 0, QualitySettings.names.Length - 1);
                if (QualitySettings.GetQualityLevel() != clamped)
                    QualitySettings.SetQualityLevel(clamped, false);
            }

            if (!Application.isBatchMode && resolutionWidth >= 640 && resolutionHeight >= 360)
            {
                Screen.SetResolution(resolutionWidth, resolutionHeight, fullscreen);
            }

            var camCtrl = FindFirstObjectByType<TrainCameraController>();
            if (camCtrl != null)
                camCtrl.CameraSensitivity = cameraSensitivity;
        }

        public TrainFormationConfig FindFormationById(string formationId)
        {
            if (string.IsNullOrEmpty(formationId)) return null;
            for (int i = 0; i < availableFormations.Count; i++)
            {
                var f = availableFormations[i];
                if (f != null && (f.name == formationId || f.formationName == formationId))
                    return f;
            }
            return null;
        }

        public RouteConfig FindRouteById(string routeId)
        {
            if (string.IsNullOrEmpty(routeId)) return null;
            for (int i = 0; i < availableRoutes.Count; i++)
            {
                var r = availableRoutes[i];
                if (r != null && r.routeId == routeId)
                    return r;
            }
            return null;
        }

        public void SelectRouteCard(RouteMetadataCard card)
        {
            if (card == null) return;
            selectedSceneName = card.sceneName;
            var matched = FindRouteById(card.routeId);
            if (matched != null) selectedRoute = matched;
        }

        public void LaunchSelectedGameplay()
        {
            InitializeIfNeeded();
            Time.timeScale = 1f;
            _sessionLaunchRequested = true;

            string routeId = selectedRoute != null ? selectedRoute.routeId : (selectedSceneName == "Route_02_Long_10km" ? "ROUTE_02_10KM" : "ROUTE_01");
            string formId = selectedFormation != null ? selectedFormation.name : "FM_WAP7_LHB_Express";
            Career.SaveLastSession(routeId, formId, currentGameMode);

            if (Application.CanStreamedLevelBeLoaded(selectedSceneName))
                SceneManager.LoadScene(selectedSceneName);
            else
                Debug.LogWarning($"[GameSessionManager] Scene '{selectedSceneName}' is not in Build Settings.");
        }

        public void LaunchContinueSession()
        {
            InitializeIfNeeded();
            currentGameMode = Career.LastGameMode;
            var r = FindRouteById(Career.LastRouteId);
            if (r != null) selectedRoute = r;
            selectedSceneName = Career.LastRouteId == "ROUTE_02_10KM" ? "Route_02_Long_10km" : "Route_01_Gameplay";
            var f = FindFormationById(Career.LastFormationId);
            if (f != null) selectedFormation = f;
            LaunchSelectedGameplay();
        }

        public void LaunchCareerMission(CareerMissionEntry mission)
        {
            if (mission == null || !mission.isUnlocked) return;
            currentGameMode = GameModeType.Career;
            activeCareerMissionId = mission.missionId;
            currentWeather = mission.weather;
            selectedSceneName = mission.sceneName;
            var r = FindRouteById(mission.routeId);
            if (r != null) selectedRoute = r;
            var f = FindFormationById(mission.formationId);
            if (f != null) selectedFormation = f;
            LaunchSelectedGameplay();
        }

        public void RestartActiveMission()
        {
            Time.timeScale = 1f;
            string current = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(current) && Application.CanStreamedLevelBeLoaded(current))
                SceneManager.LoadScene(current);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            _sessionLaunchRequested = false;
            if (Application.CanStreamedLevelBeLoaded("MainMenu"))
                SceneManager.LoadScene("MainMenu");
        }
    }
}
