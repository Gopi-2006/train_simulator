using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.OHE;

namespace IndianRailSim.Editor
{
    public static class OHEValidation
    {
        [MenuItem("IndianRailSim/Build OHE_Test Scene & Run Validation")]
        public static void BuildAndValidateOHE()
        {
            OHESystemBuilder.BuildOHEAssetsAndScene();
            bool passed = RunOHEValidationTests();

            if (!passed)
            {
                Debug.LogError("[OHEValidation] One or more OHE validation tests FAILED.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[OHEValidation] ALL 12 OHE VALIDATION TESTS PASSED.");
            }
        }

        private static bool RunOHEValidationTests()
        {
            EditorSceneManager.OpenScene(OHESystemBuilder.ScenePath, OpenSceneMode.Single);

            var train = Object.FindFirstObjectByType<TrainController>();
            var secCtrl = Object.FindFirstObjectByType<OHESectionController>();
            var pantoVis = Object.FindFirstObjectByType<PantographVisualController>();
            var junction = Object.FindFirstObjectByType<TrackJunction>();

            train.CacheComponents();
            train.formationController.InitializeFormation();
            var startSpline = GameObject.Find("Straight_01")?.GetComponent<TrackSpline>();
            train.movementController.SetTrackRoute(startSpline, 220f);
            train.movementController.PlaceVehiclesOnSplineRoute(train.couplingController.Vehicles);

            bool passed = true;

            // 1. OHE mast placement
            var mast0 = GameObject.Find("OHE_Mast_0");
            bool t1 = mast0 != null && GameObject.Find("OHE_Mast_Double") != null && GameObject.Find("OHE_Portal_Structure") != null;
            Debug.Log($"[OHE Test 1 - Mast & Portal Placement] {(t1 ? "PASS" : "FAIL")}");
            passed &= t1;

            // 2 & 3. Contact wire & Catenary generation
            var mainWire = GameObject.Find("OHE_Wire_MainRoute")?.GetComponent<OHEWireGenerator>();
            mainWire?.GenerateOHEMesh();
            bool t2 = mainWire != null && mainWire.GeneratedVertexCount > 100 && Mathf.Abs(mainWire.LastContactWireHeight - 5.50f) < 0.01f;
            bool t3 = mainWire != null && mainWire.GetComponent<MeshFilter>()?.sharedMesh?.subMeshCount == 2;
            Debug.Log($"[OHE Test 2 - Contact Wire 5.50m] {(t2 ? "PASS" : "FAIL")} | Verts:{mainWire?.GeneratedVertexCount ?? 0}, Height:{mainWire?.LastContactWireHeight:F2}m");
            Debug.Log($"[OHE Test 3 - Catenary & Droppers Submesh] {(t3 ? "PASS" : "FAIL")}");
            passed &= t2 && t3;

            // 4 & 5. Wire alignment on curves & gradients
            var curveSpline = GameObject.Find("Curve_R300")?.GetComponent<TrackSpline>();
            var gradSpline = GameObject.Find("Track_Gradient_1_5pct")?.GetComponent<TrackSpline>();
            bool t4 = curveSpline != null && mainWire.trackSplines.Contains(curveSpline);
            bool t5 = gradSpline != null && mainWire.trackSplines.Contains(gradSpline);
            Debug.Log($"[OHE Test 4 - Curve Wire Alignment] {(t4 ? "PASS" : "FAIL")}");
            Debug.Log($"[OHE Test 5 - Gradient Wire Alignment] {(t5 ? "PASS" : "FAIL")}");
            passed &= t4 && t5;

            // 6. Double-track support
            var dblA = GameObject.Find("OHE_Wire_DoubleUp")?.GetComponent<OHEWireGenerator>();
            var dblB = GameObject.Find("OHE_Wire_DoubleDown")?.GetComponent<OHEWireGenerator>();
            dblA?.GenerateOHEMesh();
            dblB?.GenerateOHEMesh();
            bool t6 = dblA != null && dblB != null && dblA.GeneratedVertexCount > 0 && dblB.GeneratedVertexCount > 0;
            Debug.Log($"[OHE Test 6 - Double-Track OHE] {(t6 ? "PASS" : "FAIL")}");
            passed &= t6;

            // 7. Junction support
            var divWire = GameObject.Find("OHE_Wire_DivergingBranch")?.GetComponent<OHEWireGenerator>();
            divWire?.GenerateOHEMesh();
            bool t7 = junction != null && divWire != null && divWire.GeneratedVertexCount > 0;
            Debug.Log($"[OHE Test 7 - Junction OHE Support] {(t7 ? "PASS" : "FAIL")}");
            passed &= t7;

            // 8. Pantograph raise/lower & never passes through 5.50m wire
            pantoVis.SnapToState(true);
            bool raisedOk = pantoVis.IsAtWireContact && pantoVis.CurrentPanHeightMeters <= 5.501f;
            for (int i = 0; i < 60; i++) pantoVis.StepPantograph(0.02f, false, 5.50f);
            bool loweredOk = !pantoVis.IsAtWireContact && pantoVis.CurrentPanHeightMeters < 5.0f;
            for (int i = 0; i < 60; i++) pantoVis.StepPantograph(0.02f, true, 5.50f);
            bool clampedOk = pantoVis.CurrentPanHeightMeters <= 5.501f && pantoVis.IsAtWireContact;
            bool t8 = raisedOk && loweredOk && clampedOk;
            Debug.Log($"[OHE Test 8 - Pantograph Raise/Lower & Clamp] {(t8 ? "PASS" : "FAIL")} | Raised:{raisedOk}, Lowered:{loweredOk}, Clamped:{clampedOk}");
            passed &= t8;

            // 9. Electrified section detection
            secCtrl.EvaluateAtPosition(startSpline, 220f);
            bool t9 = secCtrl.CurrentSectionType == OHESectionType.Electrified25kV && secCtrl.IsTractionAllowed(true) && !secCtrl.IsTractionAllowed(false);
            Debug.Log($"[OHE Test 9 - Electrified 25kV Detection] {(t9 ? "PASS" : "FAIL")}");
            passed &= t9;

            // 10. Non-electrified warning
            secCtrl.EvaluateAtPosition(gradSpline, 500f);
            bool t10 = secCtrl.CurrentSectionType == OHESectionType.NonElectrified && secCtrl.NonElectrifiedWarningActive && !secCtrl.IsTractionAllowed(true);
            Debug.Log($"[OHE Test 10 - Non-Electrified Warning] {(t10 ? "PASS" : "FAIL")}");
            passed &= t10;

            // 11. Neutral section behavior
            secCtrl.EvaluateAtPosition(curveSpline, 365f);
            bool t11 = secCtrl.CurrentSectionType == OHESectionType.NeutralSection && secCtrl.NeutralSectionActive && !secCtrl.IsTractionAllowed(true);
            Debug.Log($"[OHE Test 11 - Neutral Section Traction Cut] {(t11 ? "PASS" : "FAIL")}");
            passed &= t11;

            // 12. Existing train physics regression on OHE route
            train.SetReverser(ReverserState.Forward);
            train.SetBrake(0f);
            train.pantographRaised = true;
            train.SetThrottleNotch(8);
            for (int i = 0; i < 200; i++) train.StepSimulation(0.02f);
            bool t12 = train.SpeedKmh > 5f && train.movementController.LeadDistanceMeters > 220f;
            Debug.Log($"[OHE Test 12 - Train Physics Regression] {(t12 ? "PASS" : "FAIL")} | Speed:{train.SpeedKmh:F2} km/h, Dist:{train.movementController.LeadDistanceMeters:F2}m");
            passed &= t12;

            return passed;
        }
    }
}
