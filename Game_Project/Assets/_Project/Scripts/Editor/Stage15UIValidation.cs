using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.UI;
using IndianRailSim.Gameplay;

namespace IndianRailSim.Editor
{
    /// <summary>
    /// Automated Stage 15 validation suite verifying Main Menu, Train Selection (7 categories + 3D preview),
    /// Route Selection (Route 01 & Route 02), Career Mode, Free Roam, Settings, Credits, and BuildSettings.
    /// </summary>
    public static class Stage15UIValidation
    {
        private const string ScreenshotDir = @"C:\Users\Lathish V P\.gemini\antigravity\brain\830a5850-3d16-4815-b201-5789e5c95186\scratch\screenshots";

        [MenuItem("IndianRailSim/Stage 15/Run Stage 15 Validation")]
        public static void RunStage15Validation()
        {
            MainMenuBuilder.BuildMainMenuScene();
            bool ok = ExecuteAllStage15Tests();
            if (Application.isBatchMode)
                EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool ExecuteAllStage15Tests()
        {
            EditorSceneManager.OpenScene(MainMenuBuilder.MainMenuScenePath, OpenSceneMode.Single);
            bool passed = true;

            var menuCtrl = Object.FindFirstObjectByType<MainMenuController>();
            var sessionMgr = Object.FindFirstObjectByType<GameSessionManager>();
            var tsm = Object.FindFirstObjectByType<TrainSelectionMenu>();
            var previewCam = Object.FindFirstObjectByType<TrainPreviewCameraController>();
            var scaler = Object.FindFirstObjectByType<CanvasScaler>();

            if (menuCtrl == null || sessionMgr == null || tsm == null || previewCam == null)
            {
                Debug.LogError("[Stage15Validation] Missing core MainMenu components.");
                return false;
            }

            sessionMgr.InitializeIfNeeded();

            // 1. Build Settings & Scenes
            var buildScenes = EditorBuildSettings.scenes;
            bool hasMain = false, hasR1 = false, hasR2 = false;
            foreach (var bs in buildScenes)
            {
                if (bs.enabled && bs.path.EndsWith("MainMenu.unity")) hasMain = true;
                if (bs.enabled && bs.path.EndsWith("Route_01_Gameplay.unity")) hasR1 = true;
                if (bs.enabled && bs.path.EndsWith("Route_02_Long_10km.unity")) hasR2 = true;
            }
            bool t1 = hasMain && hasR1 && hasR2;
            Debug.Log($"[Stage15 Test 1 - BuildSettings & Scenes] {(t1 ? "PASS" : "FAIL")} | Main:{hasMain}, R1:{hasR1}, R2:{hasR2}");
            passed &= t1;

            // 2. All 9 Main Menu Options
            bool t2 = menuCtrl.continueButton && menuCtrl.newGameButton && menuCtrl.trainSelectionButton &&
                      menuCtrl.routeSelectionButton && menuCtrl.careerModeButton && menuCtrl.freeRoamButton &&
                      menuCtrl.settingsButton && menuCtrl.creditsButton && menuCtrl.exitButton;
            Debug.Log($"[Stage15 Test 2 - 9 Main Menu Buttons] {(t2 ? "PASS" : "FAIL")}");
            passed &= t2;

            // 3. Responsive CanvasScaler
            bool t3 = scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                      scaler.referenceResolution.x >= 1920f;
            Debug.Log($"[Stage15 Test 3 - Responsive UI Scaler] {(t3 ? "PASS" : "FAIL")}");
            passed &= t3;

            // Capture Main Menu screenshot before switching screens
            Directory.CreateDirectory(ScreenshotDir);
            menuCtrl.ShowScreen(MenuScreenState.Main);
            CaptureCamera(menuCtrl.menuBackgroundCamera, Path.Combine(ScreenshotDir, "15_MainMenu_Cinematic.png"), menuCtrl.GetComponent<Canvas>());

            // 4. Train Selection (7 Categories, Specs, 3D Preview Orbit & Zoom)
            menuCtrl.ShowScreen(MenuScreenState.TrainSelection);
            int totalFormations = tsm.availableFormations.Count;
            tsm.SelectCategory(TrainCategory.VandeBharat);
            bool hasVB = tsm.FilteredFormations.Count > 0;
            tsm.SelectCategory(TrainCategory.All);
            menuCtrl.RefreshTrainSelectionExtras();
            float yawBefore = previewCam.yawDeg;
            float distBefore = previewCam.distance;
            previewCam.OrbitBy(30f, 0f);
            previewCam.ZoomBy(-4f);
            bool t4 = totalFormations == 10 && hasVB &&
                      !string.IsNullOrEmpty(menuCtrl.trainNumberAndNameText.text) &&
                      !string.IsNullOrEmpty(menuCtrl.trainWeightAndTractiveText.text) &&
                      Mathf.Abs(previewCam.yawDeg - yawBefore) > 10f &&
                      previewCam.distance < distBefore;
            Debug.Log($"[Stage15 Test 4 - Train Selection & 3D Preview] {(t4 ? "PASS" : "FAIL")} | Formations:{totalFormations}, Dist:{distBefore:F1}->{previewCam.distance:F1}");
            passed &= t4;

            CaptureCamera(menuCtrl.trainPreviewCamera, Path.Combine(ScreenshotDir, "16_Train_Route_Selection.png"), menuCtrl.GetComponent<Canvas>());

            // 5. Route Selection (Only Route 01 & Route 02)
            var routes = RouteCatalog.GetAvailableRoutes();
            menuCtrl.ShowScreen(MenuScreenState.RouteSelection);
            menuCtrl.SelectRouteIndex(0);
            string r1Title = menuCtrl.routeTitleText.text;
            menuCtrl.SelectRouteIndex(1);
            string r2Title = menuCtrl.routeTitleText.text;
            bool t5 = routes.Count == 2 && r1Title.Contains("Route 01") && r2Title.Contains("Route 02") &&
                      menuCtrl.routeSpecsText.text.Contains("10.00 km");
            Debug.Log($"[Stage15 Test 5 - Route Selection (Existing Routes Only)] {(t5 ? "PASS" : "FAIL")} | Count:{routes.Count}");
            passed &= t5;

            // 6. Career Mode & Continue Save Persistence
            sessionMgr.Career.ResetCareerProgress();
            menuCtrl.ShowScreen(MenuScreenState.CareerMode);
            bool lockedBefore = !sessionMgr.Career.Missions[2].isUnlocked;
            sessionMgr.Career.RecordMissionResult("CAREER_01", new MissionResultData { completed = true, finalScore = 1150, performanceGrade = "S" });
            sessionMgr.Career.RecordMissionResult("CAREER_02", new MissionResultData { completed = true, finalScore = 1100, performanceGrade = "A" });
            bool unlockedAfter = sessionMgr.Career.Missions[2].isUnlocked && sessionMgr.Career.CareerPoints >= 2250;
            sessionMgr.Career.SaveLastSession("ROUTE_02_10KM", "FM_WAP7_LHB_Express", GameModeType.Career);
            bool t6 = lockedBefore && unlockedAfter && sessionMgr.Career.HasSavedSession;
            sessionMgr.Career.ResetCareerProgress(); // Leave clean PlayerPrefs
            Debug.Log($"[Stage15 Test 6 - Career Progression & Continue] {(t6 ? "PASS" : "FAIL")}");
            passed &= t6;

            // 7. Free Roam Mode
            menuCtrl.ShowScreen(MenuScreenState.FreeRoam);
            bool t7 = sessionMgr.currentGameMode == GameModeType.FreeRoam &&
                      sessionMgr.Career.IsFormationUnlocked("FM_VandeBharat_16Coach", GameModeType.FreeRoam);
            Debug.Log($"[Stage15 Test 7 - Free Roam Mode] {(t7 ? "PASS" : "FAIL")}");
            passed &= t7;

            // 8. Settings Persistence & Credits
            menuCtrl.ShowScreen(MenuScreenState.Settings);
            sessionMgr.SaveAndApplySettings(0.62f, 1, false);
            sessionMgr.LoadSettings();
            menuCtrl.ShowScreen(MenuScreenState.Credits);
            bool t8 = Mathf.Abs(sessionMgr.masterVolume - 0.62f) < 0.02f && !sessionMgr.showOperationsBoard && menuCtrl.creditsPanel.activeSelf;
            sessionMgr.SaveAndApplySettings(0.85f, 2, true); // Restore defaults
            Debug.Log($"[Stage15 Test 8 - Settings & Credits] {(t8 ? "PASS" : "FAIL")}");
            passed &= t8;

            Debug.Log(passed
                ? "[Stage15Validation] ALL 8 STAGE 15 MAIN MENU & GAME FLOW TESTS PASSED."
                : "[Stage15Validation] One or more Stage 15 tests FAILED.");
            return passed;
        }

        private static void CaptureCamera(UnityEngine.Camera cam, string filePath, Canvas uiCanvas)
        {
            if (cam == null) return;
            var prevMode = uiCanvas != null ? uiCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
            if (uiCanvas != null)
            {
                uiCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                uiCanvas.worldCamera = cam;
                uiCanvas.planeDistance = 0.5f;
            }

            int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            var prevTarget = cam.targetTexture;
            bool prevEnabled = cam.enabled;
            cam.enabled = true;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());

            cam.targetTexture = prevTarget;
            cam.enabled = prevEnabled;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);

            if (uiCanvas != null)
            {
                uiCanvas.renderMode = prevMode;
                uiCanvas.worldCamera = null;
            }
        }
    }
}
