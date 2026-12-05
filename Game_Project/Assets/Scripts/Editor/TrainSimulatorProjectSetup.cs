using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Unity.Cinemachine;
using IndianRailSim.Core;
using IndianRailSim.Train;
using IndianRailSim.Camera;
using IndianRailSim.Input;
using IndianRailSim.Audio;
using IndianRailSim.UI;

namespace IndianRailSim.Editor
{
    public static class TrainSimulatorProjectSetup
    {
        [MenuItem("IndianRailSim/Setup Project & Build Test Scene")]
        public static void SetupProjectAndBuildTestScene()
        {
            ConfigureURPAndQuality();
            ConfigureBuildAndPlayerSettings();
            var (locoCfg, coachCfg, formationCfg) = CreateScriptableObjects();
            BuildTestScene(locoCfg, coachCfg, formationCfg);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[IndianRailSim] Project setup, URP configuration, and TestScene.unity completed successfully.");
        }

        private static void ConfigureURPAndQuality()
        {
            const string rendererPath = "Assets/Settings/Mobile_URPRenderer.asset";
            const string urpAssetPath = "Assets/Settings/Mobile_URPAsset.asset";

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, urpAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            for (int i = 0; i < QualitySettings.count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
        }

        private static void ConfigureBuildAndPlayerSettings()
        {
            PlayerSettings.companyName = "IndianRailSim";
            PlayerSettings.productName = "Indian Railway Train Simulator";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.indianrailsim.trainsim");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.indianrailsim.trainsim");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.indianrailsim.trainsim");

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.iOS.targetOSVersionString = "14.0";

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/TestScene.unity", true)
            };
        }

        private static (VehicleConfig loco, VehicleConfig coach, TrainFormationConfig formation) CreateScriptableObjects()
        {
            const string locoPath = "Assets/ScriptableObjects/Locomotives/WAP7_Config.asset";
            const string coachPath = "Assets/ScriptableObjects/Locomotives/LHB_Coach_Config.asset";
            const string formPath = "Assets/ScriptableObjects/Formations/TestFormation_WAP7_3Coaches.asset";

            var loco = AssetDatabase.LoadAssetAtPath<VehicleConfig>(locoPath);
            if (loco == null)
            {
                loco = ScriptableObject.CreateInstance<VehicleConfig>();
                loco.vehicleId = "WAP7_30285";
                loco.displayName = "WAP-7 Electric Locomotive";
                loco.role = VehicleRole.Locomotive;
                loco.tractionType = TractionType.Electric25kV;
                loco.lengthMeters = 20.56f;
                loco.massTons = 123f;
                loco.wheelRadiusMeters = 0.546f;
                loco.maxPowerKw = 4500f;
                loco.maxTractiveEffortKn = 322f;
                loco.maxSpeedKmh = 140f;
                loco.hasPantograph = true;
                loco.hasHeadlights = true;
                loco.hasDoors = true;
                AssetDatabase.CreateAsset(loco, locoPath);
            }

            var coach = AssetDatabase.LoadAssetAtPath<VehicleConfig>(coachPath);
            if (coach == null)
            {
                coach = ScriptableObject.CreateInstance<VehicleConfig>();
                coach.vehicleId = "LHB_Coach";
                coach.displayName = "LHB Passenger Coach";
                coach.role = VehicleRole.PassengerCoach;
                coach.tractionType = TractionType.Electric25kV;
                coach.lengthMeters = 23.54f;
                coach.massTons = 42f;
                coach.wheelRadiusMeters = 0.4575f;
                coach.maxPowerKw = 0f;
                coach.maxTractiveEffortKn = 0f;
                coach.maxSpeedKmh = 160f;
                coach.hasPantograph = false;
                coach.hasHeadlights = false;
                coach.hasDoors = true;
                AssetDatabase.CreateAsset(coach, coachPath);
            }

            var formation = AssetDatabase.LoadAssetAtPath<TrainFormationConfig>(formPath);
            if (formation == null)
            {
                formation = ScriptableObject.CreateInstance<TrainFormationConfig>();
                formation.formationName = "WAP-7 + 3 LHB Coaches";
                formation.formationType = TrainFormationType.SingleLocoCoaches;
                formation.vehicles = new List<FormationVehicleEntry>
                {
                    new FormationVehicleEntry { vehicleConfig = loco, unitNumberOverride = "30285" },
                    new FormationVehicleEntry { vehicleConfig = coach, unitNumberOverride = "B1" },
                    new FormationVehicleEntry { vehicleConfig = coach, unitNumberOverride = "B2" },
                    new FormationVehicleEntry { vehicleConfig = coach, unitNumberOverride = "B3" },
                };
                AssetDatabase.CreateAsset(formation, formPath);
            }

            return (loco, coach, formation);
        }

