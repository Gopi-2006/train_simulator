using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.Core;

namespace IndianRailSim.UI
{
    public enum MenuScreenState
    {
        Main = 0,
        TrainSelection = 1,
        RouteSelection = 2,
        CareerMode = 3,
        FreeRoam = 4,
        Settings = 5,
        Credits = 6
    }

    /// <summary>
    /// Complete Stage 15 Main Menu controller managing animated panel transitions,
    /// all 9 primary menu options, Train Selection (with 3D preview zoom/orbit),
    /// Route Selection (Route 01 & Route 02), Career Mode, Free Roam, Settings, and Credits.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Core References")]
        public GameSessionManager sessionManager;
        public TrainSelectionMenu trainSelectionMenu;
        public TrainPreviewCameraController previewCameraController;
        public UnityEngine.Camera menuBackgroundCamera;
        public UnityEngine.Camera trainPreviewCamera;

        [Header("Animated Title & Panels")]
        public RectTransform titleBannerRect;
        public RectTransform accentBarRect;
        public GameObject mainPanel;
        public GameObject trainSelectionPanel;
        public GameObject routeSelectionPanel;
        public GameObject careerModePanel;
        public GameObject freeRoamPanel;
        public GameObject settingsPanel;
        public GameObject creditsPanel;

        [Header("Main Menu Buttons (9 Options)")]
        public Button continueButton;
        public Button newGameButton;
        public Button trainSelectionButton;
        public Button routeSelectionButton;
        public Button careerModeButton;
        public Button freeRoamButton;
        public Button settingsButton;
        public Button creditsButton;
        public Button exitButton;
        public Text activeSelectionSummaryText;

        [Header("Train Selection Extra Details")]
        public Text trainNumberAndNameText;
        public Text trainWeightAndTractiveText;
        public Text trainFormationDetailsText;
        public Text trainLockStatusText;
        public Button trainLaunchButton;

        [Header("Route Selection UI")]
        public Text routeTitleText;
        public Text routeSpecsText;
        public Text routeWeatherText;
        public Button routeSelect01Button;
        public Button routeSelect02Button;
        public Button routeWeatherCycleButton;
        public Button routeLaunchButton;

        [Header("Career Mode UI")]
        public Text careerPointsText;
        public Text careerMissionTitleText;
        public Text careerMissionDetailsText;
        public Text careerMissionScoreText;
        public Button careerPrevMissionButton;
        public Button careerNextMissionButton;
        public Button careerStartMissionButton;

        [Header("Free Roam UI")]
        public Text freeRoamSummaryText;
        public Button freeRoamLaunchButton;

        [Header("Settings UI")]
        public Slider volumeSlider;
        public Text volumeValueText;
        public Text qualityValueText;
        public Button qualityCycleButton;
        public Toggle opsBoardToggle;
        public Button settingsSaveButton;

        public MenuScreenState CurrentScreen { get; private set; } = MenuScreenState.Main;
        public int SelectedRouteCardIndex { get; private set; }
        public int SelectedCareerMissionIndex { get; private set; }

        private List<RouteMetadataCard> _routes;
        private Vector3 _bgCamStartPos;
        private Quaternion _bgCamStartRot;
        private CanvasGroup _activeCanvasGroup;

        private void Awake()
        {
            sessionManager = GameSessionManager.EnsureInstance();
            _routes = RouteCatalog.GetAvailableRoutes();
            if (menuBackgroundCamera != null)
            {
                _bgCamStartPos = menuBackgroundCamera.transform.position;
                _bgCamStartRot = menuBackgroundCamera.transform.rotation;
            }
        }

        private void Start()
        {
            WireButtons();
            RefreshMainMenuState();
            ShowScreen(MenuScreenState.Main);
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (menuBackgroundCamera != null && menuBackgroundCamera.enabled)
            {
                menuBackgroundCamera.transform.position = _bgCamStartPos + new Vector3(Mathf.Sin(t * 0.25f) * 0.35f, Mathf.Cos(t * 0.18f) * 0.12f, 0f);
                menuBackgroundCamera.transform.rotation = _bgCamStartRot * Quaternion.Euler(Mathf.Sin(t * 0.15f) * 0.6f, Mathf.Cos(t * 0.12f) * 0.9f, 0f);
            }
            if (accentBarRect != null)
            {
                float s = 0.96f + 0.04f * Mathf.Sin(t * 2.2f);
                accentBarRect.localScale = new Vector3(s, 1f, 1f);
            }
            if (_activeCanvasGroup != null && _activeCanvasGroup.alpha < 1f)
            {
                _activeCanvasGroup.alpha = Mathf.MoveTowards(_activeCanvasGroup.alpha, 1f, Time.unscaledDeltaTime * 4f);
            }
        }

