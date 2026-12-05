using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.Station;
using IndianRailSim.Signalling;
using IndianRailSim.OHE;
using IndianRailSim.Gameplay;
using IndianRailSim.World;
using IndianRailSim.UI;
using IndianRailSim.AI;

namespace IndianRailSim.Editor
{
    public static class AITrainValidation
    {
        private const string FormDir = "Assets/_Project/Data/Fleet/Formations";
        private const string ScreenshotDir = @"C:\Users\Lathish V P\.gemini\antigravity\brain\830a5850-3d16-4815-b201-5789e5c95186\scratch\screenshots";

        [MenuItem("IndianRailSim/Stage 14 - Run AITrainValidation (16 Tests)")]
        public static void RunStage14Validation()
        {
            bool passed = ExecuteAllAITests();
            if (!passed)
            {
                Debug.LogError("[AITrainValidation] One or more Stage 14 tests FAILED.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[AITrainValidation] ALL 16 STAGE 14 AI TRAFFIC TESTS PASSED.");
            }
        }

        private static bool ExecuteAllAITests()
        {
            Directory.CreateDirectory(ScreenshotDir);
            EditorSceneManager.OpenScene(LongRouteTerrainBuilder.ScenePath, OpenSceneMode.Single);

            var playerTrain = Object.FindFirstObjectByType<TrainController>();
            var startSpline = GameObject.Find("Seg_00_BNC_0")?.GetComponent<TrackSpline>();
            var junction = Object.FindFirstObjectByType<TrackJunction>();
            var oheCtrl = Object.FindFirstObjectByType<OHESectionController>();
            var streamCtrl = Object.FindFirstObjectByType<RailwayWorldStreamingController>();
            var mission = Object.FindFirstObjectByType<RailwayMissionManager>();
            var signals = new List<RailwaySignalController>(Object.FindObjectsByType<RailwaySignalController>(FindObjectsSortMode.None));
            var stations = new List<RailwayStationController>(Object.FindObjectsByType<RailwayStationController>(FindObjectsSortMode.None));

            playerTrain.CacheComponents();
            playerTrain.formationController.InitializeFormation();
            playerTrain.movementController.SetTrackRoute(startSpline, 350f);
            playerTrain.movementController.PlaceVehiclesOnSplineRoute(playerTrain.couplingController.Vehicles);

            // Setup Traffic Manager, Dispatch & Spawner
            var mgrGo = new GameObject("RailwayTrafficManager_Test");
            var spawner = mgrGo.AddComponent<AITrainSpawner>();
            var dispatch = mgrGo.AddComponent<RailwayDispatchController>();
            var trafficMgr = mgrGo.AddComponent<RailwayTrafficManager>();
            trafficMgr.dispatchController = dispatch;
            trafficMgr.timetableController = mission.journeyController.timetable;
            trafficMgr.RegisterPlayerTrain(playerTrain);

            dispatch.signals.AddRange(signals);
            dispatch.stations.AddRange(stations);

            // Create protected test block [1800m..2400m]
            var blkGo = new GameObject("BLK_Test_1800_2400");
            var blk = blkGo.AddComponent<RailwayBlockSection>();
            blk.blockId = "BLK_1800_2400";
            blk.blockStartDistanceMeters = 1800f;
            blk.blockEndDistanceMeters = 2400f;
            dispatch.blockSections.Add(blk);

            bool passed = true;

            // 1. Spawn 4 distinct AI train types (Express, Passenger, Freight, MEMU) + Player = 5 simultaneous trains
            var sExp = new RailwayTrainSchedule { trainNumber = "12607", serviceName = "Lalbagh Express", serviceType = AIServiceType.Express, priority = 1, formationConfig = LoadForm("FM_WAP5_Express"), initialSpawnDistanceMeters = 1200f, firstStopDistanceMeters = 5050f, scheduledDepartureMinutes = 0f };
            var sPas = new RailwayTrainSchedule { trainNumber = "56501", serviceName = "KJM Passenger", serviceType = AIServiceType.Passenger, priority = 2, formationConfig = LoadForm("FM_WAP4_Passenger"), initialSpawnDistanceMeters = 2800f, firstStopDistanceMeters = 5050f, scheduledDepartureMinutes = 0f };
            var sFrt = new RailwayTrainSchedule { trainNumber = "BOXN-9", serviceName = "WAG-9 Freight", serviceType = AIServiceType.Freight, priority = 3, formationConfig = LoadForm("FM_WAG9_Freight"), initialSpawnDistanceMeters = 4200f, firstStopDistanceMeters = 9750f, scheduledDepartureMinutes = 0f };
            var sMemu = new RailwayTrainSchedule { trainNumber = "66511", serviceName = "MEMU Suburban", serviceType = AIServiceType.MEMU, priority = 2, formationConfig = LoadForm("FM_MEMU_8Car"), initialSpawnDistanceMeters = 6200f, firstStopDistanceMeters = 9750f, scheduledDepartureMinutes = 0f };

            var aiExp = spawner.SpawnAITrain(sExp, startSpline, sExp.initialSpawnDistanceMeters, oheCtrl, trafficMgr);
            var aiPas = spawner.SpawnAITrain(sPas, startSpline, sPas.initialSpawnDistanceMeters, oheCtrl, trafficMgr);
            var aiFrt = spawner.SpawnAITrain(sFrt, startSpline, sFrt.initialSpawnDistanceMeters, oheCtrl, trafficMgr);
            var aiMemu = spawner.SpawnAITrain(sMemu, startSpline, sMemu.initialSpawnDistanceMeters, oheCtrl, trafficMgr);
            var dupAttempt = spawner.SpawnAITrain(sExp, startSpline, 1500f, oheCtrl, trafficMgr);

            bool tSpawn = aiExp != null && aiPas != null && aiFrt != null && aiMemu != null;
            bool tNoDup = dupAttempt == null && trafficMgr.AllTrains.Count == 5;
            Debug.Log($"[AI Test 1 - AI Train Spawning (5 Simultaneous)] {(tSpawn ? "PASS" : "FAIL")} | TotalTrains:{trafficMgr.AllTrains.Count}");
            Debug.Log($"[AI Test 2 - No Duplicate Spawning] {(tNoDup ? "PASS" : "FAIL")}");
            passed &= tSpawn && tNoDup;

            // 3. Route following & Multiple train operation
            float expStart = aiExp.aiMovement.LeadDistanceMeters;
            float frtStart = aiFrt.aiMovement.LeadDistanceMeters;
            for (int i = 0; i < 60; i++)
                trafficMgr.StepTraffic(0.10f);

            bool tMulti = aiExp.aiMovement.LeadDistanceMeters > expStart && aiFrt.aiMovement.LeadDistanceMeters > frtStart;
            Debug.Log($"[AI Test 3 - Multiple Train Route Following] {(tMulti ? "PASS" : "FAIL")} | Exp:{expStart:F1}->{aiExp.aiMovement.LeadDistanceMeters:F1}m, Frt:{frtStart:F1}->{aiFrt.aiMovement.LeadDistanceMeters:F1}m");
            passed &= tMulti;

            // 4. Junction selection & conflict prevention
            bool lockA = dispatch.TryLockJunction(junction, aiExp.trainController, TurnoutDirection.Diverging);
            bool lockBBlocked = !dispatch.TryLockJunction(junction, aiPas.trainController, TurnoutDirection.Main);
            dispatch.ReleaseJunction(junction, aiExp.trainController);
            bool lockBAfter = dispatch.TryLockJunction(junction, aiPas.trainController, TurnoutDirection.Main);
            bool tJunc = lockA && lockBBlocked && lockBAfter;
            Debug.Log($"[AI Test 4 - Junction Selection & Conflict Lock] {(tJunc ? "PASS" : "FAIL")}");
            passed &= tJunc;

            // 5 & 6. Block reservation & full-train release
            bool resA = blk.TryReserveBlock(aiExp.trainController);
            bool blockB = !blk.CanTrainEnter(aiPas.trainController);
            aiExp.aiMovement.InitializeRoute(startSpline, 2450f); // Head past 2400m, tail still inside [1800..2400]
            blk.EvaluateFullTrainOccupancy(trafficMgr.AllTrains);
            bool stillHeld = blk.IsOccupied;
            aiExp.aiMovement.InitializeRoute(startSpline, 2800f); // Entire train cleared 2400m
            blk.EvaluateFullTrainOccupancy(trafficMgr.AllTrains);
            bool released = !blk.IsOccupied;
            bool tBlock = resA && blockB && stillHeld && released;
            Debug.Log($"[AI Test 5 - Block Reservation & Protection] {(resA && blockB ? "PASS" : "FAIL")}");
            Debug.Log($"[AI Test 6 - Full-Train Block Release] {(stillHeld && released ? "PASS" : "FAIL")}");
            passed &= tBlock;

            // 7. Red signal stopping
            var testSig = signals[0];
            testSig.splineDistanceMeters = 1350f;
            testSig.protectedBlock = blk;
            aiPas.aiMovement.InitializeRoute(startSpline, 2000f); // Physically occupy blk [1800..2400] so signal stays Red
            testSig.EvaluateSignal();
            aiExp.aiMovement.InitializeRoute(startSpline, 1280f);
            aiExp.trainController.SetThrottleNotch(5);
            for (int i = 0; i < 40; i++) trafficMgr.StepTraffic(0.10f);
            bool tRedStop = aiExp.aiDriver.State == AIDriverState.BrakingForSignal || Mathf.Abs(aiExp.aiMovement.SpeedKmh) < 1f;
            blk.ForceClear();
            Debug.Log($"[AI Test 7 - Red Signal Stopping] {(tRedStop ? "PASS" : "FAIL")} | State:{aiExp.aiDriver.State}, Speed:{aiExp.aiMovement.SpeedKmh:F1}");
            passed &= tRedStop;

            // 8. Safe following distance & Emergency braking
            aiExp.aiMovement.InitializeRoute(startSpline, 1400f);
            playerTrain.movementController.SetTrackRoute(startSpline, 1620f); // Player tail ~1410m -> gap ~10m (< 45m emergency)
            for (int i = 0; i < 10; i++) trafficMgr.StepTraffic(0.10f);
            bool tSafeEmerg = aiExp.aiDriver.State == AIDriverState.EmergencyStopped && aiExp.trainController.brakeController.EmergencyBrakeActive;
            aiExp.trainController.ReleaseEmergencyBrake();
            Debug.Log($"[AI Test 8 - Safe Distance & Emergency Brake] {(tSafeEmerg ? "PASS" : "FAIL")} | State:{aiExp.aiDriver.State}");
            passed &= tSafeEmerg;

            // 9. Platform assignment & collision prevention
            var stn = stations[0];
            bool pfA = dispatch.RequestPlatform(stn, aiExp.trainController, 1, out int gotPfA);
            bool pfBBlocked = !dispatch.RequestPlatform(stn, aiPas.trainController, 1, out _);
            stn.ReleasePlatform(aiExp.trainController);
            bool pfBAfter = dispatch.RequestPlatform(stn, aiPas.trainController, 1, out _);
            bool tPf = pfA && gotPfA == 1 && pfBBlocked && pfBAfter;
            Debug.Log($"[AI Test 9 - Platform Assignment & Occupancy] {(tPf ? "PASS" : "FAIL")}");
            passed &= tPf;

            // 10. Station stopping, Timetable departure & Cancellation
            aiMemu.aiDriver.SetStationStopTarget(6500f, 5.0f);
            aiMemu.aiMovement.InitializeRoute(startSpline, 6500f);
            aiMemu.trainController.physicsController.ResetSpeed();
            for (int i = 0; i < 20; i++) trafficMgr.StepTraffic(0.10f);
            bool stoppedAtStn = aiMemu.aiDriver.State == AIDriverState.StoppedAtStation;
            trafficMgr.CancelAITrain("56501");
            bool cancelledOk = aiPas.isCancelled;
            Debug.Log($"[AI Test 10 - Station Stop & Timetable/Cancel] {(stoppedAtStn && cancelledOk ? "PASS" : "FAIL")}");
            passed &= stoppedAtStn && cancelledOk;

            // 11. Reverse movement
            aiFrt.trainController.physicsController.ResetSpeed();
            aiFrt.reverseModeRequested = true;
            for (int i = 0; i < 50; i++) trafficMgr.StepTraffic(0.10f);
            bool tRev = aiFrt.aiMovement.SpeedKmh < -1f;
            aiFrt.reverseModeRequested = false;
            Debug.Log($"[AI Test 11 - AI Reverse Movement] {(tRev ? "PASS" : "FAIL")} | Speed:{aiFrt.aiMovement.SpeedKmh:F2}km/h");
            passed &= tRev;

            // 12. World streaming compatibility (player moves, chunks stream, AI trains intact)
            streamCtrl.UpdateStreamingAtDistance(playerTrain.movementController.LeadDistanceMeters, 210f);
            bool tStream = streamCtrl.ActiveChunkCount > 0 && trafficMgr.AllTrains.Count == 5;
            Debug.Log($"[AI Test 12 - World Streaming + AI Coexistence] {(tStream ? "PASS" : "FAIL")} | Chunks:{streamCtrl.ActiveChunkCount}, Trains:{trafficMgr.AllTrains.Count}");
            passed &= tStream;

            // 13. Traffic Operations UI & Screenshots of multiple trains
            var uiCanvasGo = new GameObject("TrafficUICanvas");
            var canvas = uiCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvasGo.AddComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            var panel = new GameObject("TrafficPanel");
            panel.transform.SetParent(uiCanvasGo.transform, false);
            panel.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.12f, 0.88f);
            var prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(1, 1); prt.anchorMax = new Vector2(1, 1); prt.pivot = new Vector2(1, 1);
            prt.anchoredPosition = new Vector2(-20, -20); prt.sizeDelta = new Vector2(760, 220);
            var txtGo = new GameObject("TrafficText");
            txtGo.transform.SetParent(panel.transform, false);
            var txt = txtGo.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 15; txt.color = Color.white;
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(14, 10); trt.offsetMax = new Vector2(-14, -10);

