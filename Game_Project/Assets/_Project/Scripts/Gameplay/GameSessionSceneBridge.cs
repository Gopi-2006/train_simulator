using UnityEngine;
using IndianRailSim.Gameplay;
using IndianRailSim.UI;

namespace IndianRailSim.Gameplay
{
    /// <summary>
    /// Automatically applies GameSessionManager selections (formation, mode, difficulty, weather,
    /// settings, PauseMenuUI, MissionResultsUI) when a route scene loads from MainMenu, and records
    /// Career Mode completion results without modifying standalone scene behavior.
    /// </summary>
    public class GameSessionSceneBridge : MonoBehaviour
    {
        public RailwayMissionManager missionManager;
        public RailwayJourneyController journeyController;
        public RailwayTrafficUI trafficUI;
        public MissionResultsUI missionResultsUI;
        public PauseMenuUI pauseMenuUI;

        private void Awake()
        {
            if (!GameSessionManager.HasActiveSession) return;
            var session = GameSessionManager.Instance;

            if (!missionManager) missionManager = FindFirstObjectByType<RailwayMissionManager>();
            if (!journeyController) journeyController = FindFirstObjectByType<RailwayJourneyController>();
            if (!trafficUI) trafficUI = FindFirstObjectByType<RailwayTrafficUI>();

            if (journeyController != null)
                journeyController.difficulty = session.currentDifficulty;

            if (missionManager != null)
            {
                if (session.selectedFormation != null)
                    missionManager.selectedFormation = session.selectedFormation;
                if (session.selectedRoute != null && session.selectedRoute.routeId == missionManager.activeRoute?.routeId)
                    missionManager.activeRoute = session.selectedRoute;
            }

            if (trafficUI != null)
                trafficUI.gameObject.SetActive(session.showOperationsBoard);

            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                if (!pauseMenuUI) pauseMenuUI = PauseMenuUI.BuildDefaultUI(canvas.transform);
                if (!missionResultsUI) missionResultsUI = MissionResultsUI.BuildDefaultUI(canvas.transform);
            }

            session.ApplySettings();
            ApplyWeatherLighting(session.currentWeather);
        }

        private void OnEnable()
        {
            if (!journeyController) journeyController = FindFirstObjectByType<RailwayJourneyController>();
            if (journeyController != null)
                journeyController.OnJourneyCompleted += HandleJourneyCompleted;
        }

        private void OnDisable()
        {
            if (journeyController != null)
                journeyController.OnJourneyCompleted -= HandleJourneyCompleted;
        }

        private void HandleJourneyCompleted(MissionResultData result)
        {
            if (missionResultsUI != null)
                missionResultsUI.ShowResults(result);

            if (!GameSessionManager.HasActiveSession) return;
            var session = GameSessionManager.Instance;
            if (session.currentGameMode == GameModeType.Career)
            {
                session.Career.RecordMissionResult(session.activeCareerMissionId, result);
            }
        }

        public static void ApplyWeatherLighting(WeatherPreset preset)
        {
            Light dirLight = RenderSettings.sun;
            if (dirLight == null)
            {
                var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                foreach (var l in lights)
                {
                    if (l.type == LightType.Directional) { dirLight = l; break; }
                }
            }

            switch (preset)
            {
                case WeatherPreset.ClearDay:
                    if (dirLight != null) { dirLight.intensity = 1.25f; dirLight.color = new Color(1f, 0.96f, 0.88f); }
                    RenderSettings.fogDensity = 0.0008f;
                    break;
                case WeatherPreset.Overcast:
                    if (dirLight != null) { dirLight.intensity = 0.75f; dirLight.color = new Color(0.78f, 0.84f, 0.90f); }
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.0022f;
                    break;
                case WeatherPreset.MonsoonRain:
                    if (dirLight != null) { dirLight.intensity = 0.55f; dirLight.color = new Color(0.62f, 0.70f, 0.80f); }
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.0040f;
                    break;
                case WeatherPreset.Night:
                    if (dirLight != null) { dirLight.intensity = 0.18f; dirLight.color = new Color(0.35f, 0.45f, 0.70f); }
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.0025f;
                    break;
            }
        }
    }
}
