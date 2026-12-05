using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IndianRailSim.Core;
using IndianRailSim.Route;
using IndianRailSim.UI;

namespace IndianRailSim.Editor
{
    /// <summary>
    /// Builds Assets/_Project/Scenes/MainMenu.unity with a cinematic Indian locomotive 3D backdrop,
    /// interactive 3D Train Selection stage, responsive dark railway-inspired UI, and registers
    /// MainMenu, Route_01_Gameplay, and Route_02_Long_10km in EditorBuildSettings.
    /// </summary>
    public static class MainMenuBuilder
    {
        public const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string Route01ScenePath = "Assets/_Project/Scenes/Route_01_Gameplay.unity";
        private const string Route02ScenePath = "Assets/_Project/Scenes/Route_02_Long_10km.unity";

        private static readonly Color BgDark = new Color(0.05f, 0.07f, 0.11f, 0.90f);
        private static readonly Color PanelDark = new Color(0.08f, 0.11f, 0.17f, 0.93f);
        private static readonly Color AccentAmber = new Color(0.95f, 0.56f, 0.12f, 1f);
        private static readonly Color ButtonBg = new Color(0.13f, 0.18f, 0.27f, 0.96f);

        [MenuItem("IndianRailSim/Stage 15/Build Main Menu Scene")]
        public static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.38f, 0.42f, 0.50f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.11f, 0.14f, 0.20f);
            RenderSettings.fogDensity = 0.002f;

            // Lighting
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.45f;
            sun.color = new Color(1.0f, 0.88f, 0.72f);
            sunGo.transform.rotation = Quaternion.Euler(28f, -38f, 0f);

            // Cinematic Background Stage (WAP-7 + Track + OHE Mast)
            BuildCinematicBackdrop();

            // Background Camera
            var bgCamGo = new GameObject("MenuBackgroundCamera");
            var bgCam = bgCamGo.AddComponent<UnityEngine.Camera>();
            bgCam.clearFlags = CameraClearFlags.SolidColor;
            bgCam.backgroundColor = new Color(0.07f, 0.09f, 0.15f);
            bgCam.nearClipPlane = 0.3f;
            bgCam.farClipPlane = 400f;
            bgCamGo.transform.position = new Vector3(-7.5f, 3.2f, 15.5f);
            bgCamGo.transform.LookAt(new Vector3(0f, 2.0f, 0f));
            bgCamGo.AddComponent<AudioListener>();

            // 3D Train Preview Stage (isolated at X=250)
            var previewAnchorGo = new GameObject("TrainPreviewStageAnchor");
            previewAnchorGo.transform.position = new Vector3(250f, 0f, 0f);
            var stageBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stageBase.name = "PreviewTurntable";
            stageBase.transform.SetParent(previewAnchorGo.transform, false);
            stageBase.transform.position = new Vector3(250f, -0.15f, 0f);
            stageBase.transform.localScale = new Vector3(32f, 0.15f, 32f);
            ApplyUnlitOrLitColor(stageBase, new Color(0.12f, 0.14f, 0.18f));

            var previewCamGo = new GameObject("TrainPreviewCamera");
            var previewCam = previewCamGo.AddComponent<UnityEngine.Camera>();
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = new Color(0.06f, 0.08f, 0.13f);
            previewCam.enabled = false;
            var previewCamCtrl = previewCamGo.AddComponent<TrainPreviewCameraController>();
            previewCamCtrl.targetAnchor = previewAnchorGo.transform;
            previewCamCtrl.ResetView();

            // EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // Session Manager
            var sessionGo = new GameObject("GameSessionManager");
            var sessionMgr = sessionGo.AddComponent<GameSessionManager>();
            LoadCatalogs(sessionMgr);
            sessionMgr.InitializeIfNeeded();

            // TrainSelectionMenu component
            var tsmGo = new GameObject("TrainSelectionMenu");
            var tsm = tsmGo.AddComponent<TrainSelectionMenu>();
            tsm.availableFormations.AddRange(sessionMgr.availableFormations);
            tsm.previewStageAnchor = previewAnchorGo.transform;

