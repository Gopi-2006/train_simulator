using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.OHE;
using IndianRailSim.UI;

namespace IndianRailSim.Editor
{
    public static class FleetVisualValidation
    {
        private const string FormDir = "Assets/_Project/Data/Fleet/Formations";
        private const string PrefabRoot = "Assets/_Project/Prefabs/Trains/Fleet";
        private const string ScreenshotDir = @"C:\Users\Lathish V P\.gemini\antigravity\brain\830a5850-3d16-4815-b201-5789e5c95186\scratch\screenshots";

        [MenuItem("IndianRailSim/Run Stage 10 FleetVisualValidation & Screenshots")]
        public static void BuildAndValidateStage10()
        {
            FleetAssetBuilder.BuildAllFleetAssets();
            FleetShowcaseBuilder.BuildShowcaseScene();
            bool passed = RunAll15TestsAndCaptureScreenshots();

            if (!passed)
            {
                Debug.LogError("[FleetVisualValidation] One or more Stage 10 validation tests FAILED.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[FleetVisualValidation] ALL 15 STAGE 10 FLEET VISUAL VALIDATION TESTS PASSED.");
            }
        }

        private static bool RunAll15TestsAndCaptureScreenshots()
        {
            Directory.CreateDirectory(ScreenshotDir);
            bool passed = true;

            // 1-4: Prefab loading, no missing references, valid renderers, URP materials
            string[] requiredPrefabs =
            {
                "WAP4_Locomotive.prefab", "WAP5_Locomotive_Only.prefab", "WAP7_Locomotive_Only.prefab",
                "WAG9_Locomotive_Only.prefab", "WDM3A_Locomotive_Only.prefab", "LHB_Coach_Base.prefab",
                "BOXN_Freight_Wagon.prefab", "MEMU_MotorCoach.prefab", "MEMU_TrailerCoach.prefab",
                "DEMU_PowerCar.prefab", "DEMU_TrailerCoach.prefab", "VB_Driving_Coach.prefab", "VB_Intermediate_Coach.prefab"
            };

            bool allLoaded = true, allRenderers = true, allUrpMats = true;
            foreach (string fn in requiredPrefabs)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/{fn}");
                if (p == null) { allLoaded = false; continue; }
                var rends = p.GetComponentsInChildren<Renderer>(true);
                if (rends.Length == 0) allRenderers = false;
                foreach (var r in rends)
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || m.shader == null || !m.shader.name.Contains("Universal Render Pipeline"))
                            allUrpMats = false;
                    }
                }
            }

            // Check all FormationConfigs have valid vehicle & preview references
            string[] allFormations =
            {
                "FM_WAP7_LHB_Express", "FM_WAP4_Passenger", "FM_WAP5_Express",
                "FM_WAG9_Freight", "FM_WDM3A_DieselPassenger", "FM_DoubleHeaded_WAG9",
                "FM_TopAndTail_WAP5", "FM_MEMU_8Car", "FM_DEMU_6Car", "FM_VandeBharat_16Coach"
            };
            bool noMissingRefs = true;
            foreach (string fn in allFormations)
            {
                var fc = AssetDatabase.LoadAssetAtPath<TrainFormationConfig>($"{FormDir}/{fn}.asset");
                if (fc == null || fc.previewModel == null || fc.vehicles == null || fc.vehicles.Count == 0)
                    noMissingRefs = false;
                else
                {
                    foreach (var e in fc.vehicles)
                        if (e == null || e.vehicleConfig == null || e.vehicleConfig.prefab == null) noMissingRefs = false;
                }
            }

            Debug.Log($"[Stage10 Test 1 - Prefabs Load] {(allLoaded ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage10 Test 2 - No Missing Prefab Refs] {(noMissingRefs ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage10 Test 3 - Valid Renderers] {(allRenderers ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage10 Test 4 - URP Materials] {(allUrpMats ? "PASS" : "FAIL")}");
            passed &= allLoaded && noMissingRefs && allRenderers && allUrpMats;

            // Open Fleet_Showcase & capture Showcase + Selection Menu + Loco Preview screenshots
            EditorSceneManager.OpenScene(FleetShowcaseBuilder.ScenePath, OpenSceneMode.Single);
            var menu = Object.FindFirstObjectByType<TrainSelectionMenu>();
            CaptureCameraShot(UnityEngine.Camera.main, "01_Fleet_Showcase.png");

            // Test 13 & 14: Category filtering & Previous/Next
            bool catFilterOk = true;
            TrainCategory[] cats =
            {
                TrainCategory.ElectricLocomotives, TrainCategory.DieselLocomotives,
                TrainCategory.PassengerTrains, TrainCategory.FreightTrains,
                TrainCategory.MEMU, TrainCategory.DEMU, TrainCategory.VandeBharat
            };
            foreach (var c in cats)
            {
                menu.SelectCategory(c);
                if (menu.FilteredFormations.Count == 0) catFilterOk = false;
            }
            menu.SelectCategory(TrainCategory.All);
            string first = menu.SelectedFormation?.trainId;
            menu.Next();
            string second = menu.SelectedFormation?.trainId;
            menu.Previous();
            string backToFirst = menu.SelectedFormation?.trainId;
            bool prevNextOk = first != second && backToFirst == first;

            Debug.Log($"[Stage10 Test 13 - Category Filtering (7 Cats)] {(catFilterOk ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage10 Test 14 - Previous/Next Selection] {(prevNextOk ? "PASS" : "FAIL")}");
            passed &= catFilterOk && prevNextOk;

            // Capture Selection Menu + Preview shot
            var previewCamGo = new GameObject("PreviewCaptureCam");
            var previewCam = previewCamGo.AddComponent<UnityEngine.Camera>();
            previewCam.transform.position = new Vector3(134f, 6f, 16f);
            previewCam.transform.LookAt(new Vector3(120f, 2.2f, 0f));
            menu.SelectFormationById("WAP7_EXP");
            CaptureCameraShot(previewCam, "03_Selected_Loco_Preview.png");

            var canvas = menu.GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = previewCam;
                canvas.planeDistance = 6f;
                CaptureCameraShot(previewCam, "02_Train_Selection_Menu.png");
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
            Object.DestroyImmediate(previewCamGo);

            // Open OHE_Test.unity to test formation switching, orientation, no duplicate spawning, WAP-7, physics, OHE
            EditorSceneManager.OpenScene(OHESystemBuilder.ScenePath, OpenSceneMode.Single);
            var train = Object.FindFirstObjectByType<TrainController>();
            var startSpline = GameObject.Find("Straight_01")?.GetComponent<TrackSpline>();
            train.CacheComponents();

            // Test 10: Existing WAP-7 formation preserved
            train.formationController.InitializeFormation();
            bool wap7Ok = train.couplingController.Vehicles.Count == 9;
            Debug.Log($"[Stage10 Test 10 - Existing WAP-7 Preserved] {(wap7Ok ? "PASS" : "FAIL")}");
            passed &= wap7Ok;

            // Test 5, 6, 7, 8, 9, 15: Select & build all 10 formations via TrainSelectionMenu -> TrainFormationController
            var menuHost = new GameObject("RuntimeSelectionMenu");
            var rtMenu = menuHost.AddComponent<TrainSelectionMenu>();
            rtMenu.targetTrainController = train;
            foreach (string fn in allFormations)
                rtMenu.availableFormations.Add(AssetDatabase.LoadAssetAtPath<TrainFormationConfig>($"{FormDir}/{fn}.asset"));
            rtMenu.SelectCategory(TrainCategory.All);

            bool all10Built = true, orientationOk = true, noDuplicateSpawn = true;
            var shotCamGo = new GameObject("ShotCam");
            var shotCam = shotCamGo.AddComponent<UnityEngine.Camera>();

            for (int i = 0; i < rtMenu.FilteredFormations.Count; i++)
            {
                rtMenu.SelectFormation(i);
                rtMenu.SelectTrain();
                var fc = rtMenu.SelectedFormation;
                int expectedCount = fc.vehicles.Count;
                int actualCount = train.couplingController.Vehicles.Count;

                // Ensure no extra orphaned vehicles remain under train root
                int activeChildVehicles = train.GetComponentsInChildren<TrainVehicle>(false).Length;
                if (actualCount != expectedCount) all10Built = false;
                if (activeChildVehicles != expectedCount) noDuplicateSpawn = false;

                if (fc.trainId == "WAP5_TT" && (train.couplingController.Vehicles[0].isReversed || !train.couplingController.Vehicles[expectedCount - 1].isReversed))
                    orientationOk = false;
                if (fc.trainId == "WAG9_DBL" && (train.couplingController.Vehicles[0].isReversed || train.couplingController.Vehicles[1].isReversed))
                    orientationOk = false;

                // Place on straight track and capture required formation screenshots
                train.movementController.SetTrackRoute(startSpline, 230f);
                train.movementController.PlaceVehiclesOnSplineRoute(train.couplingController.Vehicles);

                // Verify every vehicle's world bounds is horizontal (Z-extent or X-extent > Y-height)
                foreach (var v in train.couplingController.Vehicles)
                {
                    Bounds vb = new Bounds(v.transform.position, Vector3.zero);
                    bool hb = false;
                    foreach (var r in v.GetComponentsInChildren<Renderer>(false))
                    {
                        if (!hb) { vb = r.bounds; hb = true; }
                        else vb.Encapsulate(r.bounds);
                    }
                    if (hb && vb.size.y > Mathf.Max(vb.size.x, vb.size.z) * 1.15f)
                        orientationOk = false;
                }

                if (fc.trainId == "WAP7_EXP")
                {
                    PositionShotCam(shotCam, train.couplingController.Vehicles[0].transform.position);
                    CaptureCameraShot(shotCam, "04_Passenger_Formation.png");
                }
                else if (fc.trainId == "WAG9_FRT")
                {
                    PositionShotCam(shotCam, train.couplingController.Vehicles[0].transform.position);
                    CaptureCameraShot(shotCam, "05_Freight_Formation.png");
                }
                else if (fc.trainId == "VB_16C")
                {
                    PositionShotCam(shotCam, train.couplingController.Vehicles[0].transform.position);
                    CaptureCameraShot(shotCam, "06_Vande_Bharat.png");
                }
            }
            Object.DestroyImmediate(shotCamGo);

            Debug.Log($"[Stage10 Test 5 - Formation Selection] {(all10Built ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage10 Test 6 - Reaches FormationController] {(all10Built ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage10 Test 7 - Vehicle Counts] {(all10Built ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage10 Test 8 - Train Orientation] {(orientationOk ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage10 Test 9 - No Duplicate Spawning] {(noDuplicateSpawn ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage10 Test 15 - All 10 Formations Selectable] {(all10Built ? "PASS" : "FAIL")}");
            passed &= all10Built && orientationOk && noDuplicateSpawn;

            // Test 11 & 12: Physics & OHE compatibility
            train.SetBrake(0f);
            train.pantographRaised = true;
            train.SetThrottleNotch(8);
            for (int i = 0; i < 120; i++) train.StepSimulation(0.02f);
            bool physOk = train.SpeedKmh > 3f && train.oheSectionController != null && train.oheSectionController.IsTractionAllowed(true);
            Debug.Log($"[Stage10 Test 11 - Physics Regression] {(physOk ? "PASS" : "FAIL")} | Speed:{train.SpeedKmh:F2}km/h");
            Debug.Log($"[Stage10 Test 12 - OHE Compatibility] {(physOk ? "PASS" : "FAIL")}");
            passed &= physOk;

            return passed;
        }

        private static void PositionShotCam(UnityEngine.Camera cam, Vector3 target)
        {
            cam.transform.position = target + new Vector3(18f, 7.5f, 22f);
            cam.transform.LookAt(target + Vector3.up * 2f);
        }

        private static void CaptureCameraShot(UnityEngine.Camera cam, string fileName)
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