        private static Material CreateLitMat(string name, Color color, bool gpuInstancing = true)
        {
            string path = $"Assets/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.color = color;
                mat.enableInstancing = gpuInstancing;
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static void BuildTestScene(VehicleConfig locoCfg, VehicleConfig coachCfg, TrainFormationConfig formationCfg)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials (GPU Instanced)
            Material matGround = CreateLitMat("MAT_Ground", new Color(0.28f, 0.34f, 0.22f));
            Material matRail = CreateLitMat("MAT_RailSteel", new Color(0.45f, 0.47f, 0.50f));
            Material matSleeper = CreateLitMat("MAT_Sleeper", new Color(0.30f, 0.28f, 0.26f));
            Material matLocoWhite = CreateLitMat("MAT_LocoWhite", new Color(0.88f, 0.89f, 0.87f));
            Material matLocoRed = CreateLitMat("MAT_LocoRed", new Color(0.72f, 0.08f, 0.08f));
            Material matCoachBlue = CreateLitMat("MAT_CoachBlue", new Color(0.08f, 0.24f, 0.55f));
            Material matWheel = CreateLitMat("MAT_WheelDark", new Color(0.15f, 0.16f, 0.17f));

            // Lighting
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            // Ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(40f, 1f, 250f);
            ground.transform.position = new Vector3(0f, 0f, 1000f);
            ground.GetComponent<Renderer>().sharedMaterial = matGround;

            // Straight Broad-Gauge Track (2000m along +Z)
            var trackGo = new GameObject("RailwayTrack_Main");
            var trackPath = trackGo.AddComponent<TrackPath>();
            trackPath.SetStraightTrack(Vector3.zero, Vector3.forward, 2000f, 130f);

            for (int side = -1; side <= 1; side += 2)
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = side < 0 ? "Rail_Left" : "Rail_Right";
                rail.transform.SetParent(trackGo.transform);
                rail.transform.position = new Vector3(side * 0.838f, 0.06f, 1000f);
                rail.transform.localScale = new Vector3(0.08f, 0.12f, 2000f);
                rail.GetComponent<Renderer>().sharedMaterial = matRail;
            }

            // Train Root & Subsystems
            var trainGo = new GameObject("PlayerTrain_WAP7");
            var trainCtrl = trainGo.AddComponent<TrainController>();
            trainCtrl.formationConfig = formationCfg;
            trainCtrl.physicsController = trainGo.AddComponent<TrainPhysicsController>();
            trainCtrl.movementController = trainGo.AddComponent<TrainMovementController>();
            trainCtrl.brakeController = trainGo.AddComponent<TrainBrakeController>();
            trainCtrl.wheelController = trainGo.AddComponent<TrainWheelController>();
            trainCtrl.couplingController = trainGo.AddComponent<TrainCouplingController>();
            trainCtrl.doorController = trainGo.AddComponent<TrainDoorController>();
            trainCtrl.audioController = trainGo.AddComponent<TrainAudioController>();
            trainCtrl.inputController = trainGo.AddComponent<TrainInputController>();
            trainCtrl.inputController.trainController = trainCtrl;
            trainCtrl.movementController.SetTrack(trackPath, 150f);

            var vehicles = new List<TrainVehicle>
            {
                BuildPlaceholderVehicle("WAP7_Locomotive", trainGo.transform, locoCfg, "30285", matLocoWhite, matLocoRed, matWheel, true),
                BuildPlaceholderVehicle("LHB_Coach_01", trainGo.transform, coachCfg, "B1", matCoachBlue, matLocoWhite, matWheel, false),
                BuildPlaceholderVehicle("LHB_Coach_02", trainGo.transform, coachCfg, "B2", matCoachBlue, matLocoWhite, matWheel, false),
                BuildPlaceholderVehicle("LHB_Coach_03", trainGo.transform, coachCfg, "B3", matCoachBlue, matLocoWhite, matWheel, false),
            };
            trainCtrl.couplingController.SetVehicles(vehicles, 0.15f);
            trainCtrl.movementController.AdvanceAndPlace(0f, 0f, trainCtrl.couplingController.Vehicles);

            // Camera System (Main Camera + CinemachineBrain + CinemachineCamera)
            var mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            mainCamGo.AddComponent<UnityEngine.Camera>();
            mainCamGo.AddComponent<AudioListener>();
            mainCamGo.AddComponent<CinemachineBrain>();