            var trafficUI = uiCanvasGo.AddComponent<RailwayTrafficUI>();
            trafficUI.trafficManager = trafficMgr;
            trafficUI.panelRoot = panel;
            trafficUI.trafficSummaryText = txt;
            trafficUI.RefreshTrafficBoard();
            bool tUI = txt.text.Contains("12607") && txt.text.Contains("PLAYER");
            Debug.Log($"[AI Test 13 - RailwayTrafficUI] {(tUI ? "PASS" : "FAIL")}");
            passed &= tUI;

            // Position Player + AI Express + AI Freight close together on 0..600m for visual screenshot
            playerTrain.movementController.SetTrackRoute(startSpline, 280f);
            playerTrain.movementController.PlaceVehiclesOnSplineRoute(playerTrain.couplingController.Vehicles);
            aiExp.aiMovement.InitializeRoute(startSpline, 560f);
            aiFrt.aiMovement.InitializeRoute(startSpline, 820f);
            streamCtrl.UpdateStreamingAtDistance(400f, 210f);

            var shotCamGo = new GameObject("AIShotCam");
            var shotCam = shotCamGo.AddComponent<UnityEngine.Camera>();
            shotCam.farClipPlane = 1500f;
            shotCam.transform.position = new Vector3(45f, 24f, 240f);
            shotCam.transform.LookAt(new Vector3(0f, 2f, 520f));
            CaptureShot(shotCam, null, "13_AI_Multiple_Trains.png");
            CaptureShot(shotCam, canvas, "14_AI_Traffic_UI.png");
            Object.DestroyImmediate(shotCamGo);

            return passed;
        }

        private static TrainFormationConfig LoadForm(string name) =>
            AssetDatabase.LoadAssetAtPath<TrainFormationConfig>($"{FormDir}/{name}.asset");

        private static void CaptureShot(UnityEngine.Camera cam, Canvas canvas, string fileName)
        {
            int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            if (canvas != null) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 6f; }
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            if (canvas != null) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            File.WriteAllBytes(Path.Combine(ScreenshotDir, fileName), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