            // UI Canvas
            var canvasGo = new GameObject("MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var menuCtrl = canvasGo.AddComponent<MainMenuController>();
            menuCtrl.sessionManager = sessionMgr;
            menuCtrl.trainSelectionMenu = tsm;
            menuCtrl.previewCameraController = previewCamCtrl;
            menuCtrl.menuBackgroundCamera = bgCam;
            menuCtrl.trainPreviewCamera = previewCam;

            BuildAllMenuPanels(canvasGo.transform, menuCtrl, tsm, previewCamCtrl);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            RegisterBuildSettingsScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[MainMenuBuilder] Built {MainMenuScenePath} and registered build scenes.");
        }

        private static void BuildCinematicBackdrop()
        {
            var root = new GameObject("CinematicBackdrop");

            // Ballast & ground plane
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "StationGround";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(16f, 1f, 24f);
            ApplyUnlitOrLitColor(ground, new Color(0.11f, 0.12f, 0.13f));

            // Spawn existing WAP-7 & LHB prefabs if available
            var wap7Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Trains/WAP7_Loco.prefab");
            var lhbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Trains/LHB_AC_Coach.prefab");
            if (wap7Prefab != null)
            {
                var loco = (GameObject)PrefabUtility.InstantiatePrefab(wap7Prefab);
                loco.transform.SetParent(root.transform, false);
                loco.transform.position = new Vector3(0f, 0f, 2f);
            }
            if (lhbPrefab != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    var coach = (GameObject)PrefabUtility.InstantiatePrefab(lhbPrefab);
                    coach.transform.SetParent(root.transform, false);
                    coach.transform.position = new Vector3(0f, 0f, -19.5f - i * 24f);
                }
            }

