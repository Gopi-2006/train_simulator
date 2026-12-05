using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.UI;
using IndianRailSim.Station;
using IndianRailSim.Signalling;
using IndianRailSim.Route;
using IndianRailSim.Gameplay;

namespace IndianRailSim.Editor
{
    public static class RouteGameplayValidation
    {
        private const string ScreenshotDir = @"C:\Users\Lathish V P\.gemini\antigravity\brain\830a5850-3d16-4815-b201-5789e5c95186\scratch\screenshots";

        [MenuItem("IndianRailSim/Build Route_01 & Run 18 Validation Tests")]
        public static void BuildAndValidateRoute()
        {
            Route01Builder.BuildRoute01SceneAndAsset();
            bool passed = RunRouteTests();

            if (!passed)
            {
                Debug.LogError("[RouteGameplayValidation] One or more Stage 11 tests FAILED.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[RouteGameplayValidation] ALL 14 STAGE 11 ROUTE/MISSION TESTS PASSED.");
            }
        }

        private static bool RunRouteTests()
        {
            Directory.CreateDirectory(ScreenshotDir);
            EditorSceneManager.OpenScene(Route01Builder.ScenePath, OpenSceneMode.Single);

            var routeCfg = AssetDatabase.LoadAssetAtPath<RouteConfig>(Route01Builder.RouteAssetPath);
            var mission = Object.FindFirstObjectByType<RailwayMissionManager>();
            var train = Object.FindFirstObjectByType<TrainController>();
            var hud = Object.FindFirstObjectByType<TrainHUDController>();
            var junction = Object.FindFirstObjectByType<TrackJunction>();

            bool passed = true;

            // 1. Route configuration loads
            bool t1 = routeCfg != null && routeCfg.stationStops.Count == 3 && routeCfg.totalLengthMeters > 1700f;
            Debug.Log($"[Route Test 1 - RouteConfig Load] {(t1 ? "PASS" : "FAIL")} | Length:{routeCfg?.totalLengthMeters:F1}m");
            passed &= t1;

            // 2. TrackSpline connections valid
            mission.StartMission(routeCfg);
            bool t2 = train.movementController.RouteSplines.Count >= 70 && train.movementController.TotalRouteLength > 1700f;
            Debug.Log($"[Route Test 2 - Connected TrackSplines] {(t2 ? "PASS" : "FAIL")} | Splines:{train.movementController.RouteSplines.Count}, RouteLen:{train.movementController.TotalRouteLength:F1}m");
            passed &= t2;

            // 3, 4, 5. Starting, Destination, Intermediate stations exist
            bool t3 = GameObject.Find("Station_BNC_Start") != null;
            bool t4 = GameObject.Find("Station_KJM_Destination") != null;
            bool t5 = GameObject.Find("Station_BYPL_Intermediate") != null;
            Debug.Log($"[Route Test 3 - Starting Station] {(t3 ? "PASS" : "FAIL")}");
            Debug.Log($"[Route Test 4 - Destination Station] {(t4 ? "PASS" : "FAIL")}");
            Debug.Log($"[Route Test 5 - Intermediate Station] {(t5 ? "PASS" : "FAIL")}");
            passed &= t3 && t4 && t5;

            // 6. Train spawns correctly at starting station
            bool t6 = Mathf.Abs(train.movementController.LeadDistanceMeters - 240f) < 1f && train.couplingController.Vehicles.Count == 9;
            Debug.Log($"[Route Test 6 - Train Spawn] {(t6 ? "PASS" : "FAIL")} | LeadDist:{train.movementController.LeadDistanceMeters:F1}m");
            passed &= t6;

            // 7. Train follows connected tracks
            train.SetBrake(0f);
            train.SetReverser(ReverserState.Forward);
            train.SetThrottleNotch(8);
            for (int i = 0; i < 150; i++)
            {
                train.StepSimulation(0.02f);
                mission.StepMission(0.02f);
            }
            bool t7 = train.SpeedKmh > 5f && train.movementController.LeadDistanceMeters > 242f;
            Debug.Log($"[Route Test 7 - Train Follows Track] {(t7 ? "PASS" : "FAIL")} | Speed:{train.SpeedKmh:F2}km/h, Dist:{train.movementController.LeadDistanceMeters:F1}m");
            passed &= t7;

            // 8. Junction traversal works
            train.movementController.SetJunctionRoute(junction, TurnoutDirection.Diverging);
            bool divOk = ((System.Collections.Generic.List<TrackSpline>)train.movementController.RouteSplines).Contains(junction.divergingBranch);
            train.movementController.SetJunctionRoute(junction, TurnoutDirection.Main);
            bool mainOk = ((System.Collections.Generic.List<TrackSpline>)train.movementController.RouteSplines).Contains(junction.mainBranch);
            bool t8 = divOk && mainOk;
            Debug.Log($"[Route Test 8 - Junction Traversal] {(t8 ? "PASS" : "FAIL")}");
            passed &= t8;

            // 9. Signal information reaches HUD + capture HUD screenshot
            hud.RefreshHUD();
            bool t9 = hud.signalAspectText != null && hud.signalAspectText.text.Contains("SIG");
            Debug.Log($"[Route Test 9 - Signal to HUD] {(t9 ? "PASS" : "FAIL")} | Text:{hud.signalAspectText?.text}");
            passed &= t9;
            CaptureHUDShot(hud.GetComponent<Canvas>(), "07_Route01_HUD.png");

            // 10. Speed restrictions detected
            float bncLim = routeCfg.GetSpeedLimitAtDistance(300f, 130f);
            float kjmLim = routeCfg.GetSpeedLimitAtDistance(1700f, 130f);
            bool t10 = bncLim == 80f && kjmLim == 65f;
            Debug.Log($"[Route Test 10 - Speed Restrictions] {(t10 ? "PASS" : "FAIL")} | BNC:{bncLim}, KJM:{kjmLim}");
            passed &= t10;

            // 11 & 12 & 13 & 14: Station stop validation, Timetable update, Mission progress, Mission completion
            train.physicsController.ResetSpeed();
            train.SetThrottleNotch(0);
            train.SetBrake(1f);

            // Stop at Intermediate Station BYPL (1350m)
            train.movementController.SetTrackRoute(mission.startingSpline, 1350f);
            train.movementController.PlaceVehiclesOnSplineRoute(train.couplingController.Vehicles);
            for (int i = 0; i < 250; i++)
            {
                train.StepSimulation(0.02f);
                mission.StepMission(0.02f);
                if (mission.journeyController.progressTracker.CurrentStopIndex == 2) break;
            }
            bool byplValidated = mission.journeyController.progressTracker.CurrentStopIndex == 2;
            bool timetableUpdated = mission.journeyController.timetable.ElapsedSimMinutes > 0f &&
                                    mission.journeyController.timetable.Entries[1].actualArrivalMin > 0f;
            bool progressUpdated = mission.journeyController.progressTracker.Progress01 > 0.65f;

            // Stop at Destination Station KJM (1760m)
            train.movementController.SetTrackRoute(mission.startingSpline, 1760f);
            train.movementController.PlaceVehiclesOnSplineRoute(train.couplingController.Vehicles);
            for (int i = 0; i < 250; i++)
            {
                train.StepSimulation(0.02f);
                mission.StepMission(0.02f);
                if (mission.journeyController.State == JourneyState.Completed) break;
            }
            bool missionCompleted = mission.journeyController.State == JourneyState.Completed &&
                                    mission.journeyController.LastResult.finalScore > 0;
            hud.RefreshHUD();
            CaptureHUDShot(hud.GetComponent<Canvas>(), "08_Route01_MissionComplete.png");

            Debug.Log($"[Route Test 11 - Station Stop Validation] {(byplValidated ? "PASS" : "FAIL")}");
            Debug.Log($"[Route Test 12 - Timetable Updates] {(timetableUpdated ? "PASS" : "FAIL")} | SimMin:{mission.journeyController.timetable.ElapsedSimMinutes:F3}");
            Debug.Log($"[Route Test 13 - Mission Progress] {(progressUpdated ? "PASS" : "FAIL")} | Progress:{mission.journeyController.progressTracker.Progress01:P0}");
            Debug.Log($"[Route Test 14 - Mission Completion & Score] {(missionCompleted ? "PASS" : "FAIL")} | Score:{mission.journeyController.LastResult.finalScore}, Grade:{mission.journeyController.LastResult.performanceGrade}");
            passed &= byplValidated && timetableUpdated && progressUpdated && missionCompleted;

            return passed;
        }

        private static void CaptureHUDShot(Canvas canvas, string fileName)
        {
            var cam = UnityEngine.Camera.main;
            if (cam == null || canvas == null) return;
            int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 6f;

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            File.WriteAllBytes(Path.Combine(ScreenshotDir, fileName), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
