using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.OHE;
using IndianRailSim.Signalling;
using IndianRailSim.UI;

namespace IndianRailSim.Editor
{
    public static class FleetValidation
    {
        private const string FormDir = "Assets/_Project/Data/Fleet/Formations";

        [MenuItem("IndianRailSim/Build Fleet & Run 14 Validation Tests")]
        public static void BuildAndValidateFleet()
        {
            FleetAssetBuilder.BuildAllFleetAssets();
            bool passed = RunAll14FleetTests();

            if (!passed)
            {
                Debug.LogError("[FleetValidation] One or more fleet validation tests FAILED.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[FleetValidation] ALL 14 FLEET VALIDATION TESTS PASSED.");
            }
        }

        private static bool RunAll14FleetTests()
        {
            EditorSceneManager.OpenScene(OHESystemBuilder.ScenePath, OpenSceneMode.Single);

            var existingWap7 = Object.FindFirstObjectByType<TrainController>();
            var secCtrl = Object.FindFirstObjectByType<OHESectionController>();
            var startSpline = GameObject.Find("Main_Straight_01")?.GetComponent<TrackSpline>()
                              ?? GameObject.Find("Straight_01")?.GetComponent<TrackSpline>();

            bool passed = true;

            // 1. WAP-7 existing formation preserved
            existingWap7.CacheComponents();
            existingWap7.formationController.InitializeFormation();
            bool f1 = existingWap7.couplingController.Vehicles.Count == 9 &&
                      existingWap7.couplingController.RequiresElectrification;
            Debug.Log($"[Fleet Test 1 - WAP-7 Existing Formation] {(f1 ? "PASS" : "FAIL")} | Vehicles:{existingWap7.couplingController.Vehicles.Count}");
            passed &= f1;

            // Helper to spawn a formation cleanly in test harness
            TrainController SpawnAndTestConfig(string assetName)
            {
                var cfg = AssetDatabase.LoadAssetAtPath<TrainFormationConfig>($"{FormDir}/{assetName}.asset");
                if (cfg == null) return null;

                var go = new GameObject($"Test_{assetName}");
                go.AddComponent<TrainPhysicsController>();
                var mv = go.AddComponent<TrainMovementController>();
                go.AddComponent<TrainBrakeController>();
                go.AddComponent<TrainWheelController>();
                go.AddComponent<TrainCouplingController>();
                var fm = go.AddComponent<TrainFormationController>();
                go.AddComponent<TrainDoorController>();
                var tc = go.AddComponent<TrainController>();
                tc.formationConfig = cfg;
                tc.CacheComponents();
                fm.BuildFromFormationConfig(cfg, go.transform);
                mv.SetTrackRoute(startSpline, 220f);
                mv.PlaceVehiclesOnSplineRoute(tc.couplingController.Vehicles);
                return tc;
            }

            // 2. WAP-4 configuration
            var wap4 = SpawnAndTestConfig("FM_WAP4_Passenger");
            bool f2 = wap4 != null && wap4.couplingController.TotalPowerKw == 3730f && wap4.couplingController.RequiresElectrification;
            Debug.Log($"[Fleet Test 2 - WAP-4 Config] {(f2 ? "PASS" : "FAIL")} | Power:{wap4?.couplingController.TotalPowerKw}kW");
            passed &= f2;

            // 3. WAP-5 configuration
            var wap5 = SpawnAndTestConfig("FM_WAP5_Express");
            bool f3 = wap5 != null && wap5.couplingController.MaxAllowedSpeedKmh == 160f && wap5.couplingController.TotalMaxTractiveEffortKn == 258f;
            Debug.Log($"[Fleet Test 3 - WAP-5 Config] {(f3 ? "PASS" : "FAIL")} | MaxSpeed:{wap5?.couplingController.MaxAllowedSpeedKmh}km/h");
            passed &= f3;

            // 4. WAG-9 configuration
            var wag9 = SpawnAndTestConfig("FM_WAG9_Freight");
            bool f4 = wag9 != null && wag9.couplingController.TotalMaxTractiveEffortKn == 460f && wag9.couplingController.MaxAllowedSpeedKmh == 100f;
            Debug.Log($"[Fleet Test 4 - WAG-9 Config] {(f4 ? "PASS" : "FAIL")} | TE:{wag9?.couplingController.TotalMaxTractiveEffortKn}kN");
            passed &= f4;

            // 5. WDM-3A diesel configuration
            var wdm3a = SpawnAndTestConfig("FM_WDM3A_DieselPassenger");
            bool f5 = wdm3a != null && !wdm3a.couplingController.RequiresElectrification && wdm3a.couplingController.TotalPowerKw == 2310f;
            Debug.Log($"[Fleet Test 5 - WDM-3A Diesel Config] {(f5 ? "PASS" : "FAIL")} | RequiresElec:{wdm3a?.couplingController.RequiresElectrification}, Power:{wdm3a?.couplingController.TotalPowerKw}kW");
            passed &= f5;

            // 6. Double-headed formation (2 x WAG-9 = 9000 kW, 920 kN)
            var dbl = SpawnAndTestConfig("FM_DoubleHeaded_WAG9");
            bool f6 = dbl != null && dbl.couplingController.TotalPowerKw == 9000f && dbl.couplingController.TotalMaxTractiveEffortKn == 920f;
            Debug.Log($"[Fleet Test 6 - Double-Headed WAG-9] {(f6 ? "PASS" : "FAIL")} | Power:{dbl?.couplingController.TotalPowerKw}kW, TE:{dbl?.couplingController.TotalMaxTractiveEffortKn}kN");
            passed &= f6;

            // 7. Top-and-tail formation (front normal, rear reversed)
            var tt = SpawnAndTestConfig("FM_TopAndTail_WAP5");
            var ttVeh = tt?.couplingController.Vehicles;
            bool f7 = tt != null && ttVeh.Count == 8 && !ttVeh[0].isReversed && ttVeh[7].isReversed && tt.couplingController.TotalPowerKw == 8000f;
            Debug.Log($"[Fleet Test 7 - Top-and-Tail WAP-5] {(f7 ? "PASS" : "FAIL")} | Count:{ttVeh?.Count}, RearReversed:{ttVeh?[7].isReversed}");
            passed &= f7;

            // 8. MEMU formation (distributed motor + trailer, not loco-hauled)
            var memu = SpawnAndTestConfig("FM_MEMU_8Car");
            bool f8 = memu != null && memu.couplingController.Vehicles.Count == 8 && memu.couplingController.Vehicles[0].config.role == VehicleRole.MotorCoach && memu.couplingController.RequiresElectrification;
            Debug.Log($"[Fleet Test 8 - MEMU Formation] {(f8 ? "PASS" : "FAIL")} | Cars:{memu?.couplingController.Vehicles.Count}, Power:{memu?.couplingController.TotalPowerKw}kW");
            passed &= f8;

            // 9. DEMU formation (diesel power cars, no electrification required)
            var demu = SpawnAndTestConfig("FM_DEMU_6Car");
            bool f9 = demu != null && demu.couplingController.Vehicles.Count == 6 && !demu.couplingController.RequiresElectrification;
            Debug.Log($"[Fleet Test 9 - DEMU Formation] {(f9 ? "PASS" : "FAIL")} | Cars:{demu?.couplingController.Vehicles.Count}, RequiresElec:{demu?.couplingController.RequiresElectrification}");
            passed &= f9;

            // 10. Vande Bharat 16-coach integrated EMU
            var vb = SpawnAndTestConfig("FM_VandeBharat_16Coach");
            bool f10 = vb != null && vb.couplingController.Vehicles.Count == 16 && vb.couplingController.Vehicles[0].config.role == VehicleRole.DrivingTrailer && vb.couplingController.TotalPowerKw > 8000f;
            Debug.Log($"[Fleet Test 10 - Vande Bharat 16-Coach] {(f10 ? "PASS" : "FAIL")} | Cars:{vb?.couplingController.Vehicles.Count}, Power:{vb?.couplingController.TotalPowerKw}kW");
            passed &= f10;

            // 11. Coach wheel discovery (WAP-4, MEMU, DEMU, LHB Coach)
            bool f11 = wap4.couplingController.Vehicles[0].wheels.Count > 0 &&
                       memu.couplingController.Vehicles[0].wheels.Count > 0 &&
                       demu.couplingController.Vehicles[0].wheels.Count > 0 &&
                       existingWap7.couplingController.Vehicles[1].wheels.Count > 0;
            Debug.Log($"[Fleet Test 11 - Wheel Discovery] {(f11 ? "PASS" : "FAIL")} | WAP4:{wap4.couplingController.Vehicles[0].wheels.Count}, MEMU:{memu.couplingController.Vehicles[0].wheels.Count}, DEMU:{demu.couplingController.Vehicles[0].wheels.Count}, LHB:{existingWap7.couplingController.Vehicles[1].wheels.Count}");
            passed &= f11;

            // 12. Train physics regression (WDM-3A & Vande Bharat accelerate smoothly)
            wdm3a.SetBrake(0f);
            wdm3a.SetThrottleNotch(8);
            vb.SetBrake(0f);
            vb.SetThrottleNotch(8);
            for (int i = 0; i < 100; i++)
            {
                wdm3a.StepSimulation(0.02f);
                vb.StepSimulation(0.02f);
            }
            bool f12 = wdm3a.SpeedKmh > 2f && vb.SpeedKmh > wdm3a.SpeedKmh;
            Debug.Log($"[Fleet Test 12 - Physics Regression] {(f12 ? "PASS" : "FAIL")} | WDM3A:{wdm3a.SpeedKmh:F2}km/h, VandeBharat:{vb.SpeedKmh:F2}km/h");
            passed &= f12;

            // 13. OHE compatibility (Diesel WDM-3A runs in Non-Electrified zone; Electric WAP-4 stops traction)
            if (secCtrl != null)
            {
                wdm3a.oheSectionController = secCtrl;
                wap4.oheSectionController = secCtrl;
                wdm3a.movementController.SetTrackRoute(startSpline, 500f); // Non-electrified zone
                wap4.movementController.SetTrackRoute(startSpline, 500f);
                wdm3a.physicsController.ResetSpeed();
                wap4.physicsController.ResetSpeed();
                wap4.SetBrake(0f);
                wap4.pantographRaised = true;
                wap4.SetThrottleNotch(8);
                for (int i = 0; i < 60; i++)
                {
                    wdm3a.StepSimulation(0.02f);
                    wap4.StepSimulation(0.02f);
                }
                bool f13 = wdm3a.SpeedKmh > 1f && wap4.SpeedKmh < 0.1f;
                Debug.Log($"[Fleet Test 13 - OHE Electric vs Diesel] {(f13 ? "PASS" : "FAIL")} | DieselSpeed:{wdm3a.SpeedKmh:F2}, ElectricInNonElec:{wap4.SpeedKmh:F2}");
                passed &= f13;
            }
            else
            {
                Debug.Log("[Fleet Test 13 - OHE Electric vs Diesel] FAIL (no OHESectionController)");
                passed = false;
            }

            // 14. Station & Signal compatibility + TrainSelectionMenu check
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Station_Test.unity", OpenSceneMode.Single);
            var sig = Object.FindFirstObjectByType<RailwaySignalController>();
            var menuGo = new GameObject("TrainSelectionMenu_Test");
            var menu = menuGo.AddComponent<TrainSelectionMenu>();
            menu.availableFormations.Add(AssetDatabase.LoadAssetAtPath<TrainFormationConfig>($"{FormDir}/FM_WAP7_LHB_Express.asset"));
            menu.availableFormations.Add(AssetDatabase.LoadAssetAtPath<TrainFormationConfig>($"{FormDir}/FM_VandeBharat_16Coach.asset"));
            var cards = menu.GetAllTrainCards();
            bool selectedOk = menu.SelectFormationById("VB_16C") && menu.SelectedFormation.trainId == "VB_16C";
            bool f14 = sig != null && cards.Count == 2 && selectedOk;
            Debug.Log($"[Fleet Test 14 - Station/Signal & SelectionMenu] {(f14 ? "PASS" : "FAIL")} | Cards:{cards.Count}, Selected:{menu.SelectedFormation?.formationName}");
            passed &= f14;

            return passed;
        }
    }
}