            var cmCamGo = new GameObject("TrainCinemachineCamera");
            var cmCam = cmCamGo.AddComponent<CinemachineCamera>();

            var camCtrlGo = new GameObject("TrainCameraController");
            var camCtrl = camCtrlGo.AddComponent<TrainCameraController>();
            camCtrl.trainController = trainCtrl;
            camCtrl.inputController = trainCtrl.inputController;
            camCtrl.activeCinemachineCam = cmCam;
            trainCtrl.inputController.cameraController = camCtrl;

            // Responsive Mobile HUD Canvas
            BuildHUD(trainCtrl, camCtrl);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/TestScene.unity");
        }

        private static TrainVehicle BuildPlaceholderVehicle(
            string name, Transform parent, VehicleConfig cfg, string unitNo,
            Material bodyMat, Material accentMat, Material wheelMat, bool isLoco)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var tv = go.AddComponent<TrainVehicle>();
            tv.config = cfg;
            tv.unitNumber = unitNo;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(go.transform);
            body.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            body.transform.localScale = new Vector3(3.05f, 2.75f, cfg.lengthMeters - 0.8f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;

            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.name = "LiveryStripe";
            stripe.transform.SetParent(go.transform);
            stripe.transform.localPosition = new Vector3(0f, 1.50f, 0f);
            stripe.transform.localScale = new Vector3(3.08f, 0.55f, cfg.lengthMeters - 0.8f);
            stripe.GetComponent<Renderer>().sharedMaterial = accentMat;

            // Wheels (4 or 6 wheelsets)
            float[] axleZs = isLoco
                ? new[] { -7.7f, -5.75f, -3.8f, 3.8f, 5.75f, 7.7f }
                : new[] { -8.7f, -6.2f, 6.2f, 8.7f };

            for (int i = 0; i < axleZs.Length; i++)
            {
                var axle = new GameObject($"Wheel_{i + 1:02d}");
                axle.transform.SetParent(go.transform);
                axle.transform.localPosition = new Vector3(0f, cfg.wheelRadiusMeters, axleZs[i]);
                var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cyl.transform.SetParent(axle.transform);
                cyl.transform.localPosition = Vector3.zero;
                cyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                cyl.transform.localScale = new Vector3(cfg.wheelRadiusMeters * 2f, 0.95f, cfg.wheelRadiusMeters * 2f);
                cyl.GetComponent<Renderer>().sharedMaterial = wheelMat;
                tv.wheels.Add(axle.transform);
            }

            if (isLoco)
            {
                var anchor = new GameObject("CockpitCameraAnchor");
                anchor.transform.SetParent(go.transform);
                anchor.transform.localPosition = new Vector3(-0.6f, 2.85f, 8.5f);
                tv.cockpitCameraAnchor = anchor.transform;

                var hl = new GameObject("Headlight_Spot");
                hl.transform.SetParent(go.transform);
                hl.transform.localPosition = new Vector3(0f, 3.4f, 9.8f);
                var spot = hl.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.range = 120f;
                spot.intensity = 40f;
                tv.headlights.Add(hl);
            }

            return tv;
        }

        private static void BuildHUD(TrainController trainCtrl, TrainCameraController camCtrl)
        {
            var canvasGo = new GameObject("TrainHUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<TrainHUDController>();
            hud.trainController = trainCtrl;
            hud.cameraController = camCtrl;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Text MakeText(string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, string text)
            {
                var go = new GameObject(name);
                go.transform.SetParent(canvasGo.transform, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
                var t = go.AddComponent<Text>();
                t.font = font; t.fontSize = fontSize; t.color = Color.white; t.text = text;
                t.alignment = TextAnchor.MiddleCenter;
                return t;
            }

            hud.speedText = MakeText("SpeedText", new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(360f, 80f), 48, "0 km/h");
            hud.speedLimitText = MakeText("SpeedLimitText", new Vector2(0.5f, 0f), new Vector2(0f, 35f), new Vector2(300f, 40f), 24, "LIMIT: 130 km/h");
            hud.statusText = MakeText("StatusText", new Vector2(0.5f, 1f), new Vector2(0f, -35f), new Vector2(1100f, 45f), 22, "BP: 5.0 kg/cm2");
            hud.reverserText = MakeText("ReverserText", new Vector2(0f, 1f), new Vector2(140f, -85f), new Vector2(220f, 40f), 24, "REV: Forward");
            hud.cameraModeText = MakeText("CameraModeText", new Vector2(1f, 1f), new Vector2(-160f, -85f), new Vector2(280f, 40f), 22, "CAM: ThirdPerson");
        }
    }
}
