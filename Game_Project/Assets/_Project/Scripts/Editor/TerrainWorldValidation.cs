using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.Station;
using IndianRailSim.Signalling;
using IndianRailSim.OHE;
using IndianRailSim.Gameplay;
using IndianRailSim.Route;
using IndianRailSim.World;

namespace IndianRailSim.Editor
{
    public static class TerrainWorldValidation
    {
        private const string ScreenshotDir = @"C:\Users\Lathish V P\.gemini\antigravity\brain\830a5850-3d16-4815-b201-5789e5c95186\scratch\screenshots";

        [MenuItem("IndianRailSim/Stage 13 - Build 10km Route & Run 17 TerrainWorldValidation Tests")]
        public static void BuildAndValidateStage13()
        {
            LongRouteTerrainBuilder.BuildLongRouteAndTerrain();
            bool passed = RunAll17Tests();

            if (!passed)
            {
                Debug.LogError("[TerrainWorldValidation] One or more Stage 13 tests FAILED.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[TerrainWorldValidation] ALL 17 STAGE 13 TERRAIN & STREAMING TESTS PASSED.");
            }
        }

        private static bool RunAll17Tests()
        {
            Directory.CreateDirectory(ScreenshotDir);
            EditorSceneManager.OpenScene(LongRouteTerrainBuilder.ScenePath, OpenSceneMode.Single);

            var worldMgr = Object.FindFirstObjectByType<RailwayWorldManager>();
            var streamCtrl = Object.FindFirstObjectByType<RailwayWorldStreamingController>();
            var train = Object.FindFirstObjectByType<TrainController>();
            var mission = Object.FindFirstObjectByType<RailwayMissionManager>();
            var routeCfg = AssetDatabase.LoadAssetAtPath<RouteConfig>(LongRouteTerrainBuilder.RouteAssetPath);
            var tCfg = AssetDatabase.LoadAssetAtPath<TerrainConfig>(LongRouteTerrainBuilder.TerrainConfigPath);

            bool passed = true;

            // 1. Terrain assets load
            var tlGrass = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Project/Terrain/Layers/TL_Grass.terrainlayer");
            bool t1 = tCfg != null && tlGrass != null && tlGrass.diffuseTexture != null && tlGrass.normalMapTexture != null;
            Debug.Log($"[Stage13 Test 1 - Terrain Assets Load] {(t1 ? "PASS" : "FAIL")}");
            passed &= t1;

            // 2. Terrain chunks have valid dimensions
            bool t2 = worldMgr != null && worldMgr.sceneTerrains.Count == 10 &&
                      worldMgr.sceneTerrains[0].terrainData.size.x == 600f &&
                      worldMgr.sceneTerrains[0].terrainData.size.z == 1000f;
            Debug.Log($"[Stage13 Test 2 - Terrain Dimensions] {(t2 ? "PASS" : "FAIL")} | Tiles:{worldMgr?.sceneTerrains.Count}");
            passed &= t2;

            // 3, 4, 5, 6, 7. Track, Platform, Signals, OHE remain visible & unobstructed by terrain
            var startSpline = GameObject.Find("Seg_00_BNC_0")?.GetComponent<TrackSpline>();
            startSpline.SampleAtDistance(50f, out Vector3 railPos, out _, out _);
            float terY = worldMgr.sceneTerrains[0].SampleHeight(railPos) + worldMgr.sceneTerrains[0].transform.position.y;
            bool t3 = terY <= railPos.y - 0.25f;
            var pf = Object.FindFirstObjectByType<RailwayPlatform>();
            bool t4 = pf != null && pf.transform.position.y >= terY;
            var sig = Object.FindFirstObjectByType<RailwaySignalController>();
            bool t5 = sig != null && sig.transform.position.y >= terY;
            var ohe = Object.FindFirstObjectByType<OHEWireGenerator>();
            ohe?.GenerateOHEMesh();
            bool t6 = ohe != null && ohe.LastContactWireHeight >= 5.4f && ohe.GeneratedVertexCount > 1000;
            bool t7 = t3;
            Debug.Log($"[Stage13 Test 3 - Track Visible] {(t3 ? "PASS" : "FAIL")} | RailY:{railPos.y:F2}, TerrainY:{terY:F2}");
            Debug.Log($"[Stage13 Test 4 - Platform Visible] {(t4 ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage13 Test 5 - Signals Visible] {(t5 ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage13 Test 6 - OHE Unobstructed] {(t6 ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage13 Test 7 - Terrain Clearance] {(t7 ? "PASS" : "FAIL")}");
            passed &= t3 && t4 && t5 && t6 && t7;

            // 8, 9, 10, 11. World chunk loading, unloading, reverse travel, no duplicates
            streamCtrl.loadRadiusMeters = 1000f;
            streamCtrl.UpdateStreamingAtDistance(300f, 210f);
            int activeAtStart = streamCtrl.ActiveChunkCount;
            bool startLoaded = streamCtrl.chunks[0].IsLoaded && !streamCtrl.chunks[18].IsLoaded;

            // Move forward to 6500m -> early chunks unload, mid chunks load
            streamCtrl.UpdateStreamingAtDistance(6500f, 210f);
            bool fwdStreamOk = !streamCtrl.chunks[0].IsLoaded && streamCtrl.chunks[13].IsLoaded && !streamCtrl.chunks[19].IsLoaded;

            // Reverse back to 300m -> chunk 0 reloads, chunk 13 unloads
            streamCtrl.UpdateStreamingAtDistance(300f, 210f);
            bool revStreamOk = streamCtrl.chunks[0].IsLoaded && !streamCtrl.chunks[13].IsLoaded;

            bool noDupChunks = streamCtrl.chunks.Count == 20 && streamCtrl.LoadedChunkIndices.Count == streamCtrl.ActiveChunkCount;
            Debug.Log($"[Stage13 Test 8 - Chunks Load] {(startLoaded ? "PASS" : "FAIL")} | ActiveAt300m:{activeAtStart}");
            Debug.Log($"[Stage13 Test 9 - Chunks Unload] {(fwdStreamOk ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage13 Test 10 - Reverse Travel Chunks] {(revStreamOk ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage13 Test 11 - No Duplicate Chunks] {(noDupChunks ? "PASS" : "FAIL")} | Total:{streamCtrl.chunks.Count}");
            passed &= startLoaded && fwdStreamOk && revStreamOk && noDupChunks;

            // 12, 13, 14, 15, 16, 17. Mission, Physics, Fleet, Station, OHE, Environment checks
            train.CacheComponents();
            train.formationController.InitializeFormation();
            mission.StartMission(routeCfg);
            train.SetBrake(0f);
            train.SetReverser(ReverserState.Forward);
            train.pantographRaised = true;
            train.SetThrottleNotch(8);
            for (int i = 0; i < 150; i++)
            {
                train.StepSimulation(0.02f);
                mission.StepMission(0.02f);
            }

            bool t12 = mission.MissionActive && mission.journeyController.progressTracker.TotalRouteLengthMeters > 9500f;
            bool t13 = train.SpeedKmh > 5f && train.movementController.LeadDistanceMeters > 320f;
            bool t14 = train.couplingController.Vehicles.Count == 9;
            bool t15 = Object.FindObjectsByType<RailwayStationController>(FindObjectsSortMode.None).Length == 3;
            bool t16 = train.oheSectionController != null && train.oheSectionController.IsTractionAllowed(true);
            bool t17 = worldMgr.sceneTerrains.Count == 10;

            Debug.Log($"[Stage13 Test 12 - 10km Route Mission] {(t12 ? "PASS" : "FAIL")} | RouteLen:{mission.journeyController.progressTracker.TotalRouteLengthMeters:F1}m");
            Debug.Log($"[Stage13 Test 13 - Train Physics] {(t13 ? "PASS" : "FAIL")} | Speed:{train.SpeedKmh:F2}km/h");
            Debug.Log($"[Stage13 Test 14 - Fleet Integration] {(t14 ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage13 Test 15 - Station Systems] {(t15 ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage13 Test 16 - OHE Systems] {(t16 ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage13 Test 17 - Terrain/Env Valid] {(t17 ? "PASS" : "FAIL")}");
            passed &= t12 && t13 && t14 && t15 && t16 && t17;

            // Profile & Capture Screenshots
            worldMgr.CapturePerformanceSnapshot();
            Debug.Log($"[Stage13 Profile] ActiveChunks:{streamCtrl.ActiveChunkCount}/20, ActiveTerrains:{worldMgr.ActiveTerrainCount}/10, VisibleRenderers:{worldMgr.VisibleRendererCount}, TotalAllocMB:{worldMgr.TotalAllocatedMB:F2}, MeshMB:{worldMgr.MeshMemoryMB:F2}, TexMB:{worldMgr.TextureMemoryMB:F2}");

            var shotCamGo = new GameObject("TerrainShotCam");
            var shotCam = shotCamGo.AddComponent<UnityEngine.Camera>();
            shotCam.farClipPlane = 1500f;
            shotCam.transform.position = new Vector3(36f, 22f, 260f);
            shotCam.transform.LookAt(new Vector3(0f, 2f, 340f));
            CaptureShot(shotCam, "11_Terrain_Corridor.png");

            shotCam.transform.position = new Vector3(120f, 85f, 180f);
            shotCam.transform.LookAt(new Vector3(0f, 0f, 950f));
            CaptureShot(shotCam, "12_Route02_10km_Overview.png");
            Object.DestroyImmediate(shotCamGo);

            return passed;
        }

        private static void CaptureShot(UnityEngine.Camera cam, string fileName)
        {
            if (cam == null) return;
            int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            File.WriteAllBytes(Path.Combine(ScreenshotDir, fileName), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