        private void WireButtons()
        {
            if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
            if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGameClicked);
            if (trainSelectionButton != null) trainSelectionButton.onClick.AddListener(() => ShowScreen(MenuScreenState.TrainSelection));
            if (routeSelectionButton != null) routeSelectionButton.onClick.AddListener(() => ShowScreen(MenuScreenState.RouteSelection));
            if (careerModeButton != null) careerModeButton.onClick.AddListener(() => ShowScreen(MenuScreenState.CareerMode));
            if (freeRoamButton != null) freeRoamButton.onClick.AddListener(() => ShowScreen(MenuScreenState.FreeRoam));
            if (settingsButton != null) settingsButton.onClick.AddListener(() => ShowScreen(MenuScreenState.Settings));
            if (creditsButton != null) creditsButton.onClick.AddListener(() => ShowScreen(MenuScreenState.Credits));
            if (exitButton != null) exitButton.onClick.AddListener(OnExitClicked);

            if (routeSelect01Button != null) routeSelect01Button.onClick.AddListener(() => SelectRouteIndex(0));
            if (routeSelect02Button != null) routeSelect02Button.onClick.AddListener(() => SelectRouteIndex(1));
            if (routeWeatherCycleButton != null) routeWeatherCycleButton.onClick.AddListener(CycleWeather);
            if (routeLaunchButton != null) routeLaunchButton.onClick.AddListener(LaunchCurrentMode);

            if (careerPrevMissionButton != null) careerPrevMissionButton.onClick.AddListener(() => StepCareerMission(-1));
            if (careerNextMissionButton != null) careerNextMissionButton.onClick.AddListener(() => StepCareerMission(1));
            if (careerStartMissionButton != null) careerStartMissionButton.onClick.AddListener(StartSelectedCareerMission);

            if (freeRoamLaunchButton != null) freeRoamLaunchButton.onClick.AddListener(LaunchFreeRoam);

            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(v => { if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(v * 100f)}%"; });
            if (qualityCycleButton != null) qualityCycleButton.onClick.AddListener(CycleQuality);
            if (settingsSaveButton != null) settingsSaveButton.onClick.AddListener(SaveSettingsFromUI);
            if (trainLaunchButton != null) trainLaunchButton.onClick.AddListener(ConfirmTrainSelectionAndReturn);
        }

        public void ShowScreen(MenuScreenState screen)
        {
            if (sessionManager == null) sessionManager = GameSessionManager.EnsureInstance();
            CurrentScreen = screen;
            SetPanelActive(mainPanel, screen == MenuScreenState.Main);
            SetPanelActive(trainSelectionPanel, screen == MenuScreenState.TrainSelection);
            SetPanelActive(routeSelectionPanel, screen == MenuScreenState.RouteSelection);
            SetPanelActive(careerModePanel, screen == MenuScreenState.CareerMode);
            SetPanelActive(freeRoamPanel, screen == MenuScreenState.FreeRoam);
            SetPanelActive(settingsPanel, screen == MenuScreenState.Settings);
            SetPanelActive(creditsPanel, screen == MenuScreenState.Credits);

            bool inTrainPreview = screen == MenuScreenState.TrainSelection;
            if (menuBackgroundCamera != null) menuBackgroundCamera.enabled = !inTrainPreview;
            if (trainPreviewCamera != null) trainPreviewCamera.enabled = inTrainPreview;

            if (inTrainPreview && trainSelectionMenu != null)
            {
                trainSelectionMenu.OpenMenu();
                RefreshTrainSelectionExtras();
            }
            else if (screen == MenuScreenState.RouteSelection)
            {
                SelectRouteIndex(SelectedRouteCardIndex);
            }
            else if (screen == MenuScreenState.CareerMode)
            {
                RefreshCareerUI();
            }
            else if (screen == MenuScreenState.FreeRoam)
            {
                sessionManager.currentGameMode = GameModeType.FreeRoam;
                RefreshFreeRoamUI();
            }
            else if (screen == MenuScreenState.Settings)
            {
                RefreshSettingsUI();
            }
            else if (screen == MenuScreenState.Main)
            {
                RefreshMainMenuState();
            }
        }