            // Spawn existing OHE mast if available
            var mastPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/OHE/OHE_SingleMast.prefab");
            if (mastPrefab != null)
            {
                for (int i = -1; i <= 2; i++)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(mastPrefab);
                    m.transform.SetParent(root.transform, false);
                    m.transform.position = new Vector3(2.8f, 0f, i * 22f);
                }
            }

            // Warm platform glow
            var pLightGo = new GameObject("PlatformWarmLight");
            pLightGo.transform.SetParent(root.transform, false);
            pLightGo.transform.position = new Vector3(-3.5f, 4.5f, 4f);
            var pl = pLightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.range = 28f;
            pl.intensity = 4.5f;
            pl.color = new Color(1f, 0.72f, 0.35f);
        }

        private static void LoadCatalogs(GameSessionManager sessionMgr)
        {
            sessionMgr.availableFormations.Clear();
            string[] formGuids = AssetDatabase.FindAssets("t:TrainFormationConfig", new[] { "Assets/_Project/Data/Fleet/Formations" });
            foreach (string g in formGuids)
            {
                var cfg = AssetDatabase.LoadAssetAtPath<TrainFormationConfig>(AssetDatabase.GUIDToAssetPath(g));
                if (cfg != null) sessionMgr.availableFormations.Add(cfg);
            }
            sessionMgr.selectedFormation = sessionMgr.FindFormationById("FM_WAP7_LHB_Express") ?? (sessionMgr.availableFormations.Count > 0 ? sessionMgr.availableFormations[0] : null);

            sessionMgr.availableRoutes.Clear();
            string[] routeGuids = AssetDatabase.FindAssets("t:RouteConfig", new[] { "Assets/_Project/Data/Routes" });
            foreach (string g in routeGuids)
            {
                var r = AssetDatabase.LoadAssetAtPath<RouteConfig>(AssetDatabase.GUIDToAssetPath(g));
                if (r != null) sessionMgr.availableRoutes.Add(r);
            }
            sessionMgr.selectedRoute = sessionMgr.FindRouteById("ROUTE_01") ?? (sessionMgr.availableRoutes.Count > 0 ? sessionMgr.availableRoutes[0] : null);
        }

        private static void BuildAllMenuPanels(Transform canvas, MainMenuController ctrl, TrainSelectionMenu tsm, TrainPreviewCameraController previewCam)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. MAIN PANEL
            var mainPanel = CreatePanel(canvas, "MainPanel", new Vector2(0.04f, 0.06f), new Vector2(0.42f, 0.94f), BgDark);
            ctrl.mainPanel = mainPanel;

            var title = CreateText(mainPanel.transform, "TitleText", "INDIAN RAILWAY\nTRAIN SIMULATOR", 40, FontStyle.Bold, Color.white, TextAnchor.UpperLeft, font);
            SetRect(title.rectTransform, new Vector2(0.08f, 0.80f), new Vector2(0.92f, 0.96f));
            ctrl.titleBannerRect = title.rectTransform;

            var accent = CreateImage(mainPanel.transform, "AccentBar", AccentAmber);
            SetRect(accent.rectTransform, new Vector2(0.08f, 0.785f), new Vector2(0.65f, 0.793f));
            ctrl.accentBarRect = accent.rectTransform;

            string[] labels = { "Continue", "New Game", "Train Selection", "Route Selection", "Career Mode", "Free Roam", "Settings", "Credits", "Exit" };
            Button[] btns = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                float yTop = 0.74f - i * 0.073f;
                float yBot = yTop - 0.060f;
                btns[i] = CreateButton(mainPanel.transform, $"Btn_{labels[i].Replace(" ", "")}", labels[i].ToUpper(), font, ButtonBg, Color.white);
                SetRect(btns[i].GetComponent<RectTransform>(), new Vector2(0.08f, yBot), new Vector2(0.92f, yTop));
            }
            ctrl.continueButton = btns[0];
            ctrl.newGameButton = btns[1];
            ctrl.trainSelectionButton = btns[2];
            ctrl.routeSelectionButton = btns[3];
            ctrl.careerModeButton = btns[4];
            ctrl.freeRoamButton = btns[5];
            ctrl.settingsButton = btns[6];
            ctrl.creditsButton = btns[7];
            ctrl.exitButton = btns[8];

            var footerBar = CreatePanel(canvas, "SelectionSummaryBar", new Vector2(0.45f, 0.06f), new Vector2(0.96f, 0.14f), PanelDark);
            ctrl.activeSelectionSummaryText = CreateText(footerBar.transform, "SummaryText", "ACTIVE CONSIST", 20, FontStyle.Bold, AccentAmber, TextAnchor.MiddleCenter, font);
            SetRect(ctrl.activeSelectionSummaryText.rectTransform, new Vector2(0.03f, 0.1f), new Vector2(0.97f, 0.9f));

            // 2. TRAIN SELECTION PANEL
            var trainPanel = CreatePanel(canvas, "TrainSelectionPanel", new Vector2(0.03f, 0.05f), new Vector2(0.45f, 0.95f), PanelDark);
            ctrl.trainSelectionPanel = trainPanel;
            tsm.menuPanel = trainPanel;

            var tsHeader = CreateText(trainPanel.transform, "Header", "FLEET & TRAIN SELECTION", 28, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, font);
            SetRect(tsHeader.rectTransform, new Vector2(0.06f, 0.90f), new Vector2(0.94f, 0.97f));

            // 7 Category tabs
            string[] catNames = { "Electric", "Diesel", "Passenger", "Express", "Freight", "MEMU/DEMU", "Vande Bharat" };
            int[] catEnums = { 1, 2, 3, 0, 4, 5, 7 };
            for (int i = 0; i < catNames.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;
                float x0 = 0.05f + col * 0.23f;
                float y1 = 0.88f - row * 0.065f;
                var cb = CreateButton(trainPanel.transform, $"Cat_{catNames[i]}", catNames[i], font, ButtonBg, Color.white, 15);
                SetRect(cb.GetComponent<RectTransform>(), new Vector2(x0, y1 - 0.055f), new Vector2(x0 + 0.21f, y1));
                int capturedCat = catEnums[i];
                cb.onClick.AddListener(() => ctrl.SelectTrainCategory(capturedCat));
            }

            ctrl.trainNumberAndNameText = CreateText(trainPanel.transform, "TrainName", "WAP-7", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, font);
            SetRect(ctrl.trainNumberAndNameText.rectTransform, new Vector2(0.06f, 0.67f), new Vector2(0.94f, 0.74f));
            tsm.cardTrainNameText = ctrl.trainNumberAndNameText;

            ctrl.trainWeightAndTractiveText = CreateText(trainPanel.transform, "TrainSpecs", "Specs", 18, FontStyle.Normal, new Color(0.85f, 0.9f, 0.96f), TextAnchor.UpperLeft, font);
            SetRect(ctrl.trainWeightAndTractiveText.rectTransform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.66f));

            ctrl.trainFormationDetailsText = CreateText(trainPanel.transform, "FormationDetails", "Formation", 18, FontStyle.Normal, new Color(0.75f, 0.85f, 0.95f), TextAnchor.UpperLeft, font);
            SetRect(ctrl.trainFormationDetailsText.rectTransform, new Vector2(0.06f, 0.47f), new Vector2(0.94f, 0.55f));

            ctrl.trainLockStatusText = CreateText(trainPanel.transform, "LockStatus", "AVAILABLE", 18, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, font);
            SetRect(ctrl.trainLockStatusText.rectTransform, new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.46f));

            var prevBtn = CreateButton(trainPanel.transform, "BtnPrev", "< PREV", font, ButtonBg, Color.white);
            SetRect(prevBtn.GetComponent<RectTransform>(), new Vector2(0.06f, 0.30f), new Vector2(0.48f, 0.37f));
            prevBtn.onClick.AddListener(ctrl.PreviousTrain);

            var nextBtn = CreateButton(trainPanel.transform, "BtnNext", "NEXT >", font, ButtonBg, Color.white);
            SetRect(nextBtn.GetComponent<RectTransform>(), new Vector2(0.52f, 0.30f), new Vector2(0.94f, 0.37f));
            nextBtn.onClick.AddListener(ctrl.NextTrain);

            var rotBtn = CreateButton(trainPanel.transform, "BtnRotate", "ORBIT +", font, ButtonBg, Color.white, 16);
            SetRect(rotBtn.GetComponent<RectTransform>(), new Vector2(0.06f, 0.21f), new Vector2(0.34f, 0.28f));
            rotBtn.onClick.AddListener(() => previewCam.OrbitBy(25f, 0f));

            var zoomInBtn = CreateButton(trainPanel.transform, "BtnZoomIn", "ZOOM +", font, ButtonBg, Color.white, 16);
            SetRect(zoomInBtn.GetComponent<RectTransform>(), new Vector2(0.36f, 0.21f), new Vector2(0.64f, 0.28f));
            zoomInBtn.onClick.AddListener(() => previewCam.ZoomBy(-3f));

            var zoomOutBtn = CreateButton(trainPanel.transform, "BtnZoomOut", "ZOOM -", font, ButtonBg, Color.white, 16);
            SetRect(zoomOutBtn.GetComponent<RectTransform>(), new Vector2(0.66f, 0.21f), new Vector2(0.94f, 0.28f));
            zoomOutBtn.onClick.AddListener(() => previewCam.ZoomBy(3f));

            ctrl.trainLaunchButton = CreateButton(trainPanel.transform, "BtnConfirmTrain", "SELECT TRAIN", font, AccentAmber, Color.black);
            SetRect(ctrl.trainLaunchButton.GetComponent<RectTransform>(), new Vector2(0.06f, 0.11f), new Vector2(0.94f, 0.18f));

            var tsBack = CreateButton(trainPanel.transform, "BtnBack", "BACK TO MAIN MENU", font, ButtonBg, Color.white);
            SetRect(tsBack.GetComponent<RectTransform>(), new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.09f));
            tsBack.onClick.AddListener(() => ctrl.ShowScreen(MenuScreenState.Main));

            // 3. ROUTE SELECTION PANEL
            var routePanel = CreatePanel(canvas, "RouteSelectionPanel", new Vector2(0.18f, 0.12f), new Vector2(0.82f, 0.88f), PanelDark);
            ctrl.routeSelectionPanel = routePanel;
            var rHeader = CreateText(routePanel.transform, "Header", "ROUTE SELECTION", 30, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, font);
            SetRect(rHeader.rectTransform, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.96f));

            ctrl.routeSelect01Button = CreateButton(routePanel.transform, "BtnRoute01", "ROUTE 01: BENGALURU CANT. - KJM (1.85 KM)", font, ButtonBg, Color.white);
            SetRect(ctrl.routeSelect01Button.GetComponent<RectTransform>(), new Vector2(0.05f, 0.76f), new Vector2(0.48f, 0.85f));
            ctrl.routeSelect02Button = CreateButton(routePanel.transform, "BtnRoute02", "ROUTE 02: 10 KM LONG CORRIDOR (10.00 KM)", font, ButtonBg, Color.white);
            SetRect(ctrl.routeSelect02Button.GetComponent<RectTransform>(), new Vector2(0.52f, 0.76f), new Vector2(0.95f, 0.85f));

            ctrl.routeTitleText = CreateText(routePanel.transform, "RouteTitle", "Route 01", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, font);
            SetRect(ctrl.routeTitleText.rectTransform, new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.73f));
            ctrl.routeSpecsText = CreateText(routePanel.transform, "RouteSpecs", "Specs", 20, FontStyle.Normal, new Color(0.85f, 0.9f, 0.96f), TextAnchor.UpperLeft, font);
            SetRect(ctrl.routeSpecsText.rectTransform, new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.64f));
            ctrl.routeWeatherText = CreateText(routePanel.transform, "WeatherText", "Weather: ClearDay", 20, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, font);
            SetRect(ctrl.routeWeatherText.rectTransform, new Vector2(0.05f, 0.20f), new Vector2(0.50f, 0.27f));

            ctrl.routeWeatherCycleButton = CreateButton(routePanel.transform, "BtnWeather", "CYCLE WEATHER", font, ButtonBg, Color.white);
            SetRect(ctrl.routeWeatherCycleButton.GetComponent<RectTransform>(), new Vector2(0.52f, 0.20f), new Vector2(0.95f, 0.27f));
            ctrl.routeLaunchButton = CreateButton(routePanel.transform, "BtnLaunchRoute", "START ROUTE", font, AccentAmber, Color.black);
            SetRect(ctrl.routeLaunchButton.GetComponent<RectTransform>(), new Vector2(0.52f, 0.06f), new Vector2(0.95f, 0.15f));
            var rBack = CreateButton(routePanel.transform, "BtnBack", "BACK", font, ButtonBg, Color.white);
            SetRect(rBack.GetComponent<RectTransform>(), new Vector2(0.05f, 0.06f), new Vector2(0.48f, 0.15f));
            rBack.onClick.AddListener(() => ctrl.ShowScreen(MenuScreenState.Main));

            // 4. CAREER MODE PANEL
            var careerPanel = CreatePanel(canvas, "CareerModePanel", new Vector2(0.18f, 0.14f), new Vector2(0.82f, 0.86f), PanelDark);
            ctrl.careerModePanel = careerPanel;
            var cHeader = CreateText(careerPanel.transform, "Header", "INDIAN RAILWAYS CAREER MODE", 30, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, font);
            SetRect(cHeader.rectTransform, new Vector2(0.05f, 0.86f), new Vector2(0.60f, 0.95f));
            ctrl.careerPointsText = CreateText(careerPanel.transform, "CareerPoints", "CAREER POINTS: 0", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleRight, font);
            SetRect(ctrl.careerPointsText.rectTransform, new Vector2(0.62f, 0.86f), new Vector2(0.95f, 0.95f));
            ctrl.careerMissionTitleText = CreateText(careerPanel.transform, "MissionTitle", "CAREER_01", 26, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, font);
            SetRect(ctrl.careerMissionTitleText.rectTransform, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.82f));
            ctrl.careerMissionDetailsText = CreateText(careerPanel.transform, "MissionDetails", "Description", 20, FontStyle.Normal, new Color(0.85f, 0.9f, 0.96f), TextAnchor.UpperLeft, font);
            SetRect(ctrl.careerMissionDetailsText.rectTransform, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.70f));
            ctrl.careerMissionScoreText = CreateText(careerPanel.transform, "MissionScore", "UNLOCKED", 20, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, font);
            SetRect(ctrl.careerMissionScoreText.rectTransform, new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.39f));

            ctrl.careerPrevMissionButton = CreateButton(careerPanel.transform, "BtnPrevMission", "< PREV MISSION", font, ButtonBg, Color.white);
            SetRect(ctrl.careerPrevMissionButton.GetComponent<RectTransform>(), new Vector2(0.05f, 0.18f), new Vector2(0.48f, 0.27f));
            ctrl.careerNextMissionButton = CreateButton(careerPanel.transform, "BtnNextMission", "NEXT MISSION >", font, ButtonBg, Color.white);
            SetRect(ctrl.careerNextMissionButton.GetComponent<RectTransform>(), new Vector2(0.52f, 0.18f), new Vector2(0.95f, 0.27f));
            ctrl.careerStartMissionButton = CreateButton(careerPanel.transform, "BtnStartMission", "START CAREER MISSION", font, AccentAmber, Color.black);
            SetRect(ctrl.careerStartMissionButton.GetComponent<RectTransform>(), new Vector2(0.52f, 0.05f), new Vector2(0.95f, 0.14f));
            var cBack = CreateButton(careerPanel.transform, "BtnBack", "BACK", font, ButtonBg, Color.white);
            SetRect(cBack.GetComponent<RectTransform>(), new Vector2(0.05f, 0.05f), new Vector2(0.48f, 0.14f));
            cBack.onClick.AddListener(() => ctrl.ShowScreen(MenuScreenState.Main));

            // 5. FREE ROAM PANEL
            var frPanel = CreatePanel(canvas, "FreeRoamPanel", new Vector2(0.20f, 0.18f), new Vector2(0.80f, 0.82f), PanelDark);
            ctrl.freeRoamPanel = frPanel;
            var frHeader = CreateText(frPanel.transform, "Header", "FREE ROAM SANDBOX", 30, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, font);
            SetRect(frHeader.rectTransform, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.94f));
            ctrl.freeRoamSummaryText = CreateText(frPanel.transform, "Summary", "Free Roam", 21, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, font);
            SetRect(ctrl.freeRoamSummaryText.rectTransform, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.80f));

            var frTrainBtn = CreateButton(frPanel.transform, "BtnFRTrain", "CHANGE TRAIN", font, ButtonBg, Color.white);
            SetRect(frTrainBtn.GetComponent<RectTransform>(), new Vector2(0.06f, 0.20f), new Vector2(0.34f, 0.29f));
            frTrainBtn.onClick.AddListener(() => ctrl.ShowScreen(MenuScreenState.TrainSelection));
            var frRouteBtn = CreateButton(frPanel.transform, "BtnFRRoute", "CHANGE ROUTE", font, ButtonBg, Color.white);
            SetRect(frRouteBtn.GetComponent<RectTransform>(), new Vector2(0.36f, 0.20f), new Vector2(0.64f, 0.29f));
            frRouteBtn.onClick.AddListener(() => ctrl.ShowScreen(MenuScreenState.RouteSelection));
            var frWeatherBtn = CreateButton(frPanel.transform, "BtnFRWeather", "WEATHER", font, ButtonBg, Color.white);
            SetRect(frWeatherBtn.GetComponent<RectTransform>(), new Vector2(0.66f, 0.20f), new Vector2(0.94f, 0.29f));
            frWeatherBtn.onClick.AddListener(ctrl.CycleWeather);

            ctrl.freeRoamLaunchButton = CreateButton(frPanel.transform, "BtnLaunchFR", "LAUNCH FREE ROAM", font, AccentAmber, Color.black);
            SetRect(ctrl.freeRoamLaunchButton.GetComponent<RectTransform>(), new Vector2(0.52f, 0.06f), new Vector2(0.94f, 0.16f));
            var frBack = CreateButton(frPanel.transform, "BtnBack", "BACK", font, ButtonBg, Color.white);
            SetRect(frBack.GetComponent<RectTransform>(), new Vector2(0.06f, 0.06f), new Vector2(0.48f, 0.16f));
            frBack.onClick.AddListener(() => ctrl.ShowScreen(MenuScreenState.Main));

            // 6. SETTINGS PANEL
            var setPanel = CreatePanel(canvas, "SettingsPanel", new Vector2(0.24f, 0.20f), new Vector2(0.76f, 0.80f), PanelDark);
            ctrl.settingsPanel = setPanel;
            var sHeader = CreateText(setPanel.transform, "Header", "SIMULATOR SETTINGS", 30, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, font);
            SetRect(sHeader.rectTransform, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.94f));

            ctrl.volumeValueText = CreateText(setPanel.transform, "VolumeLabel", "85%", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleRight, font);
            SetRect(ctrl.volumeValueText.rectTransform, new Vector2(0.70f, 0.68f), new Vector2(0.94f, 0.78f));
            var volLabel = CreateText(setPanel.transform, "VolTitle", "Master Audio Volume", 22, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, font);
            SetRect(volLabel.rectTransform, new Vector2(0.06f, 0.68f), new Vector2(0.45f, 0.78f));

            var sliderGo = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderGo.transform.SetParent(setPanel.transform, false);
            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            SetRect(sliderGo.GetComponent<RectTransform>(), new Vector2(0.46f, 0.70f), new Vector2(0.68f, 0.76f));
            ctrl.volumeSlider = slider;

            ctrl.qualityValueText = CreateText(setPanel.transform, "QualityText", "Graphics: High", 22, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, font);
            SetRect(ctrl.qualityValueText.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.60f, 0.60f));
            ctrl.qualityCycleButton = CreateButton(setPanel.transform, "BtnQuality", "CYCLE QUALITY", font, ButtonBg, Color.white);
            SetRect(ctrl.qualityCycleButton.GetComponent<RectTransform>(), new Vector2(0.62f, 0.50f), new Vector2(0.94f, 0.60f));

            var toggleGo = DefaultControls.CreateToggle(new DefaultControls.Resources());
            toggleGo.transform.SetParent(setPanel.transform, false);
            var toggleLabel = toggleGo.GetComponentInChildren<Text>();
            if (toggleLabel != null) { toggleLabel.text = "Show Railway Operations Board (AI Traffic HUD)"; toggleLabel.color = Color.white; toggleLabel.font = font; toggleLabel.fontSize = 20; }
            SetRect(toggleGo.GetComponent<RectTransform>(), new Vector2(0.06f, 0.32f), new Vector2(0.94f, 0.42f));
            ctrl.opsBoardToggle = toggleGo.GetComponent<Toggle>();

            ctrl.settingsSaveButton = CreateButton(setPanel.transform, "BtnSaveSettings", "SAVE & APPLY", font, AccentAmber, Color.black);
            SetRect(ctrl.settingsSaveButton.GetComponent<RectTransform>(), new Vector2(0.52f, 0.08f), new Vector2(0.94f, 0.18f));
            var sBack = CreateButton(setPanel.transform, "BtnBack", "BACK", font, ButtonBg, Color.white);
            SetRect(sBack.GetComponent<RectTransform>(), new Vector2(0.06f, 0.08f), new Vector2(0.48f, 0.18f));
            sBack.onClick.AddListener(() => ctrl.ShowScreen(MenuScreenState.Main));

            // 7. CREDITS PANEL
            var credPanel = CreatePanel(canvas, "CreditsPanel", new Vector2(0.24f, 0.22f), new Vector2(0.76f, 0.78f), PanelDark);
            ctrl.creditsPanel = credPanel;
            var crHeader = CreateText(credPanel.transform, "Header", "CREDITS", 30, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, font);
            SetRect(crHeader.rectTransform, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.94f));
            var crBody = CreateText(credPanel.transform, "Body",
                "INDIAN RAILWAY TRAIN SIMULATOR\n\n" +
                "Built with Unity 6000.6.12f1 (URP)\n" +
                "Rolling Stock: WAP-7, WAP-5, WAP-4, WAG-9, WDM-3A, MEMU, DEMU, Vande Bharat & LHB Fleet\n" +
                "Systems: Broad Gauge 1676mm Splines, 25kV AC OHE, Block Signalling, AI Traffic & 10 km World Streaming",
                20, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, font);
            SetRect(crBody.rectTransform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.78f));
            var crBack = CreateButton(credPanel.transform, "BtnBack", "BACK TO MAIN MENU", font, ButtonBg, Color.white);
            SetRect(crBack.GetComponent<RectTransform>(), new Vector2(0.25f, 0.06f), new Vector2(0.75f, 0.16f));
            crBack.onClick.AddListener(() => ctrl.ShowScreen(MenuScreenState.Main));
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            go.AddComponent<CanvasGroup>();
            SetRect(img.rectTransform, anchorMin, anchorMax);
            return go;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color, TextAnchor align, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, Color bgColor, Color textColor, int fontSize = 20)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var txt = CreateText(go.transform, "Label", label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter, font);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one);
            return btn;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void ApplyUnlitOrLitColor(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return;
            var mat = new Material(shader);
            mat.color = c;
            r.sharedMaterial = mat;
        }

        public static void RegisterBuildSettingsScenes()
        {
            var list = new List<EditorBuildSettingsScene>();
            string[] required = { MainMenuScenePath, Route01ScenePath, Route02ScenePath };
            foreach (string path in required)
            {
                if (System.IO.File.Exists(path))
                    list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
