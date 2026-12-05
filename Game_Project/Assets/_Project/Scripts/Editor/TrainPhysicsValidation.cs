using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.Camera;
using IndianRailSim.Input;
using IndianRailSim.UI;
using IndianRailSim.Audio;

namespace IndianRailSim.Editor
{
    public static class TrainPhysicsValidation
    {
        private const string ScenePath = "Assets/_Project/Scenes/Train_Physics_Test.unity";
        private const string Wap7PrefabPath = "Assets/_Project/Prefabs/Trains/WAP7_Passenger_Train.prefab";
        private const string Straight20mPath = "Assets/_Project/Prefabs/Track/Modules/Track_Straight_20m.prefab";
        private const string PlatformSidePath = "Assets/_Project/Prefabs/Track/Modules/Track_Platform_Side.prefab";
        private const string TurnoutLeftPath = "Assets/_Project/Prefabs/Track/Modules/Track_Turnout_Left.prefab";
        private const string CurveR300Path = "Assets/_Project/Prefabs/Track/Modules/Track_Curve_R300_15deg.prefab";
        private const string GroundMatPath = "Assets/_Project/Materials/Track/MAT_Track_Ground.mat";

        [MenuItem("IndianRailSim/Build Train_Physics_Test Scene & Run Validation")]
        public static void BuildAndRunAllTests()
        {
            BuildTrainPhysicsTestScene();
            bool allPassed = RunAutomatedPhysicsTests();
            if (!allPassed)
            {
                Debug.LogError("[TrainPhysicsValidation] One or more physics validation tests FAILED.");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[TrainPhysicsValidation] ALL PHYSICS VALIDATION TESTS PASSED.");
            }
        }

        public static void BuildTrainPhysicsTestScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & Ground
            var lightGo = new GameObject("Directional Light");
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(40f, 1f, 80f);
            ground.transform.position = new Vector3(0f, 0f, 150f);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(GroundMatPath);
            if (groundMat != null) ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var trackRoot = new GameObject("Track_System");
            var straightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Straight20mPath);
            var platPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlatformSidePath);
            var turnoutPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurnoutLeftPath);
            var curvePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CurveR300Path);

            TrackSpline firstSpline = null;
            TrackSpline lastSpline = null;

            // 1. Approach & Main Straight Track: Z = -200m to +100m (15 x 20m = 300m)
            for (int i = 0; i < 15; i++)
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(straightPrefab, trackRoot.transform);
                st.name = $"Straight_{i + 1:00}";
                st.transform.position = new Vector3(0f, 0f, -200f + i * 20f);
                var sp = st.GetComponent<TrackSpline>();
                if (firstSpline == null) firstSpline = sp;
                lastSpline = sp;
            }

            // 2. Platform-Side Track: Z = 100m..140m
            var plat = (GameObject)PrefabUtility.InstantiatePrefab(platPrefab, trackRoot.transform);
            plat.transform.position = new Vector3(0f, 0f, 100f);

            // 3. Left Turnout Junction: Z = 140m..170m
            var turnL = (GameObject)PrefabUtility.InstantiatePrefab(turnoutPrefab, trackRoot.transform);
            turnL.transform.position = new Vector3(0f, 0f, 140f);
            var platSpline = plat.GetComponent<TrackSpline>();
            if (platSpline != null) platSpline.endJunction = turnL.GetComponent<TrackJunction>();

            // 4. Curved Section: Z = 170m (R300, 15 deg -> ~78.5m)
            var curve = (GameObject)PrefabUtility.InstantiatePrefab(curvePrefab, trackRoot.transform);
            curve.transform.position = new Vector3(0f, 0f, 170f);
            var curveSpline = curve.GetComponent<TrackSpline>();
            curveSpline.BakeSpline();
            curveSpline.SampleAtDistance(curveSpline.TotalLength, out Vector3 curveEndPos, out Quaternion curveEndRot, out _);

            // 5. Gradient Test Section (200m uphill at 1.5% grade = +3.0m rise) connected to Curve end
            var gradGo = new GameObject("Track_Gradient_1_5pct_200m");
            gradGo.transform.SetParent(trackRoot.transform, false);
            gradGo.transform.SetPositionAndRotation(curveEndPos, curveEndRot);
            var gradSpline = gradGo.AddComponent<TrackSpline>();
            gradSpline.speedLimitKmh = 110f;
            gradSpline.controlPoints = new List<Vector3>
            {
                Vector3.zero,
                new Vector3(0f, 1.5f, 100f),
                new Vector3(0f, 3.0f, 200f)
            };
            gradSpline.BakeSpline();

            // 6. Instantiate WAP-7 + 8 LHB Coaches Prefab & attach Train Systems
            var wap7Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Wap7PrefabPath);
            var trainGo = (GameObject)PrefabUtility.InstantiatePrefab(wap7Prefab);
            trainGo.name = "WAP7_Passenger_Train";

            var physicsCtrl = trainGo.AddComponent<TrainPhysicsController>();
            var moveCtrl = trainGo.AddComponent<TrainMovementController>();
            var brakeCtrl = trainGo.AddComponent<TrainBrakeController>();
            var wheelCtrl = trainGo.AddComponent<TrainWheelController>();
            var couplingCtrl = trainGo.AddComponent<TrainCouplingController>();
            var formationCtrl = trainGo.AddComponent<TrainFormationController>();
            var doorCtrl = trainGo.AddComponent<TrainDoorController>();
            var audioCtrl = trainGo.AddComponent<TrainAudioController>();
            audioCtrl.EnsureDefaultAudioSources();
            AudioAssetConfigurator.ConfigureAllAudioImporters();
            int assignedCount = AudioAssetConfigurator.AssignClipsToTrainAudioController(audioCtrl);
            Debug.Log($"[TrainPhysicsValidation] Assigned {assignedCount} licensed AudioClips to TrainAudioController.");
            var trainCtrl = trainGo.AddComponent<TrainController>();
            var inputCtrl = trainGo.AddComponent<TrainInputController>();
            var camCtrl = trainGo.AddComponent<TrainCameraController>();

            inputCtrl.trainController = trainCtrl;
            inputCtrl.cameraController = camCtrl;
            camCtrl.trainController = trainCtrl;
            camCtrl.inputController = inputCtrl;

            trainCtrl.CacheComponents();
            formationCtrl.SetTrainModelRoot(trainGo.transform);

            // Place train at leadDistance = 240m (fully on straight track Z=-200..+40)
            moveCtrl.SetTrackRoute(firstSpline, 240f);
            moveCtrl.PlaceVehiclesOnSplineRoute(couplingCtrl.Vehicles);

            // Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<UnityEngine.Camera>();
            camGo.transform.position = new Vector3(18f, 8f, 30f);
            camGo.transform.LookAt(new Vector3(0f, 2f, 40f));

            // Modern Indian Railway Driver HUD
            CreateDriverHUD(trainCtrl, camCtrl, inputCtrl);
            camCtrl.SnapNow();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TrainPhysicsValidation] Saved {ScenePath} with RouteLength={moveCtrl.TotalRouteLength:F2}m, Vehicles={couplingCtrl.Vehicles.Count}.");
        }

        private static void CreateDriverHUD(TrainController trainCtrl, TrainCameraController camCtrl, TrainInputController inputCtrl)
        {
            var canvasGo = new GameObject("TrainHUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<TrainHUDController>();
            hud.trainController = trainCtrl;
            hud.cameraController = camCtrl;
            hud.inputController = inputCtrl;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Bottom-Left Telemetry Panel (Speedometer, Notch, Brake, Pressures, Reverser)
            var panel = CreatePanel("DriverTelemetryPanel", canvasGo.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 20f), new Vector2(460f, 240f),
                new Color(0.06f, 0.09f, 0.14f, 0.86f));

            hud.speedText = CreateLabel("SpeedText", panel.transform, font, 36, FontStyle.Bold, Color.white,
                new Vector2(18f, -14f), new Vector2(220f, 46f), "0 km/h");
            hud.speedLimitText = CreateLabel("LimitText", panel.transform, font, 20, FontStyle.Bold, new Color(0.98f, 0.78f, 0.2f),
                new Vector2(245f, -22f), new Vector2(200f, 30f), "LIMIT: 130 km/h");
            hud.throttleNotchText = CreateLabel("NotchText", panel.transform, font, 20, FontStyle.Bold, new Color(0.45f, 0.90f, 1f),
                new Vector2(18f, -70f), new Vector2(210f, 28f), "NOTCH: 0 / 8");
            hud.reverserText = CreateLabel("ReverserText", panel.transform, font, 20, FontStyle.Bold, Color.white,
                new Vector2(245f, -70f), new Vector2(200f, 28f), "REV: FORWARD");
            hud.brakeText = CreateLabel("BrakeText", panel.transform, font, 20, FontStyle.Normal, new Color(0.95f, 0.85f, 0.45f),
                new Vector2(18f, -108f), new Vector2(420f, 28f), "BRAKE: 25%");
            hud.brakePipeText = CreateLabel("BPText", panel.transform, font, 18, FontStyle.Normal, new Color(0.75f, 0.92f, 1f),
                new Vector2(18f, -144f), new Vector2(210f, 26f), "BP: 5.0 kg/cm²");
            hud.brakeCylinderText = CreateLabel("BCText", panel.transform, font, 18, FontStyle.Normal, new Color(1f, 0.78f, 0.55f),
                new Vector2(245f, -144f), new Vector2(200f, 26f), "BC: 0.0 kg/cm²");
            hud.statusText = CreateLabel("StatusText", panel.transform, font, 15, FontStyle.Normal, new Color(0.8f, 0.85f, 0.9f),
                new Vector2(18f, -184f), new Vector2(425f, 26f), "PANTO:UP | HL:ON | CAB:ON | WIPER:OFF");
            hud.cameraModeText = CreateLabel("CamModeText", panel.transform, font, 15, FontStyle.Bold, new Color(0.65f, 0.95f, 0.75f),
                new Vector2(18f, -210f), new Vector2(425f, 24f), "CAM: DriverCabin");

            // Top-Center Overspeed Warning Banner
            var warnPanel = CreatePanel("OverspeedWarningBanner", canvasGo.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-180f, -75f), new Vector2(360f, 52f),
                new Color(0.80f, 0.08f, 0.08f, 0.92f));
            hud.overspeedWarningObject = warnPanel;
            hud.overspeedWarningText = CreateLabel("OverspeedText", warnPanel.transform, font, 22, FontStyle.Bold, Color.white,
                new Vector2(16f, -11f), new Vector2(328f, 30f), "OVERSPEED WARNING!");
            warnPanel.SetActive(false);

            // Center Pause Panel
            var pauseGo = CreatePanel("PausePanel", canvasGo.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-160f, -80f), new Vector2(320f, 160f),
                new Color(0.05f, 0.07f, 0.10f, 0.94f));
            CreateLabel("PauseTitle", pauseGo.transform, font, 28, FontStyle.Bold, Color.white,
                new Vector2(20f, -24f), new Vector2(280f, 38f), "SIMULATION PAUSED");
            CreateLabel("PauseHint", pauseGo.transform, font, 16, FontStyle.Normal, new Color(0.8f, 0.85f, 0.9f),
                new Vector2(20f, -76f), new Vector2(280f, 50f), "Press ESC to Resume\nW/S Throttle | A/D Brake | Q/E Rev | Space Emerg | H Horn | L Lights | C Cam");
            hud.pausePanel = pauseGo;
            pauseGo.SetActive(false);
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0f, 0f);
            if (anchorMin.y > 0.5f) rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static Text CreateLabel(string name, Transform parent, Font font, int fontSize, FontStyle style, Color color, Vector2 pos, Vector2 size, string initialText)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.text = initialText;
            txt.alignment = TextAnchor.MiddleLeft;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return txt;
        }

        private static bool RunAutomatedPhysicsTests()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var trainCtrl = UnityEngine.Object.FindFirstObjectByType<TrainController>();
            if (trainCtrl == null)
            {
                Debug.LogError("[TrainPhysicsValidation] TrainController not found in scene.");
                return false;
            }

            trainCtrl.CacheComponents();
            trainCtrl.formationController.InitializeFormation();
            var startSpline = GameObject.Find("Straight_01")?.GetComponent<TrackSpline>();
            trainCtrl.movementController.SetTrackRoute(startSpline, 240f);
            trainCtrl.movementController.PlaceVehiclesOnSplineRoute(trainCtrl.couplingController.Vehicles);
            Debug.Log($"[TrainPhysicsValidation] Route initialized: Splines={trainCtrl.movementController.RouteSplines.Count}, TotalRouteLength={trainCtrl.movementController.TotalRouteLength:F2}m");

            bool passed = true;
            const float dt = 0.02f;

            // TEST 1: Formation & Hierarchy
            int vCount = trainCtrl.couplingController.Vehicles.Count;
            float totalMassT = trainCtrl.couplingController.TotalMassKg / 1000f;
            int locoWheels = vCount > 0 ? trainCtrl.couplingController.Vehicles[0].wheels.Count : 0;
            int coach1Wheels = vCount > 1 ? trainCtrl.couplingController.Vehicles[1].wheels.Count : 0;
            bool t1 = vCount == 9 && Mathf.Abs(totalMassT - 459f) < 1f;
            Debug.Log($"[Test 1 - Formation] {(t1 ? "PASS" : "FAIL")} | Vehicles:{vCount}, Mass:{totalMassT:F1}t, Power:{trainCtrl.couplingController.TotalPowerKw:F0}kW, Length:{trainCtrl.couplingController.TotalLengthMeters:F2}m, LocoWheels:{locoWheels}, Coach1Wheels:{coach1Wheels}");
            passed &= t1;

            // TEST 2: Acceleration (Notch 8 for 10s from standstill)
            trainCtrl.SetReverser(ReverserState.Forward);
            trainCtrl.SetBrake(0f);
            trainCtrl.SetLocoBrake(0f);
            trainCtrl.SetDynamicBrake(0f);
            trainCtrl.SetThrottleNotch(8);
            for (int i = 0; i < 500; i++) trainCtrl.StepSimulation(dt);
            float speedAfter10s = trainCtrl.SpeedKmh;
            float distAfter10s = trainCtrl.movementController.LeadDistanceMeters;
            bool t2 = speedAfter10s > 10f && speedAfter10s < 60f && distAfter10s > 240f;
            Debug.Log($"[Test 2 - Acceleration 10s Notch 8] {(t2 ? "PASS" : "FAIL")} | Speed:{speedAfter10s:F2} km/h, Accel:{trainCtrl.physicsController.AccelerationMs2:F3} m/s2, LeadDist:{distAfter10s:F2}m");
            passed &= t2;

            // TEST 3: Coasting & Rolling Resistance (Notch 0 for 5s)
            trainCtrl.SetThrottleNotch(0);
            for (int i = 0; i < 250; i++) trainCtrl.StepSimulation(dt);
            float speedAfterCoast = trainCtrl.SpeedKmh;
            bool t3 = speedAfterCoast < speedAfter10s && speedAfterCoast > 5f;
            Debug.Log($"[Test 3 - Momentum & Rolling Resistance 5s Coast] {(t3 ? "PASS" : "FAIL")} | SpeedBefore:{speedAfter10s:F2} -> SpeedAfter:{speedAfterCoast:F2} km/h");
            passed &= t3;

            // TEST 4: Accurate Stop-at-Distance (Service Braking)
            float targetStop = trainCtrl.movementController.LeadDistanceMeters + 90f;
            trainCtrl.RequestStopAtDistance(targetStop);
            for (int i = 0; i < 1500; i++)
            {
                trainCtrl.StepSimulation(dt);
                if (Mathf.Abs(trainCtrl.SpeedMs) < 0.01f && Mathf.Abs(trainCtrl.movementController.LeadDistanceMeters - targetStop) < 2f)
                    break;
            }
            float stopError = Mathf.Abs(trainCtrl.movementController.LeadDistanceMeters - targetStop);
            bool t4 = Mathf.Abs(trainCtrl.SpeedKmh) < 0.2f && stopError < 1.0f;
            Debug.Log($"[Test 4 - Service Brake Stop-at-Distance] {(t4 ? "PASS" : "FAIL")} | Target:{targetStop:F2}m, Actual:{trainCtrl.movementController.LeadDistanceMeters:F2}m, Error:{stopError:F3}m, FinalSpeed:{trainCtrl.SpeedKmh:F2} km/h");
            passed &= t4;
            trainCtrl.CancelStopRequest();

            // TEST 5: Emergency Braking
            trainCtrl.SetBrake(0f);
            trainCtrl.SetThrottleNotch(8);
            for (int i = 0; i < 400; i++) trainCtrl.StepSimulation(dt);
            float speedBeforeEmerg = trainCtrl.SpeedKmh;
            trainCtrl.TriggerEmergencyBrake();
            int emergSteps = 0;
            for (int i = 0; i < 1000; i++)
            {
                trainCtrl.StepSimulation(dt);
                emergSteps++;
                if (Mathf.Abs(trainCtrl.SpeedMs) < 0.01f) break;
            }
            bool t5 = speedBeforeEmerg > 5f && Mathf.Abs(trainCtrl.SpeedKmh) < 0.1f && trainCtrl.brakeController.EmergencyBrakeActive;
            Debug.Log($"[Test 5 - Emergency Braking] {(t5 ? "PASS" : "FAIL")} | EntrySpeed:{speedBeforeEmerg:F2} km/h, StoppedIn:{emergSteps * dt:F2}s, BP:{trainCtrl.brakeController.BrakePipePressureKgCm2:F2} kg/cm2");
            passed &= t5;
            trainCtrl.ReleaseEmergencyBrake();

            // TEST 6: Reverse Movement
            trainCtrl.SetReverser(ReverserState.Reverse);
            trainCtrl.SetThrottleNotch(4);
            float distBeforeRev = trainCtrl.movementController.LeadDistanceMeters;
            for (int i = 0; i < 250; i++) trainCtrl.StepSimulation(dt);
            float speedRev = trainCtrl.SpeedKmh;
            float distAfterRev = trainCtrl.movementController.LeadDistanceMeters;
            bool t6 = speedRev < -2f && distAfterRev < distBeforeRev;
            Debug.Log($"[Test 6 - Reverse Movement] {(t6 ? "PASS" : "FAIL")} | Speed:{speedRev:F2} km/h, Dist:{distBeforeRev:F2}m -> {distAfterRev:F2}m");
            passed &= t6;

            // TEST 7: Coach Alignment & Gradient Climb
            trainCtrl.SetThrottleNotch(0);
            trainCtrl.physicsController.ResetSpeed();
            trainCtrl.SetReverser(ReverserState.Forward);
            trainCtrl.SetBrake(0f);
            // Place lead onto the Gradient section near end of route
            float gradTestDist = Mathf.Min(trainCtrl.movementController.TotalRouteLength - 5f, 520f);
            trainCtrl.movementController.SetTrackRoute(startSpline, gradTestDist);
            trainCtrl.movementController.PlaceVehiclesOnSplineRoute(trainCtrl.couplingController.Vehicles);
            trainCtrl.SetThrottleNotch(6);
            for (int i = 0; i < 10; i++) trainCtrl.StepSimulation(dt);
            float maxSpacingError = 0f;
            var vehicles = trainCtrl.couplingController.Vehicles;
            for (int i = 1; i < vehicles.Count; i++)
            {
                float expected = (vehicles[i - 1].LengthMeters * 0.5f) + (vehicles[i].LengthMeters * 0.5f) + 0.15f;
                float actual = Vector3.Distance(vehicles[i - 1].transform.position, vehicles[i].transform.position);
                // On curves chord distance is slightly <= arc distance; allow 0.5m
                maxSpacingError = Mathf.Max(maxSpacingError, Mathf.Abs(actual - expected));
            }
            bool t7 = maxSpacingError < 0.5f && trainCtrl.physicsController.GradientPercent > 0.5f;
            Debug.Log($"[Test 7 - Coach Alignment & Gradient] {(t7 ? "PASS" : "FAIL")} | MaxSpacingDelta:{maxSpacingError:F3}m, Gradient:{trainCtrl.physicsController.GradientPercent:F2}%");
            passed &= t7;

            // TEST 8: Wheel Rotation
            bool t8 = Mathf.Abs(trainCtrl.wheelController.TotalWheelRotationDegrees) > 10f;
            Debug.Log($"[Test 8 - Wheel Rotation] {(t8 ? "PASS" : "FAIL")} | TotalWheelRotation:{trainCtrl.wheelController.TotalWheelRotationDegrees:F1} deg");
            passed &= t8;

            // TEST 9: Junction Branch Selection
            var junction = UnityEngine.Object.FindFirstObjectByType<TrackJunction>();
            bool t9 = false;
            if (junction != null)
            {
                trainCtrl.movementController.SetJunctionRoute(junction, TurnoutDirection.Diverging);
                bool hasDiverging = ((List<TrackSpline>)trainCtrl.movementController.RouteSplines).Contains(junction.divergingBranch);
                trainCtrl.movementController.SetJunctionRoute(junction, TurnoutDirection.Main);
                bool hasMain = ((List<TrackSpline>)trainCtrl.movementController.RouteSplines).Contains(junction.mainBranch);
                t9 = hasDiverging && hasMain;
                Debug.Log($"[Test 9 - Junction Branch Selection] {(t9 ? "PASS" : "FAIL")} | DivergingFound:{hasDiverging}, MainFound:{hasMain}");
            }
            else
            {
                Debug.LogWarning("[Test 9 - Junction Branch Selection] SKIPPED (no TrackJunction found)");
                t9 = true;
            }
            passed &= t9;

            // TEST 10: Driver Controls & Reverser Safety
            trainCtrl.physicsController.ResetSpeed();
            trainCtrl.SetBrake(0f);
            trainCtrl.SetReverser(ReverserState.Forward);
            trainCtrl.SetThrottleNotch(5);
            for (int i = 0; i < 150; i++) trainCtrl.StepSimulation(dt);
            bool movingFwd = trainCtrl.SpeedKmh > 2.0f;
            trainCtrl.SetReverser(ReverserState.Reverse); // must be blocked while moving!
            bool reverserBlocked = trainCtrl.reverser == ReverserState.Forward;
            trainCtrl.ToggleCabLights();
            trainCtrl.ToggleWipers();
            bool togglesOk = !trainCtrl.cabLightsOn && trainCtrl.wipersOn;
            trainCtrl.ToggleCabLights();
            trainCtrl.ToggleWipers();
            trainCtrl.TriggerEmergencyBrake();
            bool emergThrottleCut = trainCtrl.throttleNotch == 0 && trainCtrl.brakeController.EmergencyBrakeActive;
            trainCtrl.ReleaseEmergencyBrake();
            bool t10 = movingFwd && reverserBlocked && togglesOk && emergThrottleCut;
            Debug.Log($"[Test 10 - Driver Controls & Reverser Safety] {(t10 ? "PASS" : "FAIL")} | Moving:{movingFwd}, ReverserBlocked:{reverserBlocked}, Toggles:{togglesOk}, EmergCut:{emergThrottleCut}");
            passed &= t10;

            // TEST 11: 7-Mode Camera & WAP-7 Cab Anchor
            var camCtrl = UnityEngine.Object.FindFirstObjectByType<TrainCameraController>();
            var leadVehicle = trainCtrl.couplingController.Vehicles[0];
            bool hasCab = leadVehicle != null && leadVehicle.hasUsableCabInterior;
            bool hasAnchor = leadVehicle != null && leadVehicle.cockpitCameraAnchor != null;
            bool allModesOk = camCtrl != null && hasAnchor;
            if (camCtrl != null)
            {
                int modeCount = Enum.GetValues(typeof(CameraViewMode)).Length;
                for (int m = 0; m < modeCount; m++)
                {
                    camCtrl.ApplyCameraMode((CameraViewMode)m);
                    camCtrl.StepCamera(0.05f);
                    if (UnityEngine.Camera.main == null || float.IsNaN(UnityEngine.Camera.main.transform.position.x))
                        allModesOk = false;
                }
                camCtrl.ApplyCameraMode(CameraViewMode.DriverCabin);
                camCtrl.SnapNow();
            }
            bool t11 = allModesOk && Enum.GetValues(typeof(CameraViewMode)).Length == 7;
            Debug.Log($"[Test 11 - 7-Mode Camera & Cab Anchor] {(t11 ? "PASS" : "FAIL")} | UsableCab:{hasCab}, AnchorPos:{(hasAnchor ? leadVehicle.cockpitCameraAnchor.localPosition.ToString("F2") : "none")}, CabLights:{leadVehicle?.cabLights.Count ?? 0}, Wipers:{leadVehicle?.wipers.Count ?? 0}, Modes:7");
            passed &= t11;

            // TEST 12: HUD Telemetry, Overspeed Warning & Pause
            var hud = UnityEngine.Object.FindFirstObjectByType<TrainHUDController>();
            bool t12 = false;
            if (hud != null)
            {
                // Lower speed limit temporarily on current spline to trigger overspeed warning
                var leadSpline = trainCtrl.movementController.CurrentLeadSpline;
                float origLimit = leadSpline != null ? leadSpline.speedLimitKmh : 130f;
                if (leadSpline != null) leadSpline.speedLimitKmh = 1.0f;
                trainCtrl.StepSimulation(dt);
                hud.RefreshHUD();
                bool speedMatched = hud.speedText != null && hud.speedText.text.Contains($"{Mathf.Abs(trainCtrl.SpeedKmh):0}");
                bool overspeedShown = hud.overspeedWarningObject != null && hud.overspeedWarningObject.activeSelf;
                if (leadSpline != null) leadSpline.speedLimitKmh = origLimit;

                // Verify Escape/Pause hook
                var inputCtrl = UnityEngine.Object.FindFirstObjectByType<TrainInputController>();
                bool pauseHookOk = false;
                if (inputCtrl != null)
                {
                    inputCtrl.OnPausePressed += hud.OnTogglePause;
                    inputCtrl.TriggerPause();
                    pauseHookOk = hud.IsPaused;
                    inputCtrl.TriggerPause();
                    inputCtrl.OnPausePressed -= hud.OnTogglePause;
                    Time.timeScale = 1f;
                }
                t12 = speedMatched && overspeedShown && pauseHookOk;
                Debug.Log($"[Test 12 - HUD & Overspeed Warning] {(t12 ? "PASS" : "FAIL")} | SpeedText:{hud.speedText?.text}, OverspeedActive:{overspeedShown}, PauseHook:{pauseHookOk}");
            }
            else
            {
                Debug.LogError("[Test 12 - HUD & Overspeed Warning] FAIL | TrainHUDController not found");
            }
            passed &= t12;

            // TEST 13: Horn Activation, Release & No Duplicate Playback
            var audio = trainCtrl.audioController;
            if (audio == null) audio = trainCtrl.GetComponent<TrainAudioController>();
            bool t13 = false;
            if (audio != null)
            {
                audio.EnsureDefaultAudioSources();
                trainCtrl.StartHorn(false);
                bool pActive = audio.IsPrimaryHornActive;
                trainCtrl.StartHorn(false); // duplicate start must not break state
                trainCtrl.StopHorn(false);
                bool pReleased = !audio.IsPrimaryHornActive;

                trainCtrl.StartHorn(true);
                bool sActive = audio.IsSecondaryHornActive;
                trainCtrl.StopHorn(true);
                bool sReleased = !audio.IsSecondaryHornActive;

                t13 = pActive && pReleased && sActive && sReleased;
                Debug.Log($"[Test 13 - Horn Hold & Release] {(t13 ? "PASS" : "FAIL")} | Primary:{pActive}/{pReleased}, Secondary:{sActive}/{sReleased}");
            }
            else
            {
                Debug.LogError("[Test 13 - Horn Hold & Release] FAIL | TrainAudioController missing");
            }
            passed &= t13;

            // TEST 14: Dynamic Audio Response (Throttle, Speed, Braking, Rail Joints)
            bool t14 = false;
            if (audio != null)
            {
                audio.SetVolumes(1f, 0.85f, 0.9f, 0.75f, 0.8f, false);
                audio.UpdateAudio(0f, 0f, 0, 0f, 0f, 0f, true, 5.0f, dt);
                float idleTraction = audio.LastTractionVolume;
                float idleRoll = audio.LastRollVolume;

                audio.UpdateAudio(80f, 1f, 8, 0f, 0.45f, 15.0f, true, 5.0f, dt);
                float runTraction = audio.LastTractionVolume;
                float runPitch = audio.LastTractionPitch;
                float runRoll = audio.LastRollVolume;
                bool jointTriggered = audio.RailJointTriggerCount > 0;

                audio.UpdateAudio(60f, 0f, 0, 0.8f, -0.7f, 0.5f, true, 3.6f, dt);
                float brakeHiss = audio.LastBrakeHissVolume;
                bool applyTriggered = audio.BrakeApplyTriggerCount > 0;

                // Step past 0.25s cooldown then release brake
                audio.UpdateAudio(55f, 0f, 0, 0.0f, -0.1f, 0.5f, true, 4.9f, 0.30f);
                bool releaseTriggered = audio.BrakeReleaseTriggerCount > 0;

                t14 = idleRoll == 0f && runTraction > idleTraction && runRoll > 0f && runPitch > 1.0f &&
                      jointTriggered && brakeHiss > 0f && applyTriggered && releaseTriggered;
                Debug.Log($"[Test 14 - Dynamic Audio Response] {(t14 ? "PASS" : "FAIL")} | IdleTraction:{idleTraction:F2}->Run:{runTraction:F2}, Pitch:{runPitch:F2}, Roll:{runRoll:F2}, BrakeHiss:{brakeHiss:F2}, Joints:{audio.RailJointTriggerCount}, BrakeApply/Rel:{audio.BrakeApplyTriggerCount}/{audio.BrakeReleaseTriggerCount}");
            }
            passed &= t14;

            // TEST 15: Audio Settings Persistence, Mute & Missing Asset Report
            bool t15 = false;
            if (audio != null)
            {
                audio.SetVolumes(0.6f, 0.7f, 0.8f, 0.5f, 0.9f, false);
                audio.masterVolume = 0f;
                audio.LoadAudioSettings();
                bool loadedOk = Mathf.Abs(audio.masterVolume - 0.6f) < 0.001f &&
                                Mathf.Abs(audio.engineVolume - 0.7f) < 0.001f &&
                                Mathf.Abs(audio.hornVolume - 0.8f) < 0.001f;

                audio.SetVolumes(0.6f, 0.7f, 0.8f, 0.5f, 0.9f, true);
                audio.UpdateAudio(80f, 1f, 8, 0f, 0.4f, 0f, true, 5.0f, dt);
                bool muteOk = AudioListener.volume == 0f && audio.LastTractionVolume == 0f;

                // Restore defaults
                audio.SetVolumes(1.0f, 0.85f, 0.90f, 0.75f, 0.80f, false);
                int missingClips = audio.GetMissingAudioClipChannels().Count;
                t15 = loadedOk && muteOk;
                Debug.Log($"[Test 15 - Audio Settings & Mute] {(t15 ? "PASS" : "FAIL")} | LoadedOK:{loadedOk}, MuteOK:{muteOk}, MissingAudioClips:{missingClips}");
            }
            passed &= t15;

            // TEST 16: Real Audio Clip Assignment, Station Gating, Flange Squeal & Android Importer Check
            bool t16 = false;
            if (audio != null)
            {
                bool coreAssigned = audio.hornSource.clip != null &&
                                    audio.secondaryHornSource.clip != null &&
                                    audio.tractionSource.clip != null &&
                                    audio.tractionHighSpeedSource.clip != null &&
                                    audio.locoHumSource.clip != null &&
                                    audio.compressorSource.clip != null &&
                                    audio.locoIdleSource.clip != null &&
                                    audio.trackRollSource.clip != null &&
                                    audio.brakeHissSource.clip != null &&
                                    audio.brakeReleaseSource.clip != null &&
                                    audio.windAmbienceSource.clip != null;

                audio.SetStationProximity(false);
                audio.UpdateAudio(40f, 0.5f, 4, 0f, 0.2f, 1f, true, 5.0f, false, 4.5f, dt);
                bool stationOffOk = audio.LastStationAmbienceVolume == 0f;
                bool squealOnCurveOk = audio.LastFlangeSquealVolume > 0f;

                audio.SetStationProximity(true);
                audio.UpdateAudio(10f, 0.1f, 1, 0f, 0f, 0.2f, true, 5.0f, false, 0f, dt);
                bool stationOnOk = audio.LastStationAmbienceVolume > 0f;
                audio.SetStationProximity(false);

                var windImporter = AssetImporter.GetAtPath("Assets/_Project/Audio/Environment/Env_Wind.ogg") as AudioImporter;
                bool androidConfigured = windImporter != null &&
                                         windImporter.GetOverrideSampleSettings("Android").compressionFormat == AudioCompressionFormat.Vorbis &&
                                         windImporter.GetOverrideSampleSettings("Android").loadType == AudioClipLoadType.Streaming;

                var missingList = audio.GetMissingAudioClipChannels();
                t16 = coreAssigned && stationOffOk && stationOnOk && squealOnCurveOk && androidConfigured;
                Debug.Log($"[Test 16 - Audio Assets & Android Config] {(t16 ? "PASS" : "FAIL")} | CoreAssigned:{coreAssigned}, StationGate:{stationOffOk}/{stationOnOk}, CurveSqueal:{squealOnCurveOk}, AndroidVorbisStream:{androidConfigured}, UnassignedChannels:{missingList.Count}");
            }
            passed &= t16;

            return passed;
        }
    }
}