        private void SetPanelActive(GameObject panel, bool active)
        {
            if (panel == null) return;
            panel.SetActive(active);
            if (active)
            {
                var cg = panel.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = Application.isPlaying ? 0.15f : 1f;
                    _activeCanvasGroup = cg;
                }
            }
        }

        public void RefreshMainMenuState()
        {
            if (sessionManager == null) sessionManager = GameSessionManager.EnsureInstance();
            sessionManager.InitializeIfNeeded();
            if (continueButton != null)
                continueButton.interactable = sessionManager.Career.HasSavedSession;

            if (activeSelectionSummaryText != null)
            {
                string formName = sessionManager.selectedFormation != null ? sessionManager.selectedFormation.formationName : "WAP-7 + 8 LHB Express";
                string routeName = _routes != null && SelectedRouteCardIndex < _routes.Count ? _routes[SelectedRouteCardIndex].displayTitle : "Route 01";
                activeSelectionSummaryText.text = $"ACTIVE CONSIST: {formName}  |  ROUTE: {routeName}  |  MODE: {sessionManager.currentGameMode.ToString().ToUpper()}";
            }
        }

        public void OnContinueClicked()
        {
            if (sessionManager.Career.HasSavedSession)
                sessionManager.LaunchContinueSession();
            else
                OnNewGameClicked();
        }

        public void OnNewGameClicked()
        {
            sessionManager.currentGameMode = GameModeType.Career;
            ShowScreen(MenuScreenState.CareerMode);
        }

        public void SelectTrainCategory(int categoryIndex)
        {
            if (trainSelectionMenu == null) return;
            trainSelectionMenu.SelectCategory((TrainCategory)categoryIndex);
            RefreshTrainSelectionExtras();
        }

        public void NextTrain()
        {
            if (trainSelectionMenu == null) return;
            trainSelectionMenu.Next();
            RefreshTrainSelectionExtras();
        }

        public void PreviousTrain()
        {
            if (trainSelectionMenu == null) return;
            trainSelectionMenu.Previous();
            RefreshTrainSelectionExtras();
        }

        public void RefreshTrainSelectionExtras()
        {
            if (trainSelectionMenu == null) return;
            var f = trainSelectionMenu.SelectedFormation;
            if (f == null) return;

            var card = TrainSelectionMenu.BuildCardData(f);
            bool unlocked = sessionManager.Career.IsFormationUnlocked(f.name, sessionManager.currentGameMode);
            string trainNum = GetDisplayTrainNumber(f.name);

            if (trainNumberAndNameText != null)
                trainNumberAndNameText.text = $"[{trainNum}] {card.trainName}";
            if (trainWeightAndTractiveText != null)
                trainWeightAndTractiveText.text = $"Loco: {card.powerType} | Power: {card.powerOutputKw:F0} kW | Max: {card.maxSpeedKmh:F0} km/h | Weight: {card.totalWeightTons:F0} t";
            if (trainFormationDetailsText != null)
                trainFormationDetailsText.text = $"Formation: {card.trainType} | Coaches/Cars: {card.coachCount} | 3D Model: {(card.dedicated3DModelAvailable ? "Dedicated" : "Modular")}";
            if (trainLockStatusText != null)
                trainLockStatusText.text = unlocked ? "STATUS: AVAILABLE" : "STATUS: LOCKED (Earn Career Points or play Free Roam)";
            if (trainLaunchButton != null)
                trainLaunchButton.interactable = unlocked;
        }

        public void ConfirmTrainSelectionAndReturn()
        {
            if (trainSelectionMenu != null && trainSelectionMenu.SelectedFormation != null)
            {
                sessionManager.selectedFormation = trainSelectionMenu.SelectedFormation;
            }
            ShowScreen(MenuScreenState.Main);
        }

        public void SelectRouteIndex(int idx)
        {
            if (sessionManager == null) sessionManager = GameSessionManager.EnsureInstance();
            if (_routes == null) _routes = RouteCatalog.GetAvailableRoutes();
            if (_routes == null || _routes.Count == 0) return;
            SelectedRouteCardIndex = Mathf.Clamp(idx, 0, _routes.Count - 1);
            var card = _routes[SelectedRouteCardIndex];
            sessionManager.SelectRouteCard(card);

            if (routeTitleText != null) routeTitleText.text = card.displayTitle;
            if (routeSpecsText != null)
            {
                routeSpecsText.text =
                    $"Length: {card.lengthKm:F2} km\n" +
                    $"Stations: {card.stationsSummary}\n" +
                    $"Track: {card.trackConditions}\n" +
                    $"Difficulty: {card.difficulty}  |  Est. Journey: {card.estimatedJourneyTime}\n" +
                    $"Available Trains: {card.availableTrainTypes}";
            }
            if (routeWeatherText != null)
                routeWeatherText.text = $"Weather: {sessionManager.currentWeather}";
        }

        public void CycleWeather()
        {
            int next = ((int)sessionManager.currentWeather + 1) % 4;
            sessionManager.currentWeather = (WeatherPreset)next;
            if (routeWeatherText != null)
                routeWeatherText.text = $"Weather: {sessionManager.currentWeather}";
            RefreshFreeRoamUI();
        }

        public void StepCareerMission(int delta)
        {
            var missions = sessionManager.Career.Missions;
            if (missions.Count == 0) return;
            SelectedCareerMissionIndex = (SelectedCareerMissionIndex + delta + missions.Count) % missions.Count;
            RefreshCareerUI();
        }

        public void RefreshCareerUI()
        {
            var missions = sessionManager.Career.Missions;
            if (missions.Count == 0) return;
            var m = missions[SelectedCareerMissionIndex];

            if (careerPointsText != null)
                careerPointsText.text = $"CAREER POINTS: {sessionManager.Career.CareerPoints}";
            if (careerMissionTitleText != null)
                careerMissionTitleText.text = $"{m.missionId}: {m.title}";
            if (careerMissionDetailsText != null)
                careerMissionDetailsText.text = $"{m.description}\nRoute: {m.routeId} | Consist: {m.formationId} | Weather: {m.weather} | Difficulty: {m.difficulty}";
            if (careerMissionScoreText != null)
                careerMissionScoreText.text = m.isUnlocked
                    ? (m.completed ? $"COMPLETED | Best Score: {m.bestScore} ({m.bestGrade})" : $"UNLOCKED | Target Score: {m.targetScore}")
                    : $"LOCKED | Complete previous Career Mission to unlock";
            if (careerStartMissionButton != null)
                careerStartMissionButton.interactable = m.isUnlocked;
        }

        public void StartSelectedCareerMission()
        {
            var missions = sessionManager.Career.Missions;
            if (SelectedCareerMissionIndex >= 0 && SelectedCareerMissionIndex < missions.Count)
                sessionManager.LaunchCareerMission(missions[SelectedCareerMissionIndex]);
        }

        public void RefreshFreeRoamUI()
        {
            if (_routes == null) _routes = RouteCatalog.GetAvailableRoutes();
            if (freeRoamSummaryText == null || _routes == null) return;
            var card = _routes[Mathf.Clamp(SelectedRouteCardIndex, 0, _routes.Count - 1)];
            string formName = sessionManager.selectedFormation != null ? sessionManager.selectedFormation.formationName : "WAP-7 + 8 LHB Express";
            freeRoamSummaryText.text =
                $"FREE ROAM SANDBOX (All Formations Unlocked | No Failure Penalties)\n\n" +
                $"Train Consist: {formName}\n" +
                $"Route: {card.displayTitle} ({card.lengthKm:F2} km)\n" +
                $"Weather: {sessionManager.currentWeather}";
        }

        public void LaunchFreeRoam()
        {
            sessionManager.currentGameMode = GameModeType.FreeRoam;
            if (_routes != null && _routes.Count > 0)
                sessionManager.SelectRouteCard(_routes[Mathf.Clamp(SelectedRouteCardIndex, 0, _routes.Count - 1)]);
            sessionManager.LaunchSelectedGameplay();
        }

        public void LaunchCurrentMode()
        {
            sessionManager.LaunchSelectedGameplay();
        }

        public void RefreshSettingsUI()
        {
            if (volumeSlider != null) volumeSlider.value = sessionManager.masterVolume;
            if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(sessionManager.masterVolume * 100f)}%";
            if (qualityValueText != null && QualitySettings.names.Length > 0)
                qualityValueText.text = $"Graphics: {QualitySettings.names[Mathf.Clamp(sessionManager.qualityLevel, 0, QualitySettings.names.Length - 1)]}";
            if (opsBoardToggle != null) opsBoardToggle.isOn = sessionManager.showOperationsBoard;
        }

        public void CycleQuality()
        {
            if (QualitySettings.names == null || QualitySettings.names.Length == 0) return;
            sessionManager.qualityLevel = (sessionManager.qualityLevel + 1) % QualitySettings.names.Length;
            RefreshSettingsUI();
        }

        public void SaveSettingsFromUI()
        {
            float vol = volumeSlider != null ? volumeSlider.value : sessionManager.masterVolume;
            bool ops = opsBoardToggle != null ? opsBoardToggle.isOn : sessionManager.showOperationsBoard;
            sessionManager.SaveAndApplySettings(vol, sessionManager.qualityLevel, ops);
            RefreshSettingsUI();
        }

        public void OnExitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static string GetDisplayTrainNumber(string assetName)
        {
            if (string.IsNullOrEmpty(assetName)) return "12000";
            if (assetName.Contains("WAP7")) return "12028";
            if (assetName.Contains("WAP5")) return "12607";
            if (assetName.Contains("WAP4")) return "56501";
            if (assetName.Contains("WAG9")) return "BOXN-9";
            if (assetName.Contains("WDM3A")) return "16525";
            if (assetName.Contains("MEMU")) return "66511";
            if (assetName.Contains("DEMU")) return "76505";
            if (assetName.Contains("VandeBharat")) return "20661";
            return "12600";
        }
    }
}
