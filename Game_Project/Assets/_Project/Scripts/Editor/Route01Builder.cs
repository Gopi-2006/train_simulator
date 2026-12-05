using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.Camera;
using IndianRailSim.Input;
using IndianRailSim.Audio;
using IndianRailSim.UI;
using IndianRailSim.Station;
using IndianRailSim.Signalling;
using IndianRailSim.OHE;
using IndianRailSim.Environment;
using IndianRailSim.Route;
using IndianRailSim.Gameplay;

namespace IndianRailSim.Editor
{
    public static class Route01Builder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Route_01_Gameplay.unity";
        public const string RouteAssetPath = "Assets/_Project/Data/Routes/Route_01_BNC_KJM.asset";

        private const string Straight20mPath = "Assets/_Project/Prefabs/Track/Modules/Track_Straight_20m.prefab";
        private const string Double20mPath = "Assets/_Project/Prefabs/Track/Modules/Track_Double_20m.prefab";
        private const string TurnoutLeftPath = "Assets/_Project/Prefabs/Track/Modules/Track_Turnout_Left.prefab";
        private const string CurveR300Path = "Assets/_Project/Prefabs/Track/Modules/Track_Curve_R300_15deg.prefab";
        private const string Wap7PrefabPath = "Assets/_Project/Prefabs/Trains/WAP7_Passenger_Train.prefab";
        private const string StationPrefabDir = "Assets/_Project/Prefabs/Station";
        private const string OHEPrefabDir = "Assets/_Project/Prefabs/OHE";
        private const string GroundMatPath = "Assets/_Project/Materials/Track/MAT_Track_Ground.mat";

        [MenuItem("IndianRailSim/Build Route_01_Gameplay Scene")]
        public static void BuildRoute01SceneAndAsset()
        {
            Directory.CreateDirectory("Assets/_Project/Data/Routes");
            BuildGameplayScene();
        }

        public static RouteConfig CreateOrUpdateRouteConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<RouteConfig>(RouteAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<RouteConfig>();
                AssetDatabase.CreateAsset(cfg, RouteAssetPath);
            }

            cfg.routeId = "ROUTE_01_BNC_KJM";
            cfg.routeName = "Bengaluru Cant. - Krishnarajapuram Express";
            cfg.startingStation = "Bengaluru Cant. (BNC)";
            cfg.destinationStation = "Krishnarajapuram (KJM)";
            cfg.initialSpawnLeadMeters = 240f;

            cfg.stationStops = new List<RouteStationStop>
            {
                new RouteStationStop
                {
                    stationName = "Bengaluru Cant.", stationCode = "BNC", platformNumber = 1,
                    platformSide = 1f, stopDistanceMeters = 350f, stopToleranceMeters = 18f,
                    dwellTimeSeconds = 4f, scheduledArrivalMinutes = 0f, scheduledDepartureMinutes = 0.5f
                },
                new RouteStationStop
                {
                    stationName = "Baiyappanahalli", stationCode = "BYPL", platformNumber = 1,
                    platformSide = 1f, stopDistanceMeters = 1350f, stopToleranceMeters = 18f,
                    dwellTimeSeconds = 4f, scheduledArrivalMinutes = 3.0f, scheduledDepartureMinutes = 3.5f
                },
                new RouteStationStop
                {
                    stationName = "Krishnarajapuram", stationCode = "KJM", platformNumber = 1,
                    platformSide = 1f, stopDistanceMeters = 1760f, stopToleranceMeters = 18f,
                    dwellTimeSeconds = 3f, scheduledArrivalMinutes = 6.0f, scheduledDepartureMinutes = 6.0f
                }
            };

            cfg.speedRestrictions = new List<RouteSpeedZone>
            {
                new RouteSpeedZone { zoneName = "BNC Station Yard", startDistanceMeters = 0f, endDistanceMeters = 420f, speedLimitKmh = 80f },
                new RouteSpeedZone { zoneName = "R300 Curve", startDistanceMeters = 650f, endDistanceMeters = 735f, speedLimitKmh = 90f },
                new RouteSpeedZone { zoneName = "BYPL Approach", startDistanceMeters = 1150f, endDistanceMeters = 1450f, speedLimitKmh = 75f },
                new RouteSpeedZone { zoneName = "KJM Terminal", startDistanceMeters = 1550f, endDistanceMeters = 1900f, speedLimitKmh = 65f }
            };

            cfg.oheSections = new List<OHESectionZone>
            {
                new OHESectionZone { sectionId = "OHE_BNC", sectionType = OHESectionType.Electrified25kV, startDistanceMeters = 0f, endDistanceMeters = 600f },
                new OHESectionZone { sectionId = "OHE_NEUTRAL", sectionType = OHESectionType.NeutralSection, startDistanceMeters = 600f, endDistanceMeters = 640f },
                new OHESectionZone { sectionId = "OHE_KJM", sectionType = OHESectionType.Electrified25kV, startDistanceMeters = 640f, endDistanceMeters = 1900f }
            };

            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return cfg;
        }

        private static void BuildGameplayScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RouteConfig routeCfg = CreateOrUpdateRouteConfig();

            var lightGo = new GameObject("Directional Light");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Route_Ground";
            ground.transform.localScale = new Vector3(120f, 1f, 240f);
            ground.transform.position = new Vector3(0f, 0f, 900f);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(GroundMatPath);
            if (groundMat != null) ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var trackRoot = new GameObject("Route_Track_System");
            var straightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Straight20mPath);
            var doublePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Double20mPath);
            var turnoutPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurnoutLeftPath);
            var curvePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CurveR300Path);

            var connectedSplines = new List<TrackSpline>();
            Vector3 cursorPos = Vector3.zero;
            Quaternion cursorRot = Quaternion.identity;

            void AppendSplinePrefab(GameObject prefab, string objName, float speedLimit)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, trackRoot.transform);
                go.name = objName;
                go.transform.SetPositionAndRotation(cursorPos, cursorRot);
                var sp = go.GetComponent<TrackSpline>();
                sp.speedLimitKmh = speedLimit;
                sp.BakeSpline();
                connectedSplines.Add(sp);
                sp.SampleAtDistance(sp.TotalLength, out cursorPos, out cursorRot, out _);
            }

            // 1. Starting Station BNC: 0..420m (21 x 20m straight)
            for (int i = 0; i < 21; i++)
                AppendSplinePrefab(straightPrefab, $"Seg_BNC_{i + 1:00}", 80f);

            // 2. Departure Turnout: 420..450m
            var turnGo = (GameObject)PrefabUtility.InstantiatePrefab(turnoutPrefab, trackRoot.transform);
            turnGo.name = "Route_Turnout_BNC_Exit";
            turnGo.transform.SetPositionAndRotation(cursorPos, cursorRot);
            var junction = turnGo.GetComponent<TrackJunction>();
            connectedSplines[connectedSplines.Count - 1].endJunction = junction;
            junction.mainBranch.speedLimitKmh = 100f;
            junction.mainBranch.BakeSpline();
            connectedSplines.Add(junction.mainBranch);
            junction.mainBranch.SampleAtDistance(junction.mainBranch.TotalLength, out cursorPos, out cursorRot, out _);

            // 3. Straight + Double-Track Demo: 450..650m (10 x 20m)
            for (int i = 0; i < 10; i++)
                AppendSplinePrefab(straightPrefab, $"Seg_Mid_{i + 1:00}", 110f);

            var dblDemo = (GameObject)PrefabUtility.InstantiatePrefab(doublePrefab, trackRoot.transform);
            dblDemo.name = "DoubleTrack_Section";
            dblDemo.transform.position = new Vector3(12f, 0f, 500f);

            // 4. Curve R300 15deg: 650..728.5m
            AppendSplinePrefab(curvePrefab, "Seg_Curve_R300", 90f);

            // 5. Gradient 1.5% (200m): 728.5..928.5m
            var gradGo = new GameObject("Seg_Gradient_1_5pct");
            gradGo.transform.SetParent(trackRoot.transform, false);
            gradGo.transform.SetPositionAndRotation(cursorPos, cursorRot);
            var gradSp = gradGo.AddComponent<TrackSpline>();
            gradSp.speedLimitKmh = 110f;
            gradSp.controlPoints = new List<Vector3> { Vector3.zero, new Vector3(0f, 1.5f, 100f), new Vector3(0f, 3.0f, 200f) };
            gradSp.BakeSpline();
            connectedSplines.Add(gradSp);
            gradSp.SampleAtDistance(gradSp.TotalLength, out cursorPos, out cursorRot, out _);

            // 6. Level Crossing + Intermediate Station BYPL + Destination KJM: 928.5..1848.5m (46 x 20m)
            for (int i = 0; i < 46; i++)
            {
                float approxDist = 928.5f + i * 20f;
                float spd = approxDist >= 1550f ? 65f : (approxDist >= 1150f ? 75f : 110f);
                AppendSplinePrefab(straightPrefab, $"Seg_East_{i + 1:00}", spd);
            }

            // Compute total length and save spline names into RouteConfig
            float totalLen = 0f;
            routeCfg.connectedSplineNames.Clear();
            foreach (var sp in connectedSplines)
            {
                totalLen += sp.TotalLength;
                routeCfg.connectedSplineNames.Add(sp.name);
            }
            routeCfg.totalLengthMeters = totalLen;
            EditorUtility.SetDirty(routeCfg);

            // Stations: Starting (BNC @ 20m..420m), Intermediate (BYPL @ ~1030m..1430m), Destination (KJM @ ~1450m..1850m)
            var bnc = BuildStation("Station_BNC_Start", "Bengaluru Cant.", "BNC", 1, connectedSplines[1], 80f, 440f);
            var bypl = BuildStation("Station_BYPL_Intermediate", "Baiyappanahalli", "BYPL", 1, connectedSplines[37], 1030f, 1450f);
            var kjm = BuildStation("Station_KJM_Destination", "Krishnarajapuram", "KJM", 1, connectedSplines[58], 1450f, 1850f);

            // Block Sections & Signals
            var sigRoot = new GameObject("Route_Signalling");
            var blk1 = CreateBlock("BLK_BNC_Exit", sigRoot.transform, new List<TrackSpline> { junction.mainBranch }, junction, TurnoutDirection.Main);
            var blk2 = CreateBlock("BLK_Curve_Grad", sigRoot.transform, new List<TrackSpline> { connectedSplines[32], gradSp });
            var blk3 = CreateBlock("BLK_BYPL", sigRoot.transform, new List<TrackSpline> { connectedSplines[37] });
            var blk4 = CreateBlock("BLK_KJM", sigRoot.transform, new List<TrackSpline> { connectedSplines[58] });

            var sigList = new List<RailwaySignalController>
            {
                SpawnSignal("S-01_BNC_Starter", SignalAspectType.ThreeAspect, sigRoot.transform, connectedSplines, 405f, blk1, blk2, junction, TurnoutDirection.Main),
                SpawnSignal("S-02_Curve_Home", SignalAspectType.FourAspect, sigRoot.transform, connectedSplines, 640f, blk2, blk3),
                SpawnSignal("S-03_BYPL_Home", SignalAspectType.ThreeAspect, sigRoot.transform, connectedSplines, 1010f, blk3, blk4),
                SpawnSignal("S-04_KJM_Home", SignalAspectType.TwoAspect, sigRoot.transform, connectedSplines, 1440f, blk4, null)
            };

            // Level Crossing at ~980m
            var lcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{StationPrefabDir}/Level_Crossing_Gate.prefab");
            var lcGo = (GameObject)PrefabUtility.InstantiatePrefab(lcPrefab);
            lcGo.name = "Route_Level_Crossing_980m";
            SampleChain(connectedSplines, 980f, out Vector3 lcPos, out Quaternion lcRot);
            lcGo.transform.SetPositionAndRotation(lcPos, lcRot);
            var lc = lcGo.GetComponent<LevelCrossingController>();
            lc.crossingRouteDistanceMeters = 980f;

            // OHE System
            var oheRoot = new GameObject("Route_OHE_System");
            var wireGo = new GameObject("Route_OHE_Wires");
            wireGo.transform.SetParent(oheRoot.transform, false);
            var wg = wireGo.AddComponent<OHEWireGenerator>();
            wg.contactWireMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/OHE/MAT_OHE_ContactCopper.mat");
            wg.catenaryWireMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/OHE/MAT_OHE_GalvanizedSteel.mat");
            wg.GenerateOHEMesh(connectedSplines, "Route01_OHE_Mesh");

            var mastPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{OHEPrefabDir}/OHE_Mast_Single.prefab");
            for (float d = 0f; d < totalLen; d += 100f)
            {
                SampleChain(connectedSplines, d, out Vector3 mp, out Quaternion mr);
                var m = (GameObject)PrefabUtility.InstantiatePrefab(mastPrefab, oheRoot.transform);
                m.transform.SetPositionAndRotation(mp, mr);
            }

            var secCtrl = oheRoot.AddComponent<OHESectionController>();
            secCtrl.zones.AddRange(routeCfg.oheSections);

            var envRoot = new GameObject("Route_Environment");
            var envCtrl = envRoot.AddComponent<StationEnvironmentController>();
            envCtrl.sunLight = sun;
            envCtrl.stationController = bnc;

            // Train + Mission Manager + HUD
            var wap7Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Wap7PrefabPath);
            var trainGo = (GameObject)PrefabUtility.InstantiatePrefab(wap7Prefab);
            trainGo.name = "WAP7_Passenger_Train";
            trainGo.AddComponent<TrainPhysicsController>();
            var moveCtrl = trainGo.AddComponent<TrainMovementController>();
            trainGo.AddComponent<TrainBrakeController>();
            trainGo.AddComponent<TrainWheelController>();
            var couplingCtrl = trainGo.AddComponent<TrainCouplingController>();
            var formationCtrl = trainGo.AddComponent<TrainFormationController>();
            trainGo.AddComponent<TrainDoorController>();
            var audioCtrl = trainGo.AddComponent<TrainAudioController>();
            audioCtrl.EnsureDefaultAudioSources();
            AudioAssetConfigurator.AssignClipsToTrainAudioController(audioCtrl);
            var pantoVis = trainGo.AddComponent<PantographVisualController>();
            var trainCtrl = trainGo.AddComponent<TrainController>();
            var inputCtrl = trainGo.AddComponent<TrainInputController>();
            var camCtrl = trainGo.AddComponent<TrainCameraController>();

            pantoVis.trainController = trainCtrl;
            trainCtrl.pantographVisualController = pantoVis;
            trainCtrl.oheSectionController = secCtrl;
            inputCtrl.trainController = trainCtrl;
            inputCtrl.cameraController = camCtrl;
            camCtrl.trainController = trainCtrl;
            camCtrl.inputController = inputCtrl;

            var missionGo = new GameObject("RailwayMissionManager");
            var missionMgr = missionGo.AddComponent<RailwayMissionManager>();
            var journeyCtrl = missionGo.AddComponent<RailwayJourneyController>();
            missionMgr.activeRoute = routeCfg;
            missionMgr.trainController = trainCtrl;
            missionMgr.journeyController = journeyCtrl;
            missionMgr.startingSpline = connectedSplines[0];
            missionMgr.routeSignals = sigList;
            missionMgr.oheSectionController = secCtrl;

            lc.trackedTrain = trainCtrl;
            bnc.trackedTrain = trainCtrl; bnc.trainAudio = audioCtrl;
            bypl.trackedTrain = trainCtrl; bypl.trainAudio = audioCtrl;
            kjm.trackedTrain = trainCtrl; kjm.trainAudio = audioCtrl;

            trainCtrl.CacheComponents();
            formationCtrl.SetTrainModelRoot(trainGo.transform);
            missionMgr.StartMission(routeCfg);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<UnityEngine.Camera>();
            camCtrl.SnapNow();

            CreateIntegratedRouteHUD(trainCtrl, camCtrl, inputCtrl, missionMgr);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Route01Builder] Saved {ScenePath} | TotalLength:{totalLen:F2}m, Splines:{connectedSplines.Count}, Signals:{sigList.Count}");
        }

        private static RailwayStationController BuildStation(string objName, string stnName, string code, int pfNum, TrackSpline alignedSpline, float zoneStart, float zoneEnd)
        {
            var go = new GameObject(objName);
            var sc = go.AddComponent<RailwayStationController>();
            sc.stationName = stnName;
            sc.stationCode = code;
            sc.stationZoneStartMeters = zoneStart;
            sc.stationZoneEndMeters = zoneEnd;

            var pfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{StationPrefabDir}/Station_Platform_Module.prefab");
            var pfGo = (GameObject)PrefabUtility.InstantiatePrefab(pfPrefab, go.transform);
            var pf = pfGo.GetComponent<RailwayPlatform>();
            pf.platformNumber = pfNum;
            pf.alignedSpline = alignedSpline;
            pf.RebuildPlatform(PlatformLengthPreset.Length400m);
            sc.platforms.Add(pf);

            var bldgPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{StationPrefabDir}/Station_Main_Building.prefab");
            var bldg = (GameObject)PrefabUtility.InstantiatePrefab(bldgPrefab, go.transform);
            bldg.transform.position = pf.transform.position + pf.transform.TransformDirection(new Vector3(13f, 0f, 200f));
            bldg.transform.rotation = pf.transform.rotation;
            return sc;
        }

        private static RailwayBlockSection CreateBlock(string name, Transform parent, List<TrackSpline> splines, TrackJunction junc = null, TurnoutDirection dir = TurnoutDirection.Main)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<RailwayBlockSection>();
            b.blockId = name;
            b.splines.AddRange(splines);
            b.guardedJunction = junc;
            b.requiredDirection = dir;
            return b;
        }

        private static RailwaySignalController SpawnSignal(string id, SignalAspectType type, Transform parent, List<TrackSpline> chain, float routeDist, RailwayBlockSection prot, RailwayBlockSection next, TrackJunction junc = null, TurnoutDirection dir = TurnoutDirection.Main)
        {
            string prefabName = type == SignalAspectType.FourAspect ? "Signal_4Aspect.prefab" : (type == SignalAspectType.ThreeAspect ? "Signal_3Aspect.prefab" : "Signal_2Aspect.prefab");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{StationPrefabDir}/{prefabName}");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = id;
            SampleChain(chain, routeDist, out Vector3 pos, out Quaternion rot);
            go.transform.SetPositionAndRotation(pos + rot * new Vector3(2.4f, 0f, 0f), rot);

            var s = go.GetComponent<RailwaySignalController>();
            s.signalId = id;
            s.splineDistanceMeters = routeDist;
            s.protectedBlock = prot;
            s.nextBlock = next;
            s.junctionLink = junc;
            s.requiredJunctionRoute = dir;
            s.EvaluateSignal();
            return s;
        }

        private static void SampleChain(List<TrackSpline> chain, float dist, out Vector3 pos, out Quaternion rot)
        {
            float rem = dist;
            for (int i = 0; i < chain.Count; i++)
            {
                var sp = chain[i];
                if (rem <= sp.TotalLength || i == chain.Count - 1)
                {
                    sp.SampleAtDistance(Mathf.Clamp(rem, 0f, sp.TotalLength), out pos, out rot, out _);
                    return;
                }
                rem -= sp.TotalLength;
            }
            pos = Vector3.zero;
            rot = Quaternion.identity;
        }

        private static void CreateIntegratedRouteHUD(TrainController trainCtrl, TrainCameraController camCtrl, TrainInputController inputCtrl, RailwayMissionManager missionMgr)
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
            hud.missionManager = missionMgr;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top-Left Mission & Route Panel
            var topPanel = MakePanel("MissionRoutePanel", canvasGo.transform, new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(640f, 180f), new Color(0.05f, 0.08f, 0.13f, 0.86f));
            hud.trainNameText = MakeText("TrainName", topPanel.transform, font, 20, FontStyle.Bold, new Color(0.45f, 0.9f, 1f), new Vector2(16f, -12f), new Vector2(600f, 26f), "WAP-7 + 8 LHB Express");
            hud.routeNameText = MakeText("RouteName", topPanel.transform, font, 16, FontStyle.Bold, Color.white, new Vector2(16f, -40f), new Vector2(600f, 24f), "Route");
            hud.currentStationText = MakeText("CurrStn", topPanel.transform, font, 15, FontStyle.Normal, new Color(0.8f, 0.85f, 0.9f), new Vector2(16f, -68f), new Vector2(300f, 22f), "FROM: BNC");
            hud.nextStationText = MakeText("NextStn", topPanel.transform, font, 15, FontStyle.Bold, new Color(0.98f, 0.82f, 0.25f), new Vector2(320f, -68f), new Vector2(300f, 22f), "NEXT: BYPL");
            hud.distanceToStationText = MakeText("DistStn", topPanel.transform, font, 15, FontStyle.Normal, Color.white, new Vector2(16f, -94f), new Vector2(200f, 22f), "DIST: 0m");
            hud.journeyProgressText = MakeText("Progress", topPanel.transform, font, 15, FontStyle.Normal, new Color(0.75f, 0.95f, 0.8f), new Vector2(220f, -94f), new Vector2(400f, 22f), "PROGRESS: 0%");
            hud.signalAspectText = MakeText("Signal", topPanel.transform, font, 16, FontStyle.Bold, Color.green, new Vector2(16f, -120f), new Vector2(300f, 24f), "SIG: GREEN");
            hud.timetableStatusText = MakeText("Timetable", topPanel.transform, font, 15, FontStyle.Normal, Color.white, new Vector2(320f, -120f), new Vector2(300f, 24f), "SIM 08:00:00 | ON TIME");
            hud.stopGuidanceText = MakeText("StopGuidance", topPanel.transform, font, 15, FontStyle.Bold, new Color(1f, 0.88f, 0.35f), new Vector2(16f, -148f), new Vector2(608f, 24f), "PROCEED");

            // Bottom-Left Driving Telemetry Panel
            var botPanel = MakePanel("DriverTelemetryPanel", canvasGo.transform, new Vector2(0f, 0f), new Vector2(20f, 220f), new Vector2(460f, 200f), new Color(0.06f, 0.09f, 0.14f, 0.86f));
            hud.speedText = MakeText("SpeedText", botPanel.transform, font, 34, FontStyle.Bold, Color.white, new Vector2(16f, -12f), new Vector2(220f, 42f), "0 km/h");
            hud.speedLimitText = MakeText("LimitText", botPanel.transform, font, 18, FontStyle.Bold, new Color(0.98f, 0.78f, 0.2f), new Vector2(245f, -18f), new Vector2(200f, 28f), "LIMIT: 80 km/h");
            hud.throttleNotchText = MakeText("NotchText", botPanel.transform, font, 18, FontStyle.Bold, new Color(0.45f, 0.9f, 1f), new Vector2(16f, -62f), new Vector2(200f, 26f), "NOTCH: 0 / 8");
            hud.reverserText = MakeText("ReverserText", botPanel.transform, font, 18, FontStyle.Bold, Color.white, new Vector2(245f, -62f), new Vector2(200f, 26f), "REV: FORWARD");
            hud.brakeText = MakeText("BrakeText", botPanel.transform, font, 18, FontStyle.Normal, new Color(0.95f, 0.85f, 0.45f), new Vector2(16f, -94f), new Vector2(420f, 26f), "BRAKE: 25%");
            hud.brakePipeText = MakeText("BPText", botPanel.transform, font, 16, FontStyle.Normal, new Color(0.75f, 0.92f, 1f), new Vector2(16f, -126f), new Vector2(200f, 24f), "BP: 5.0 kg/cm²");
            hud.brakeCylinderText = MakeText("BCText", botPanel.transform, font, 16, FontStyle.Normal, new Color(1f, 0.78f, 0.55f), new Vector2(245f, -126f), new Vector2(200f, 24f), "BC: 0.0 kg/cm²");
            hud.statusText = MakeText("StatusText", botPanel.transform, font, 14, FontStyle.Normal, new Color(0.8f, 0.85f, 0.9f), new Vector2(16f, -158f), new Vector2(425f, 24f), "STATUS");

            // Overspeed & Mission Result Panels
            var warnPanel = MakePanel("OverspeedWarningBanner", canvasGo.transform, new Vector2(0.5f, 1f), new Vector2(-180f, -20f), new Vector2(360f, 48f), new Color(0.8f, 0.08f, 0.08f, 0.92f));
            hud.overspeedWarningObject = warnPanel;
            hud.overspeedWarningText = MakeText("OverspeedText", warnPanel.transform, font, 20, FontStyle.Bold, Color.white, new Vector2(16f, -10f), new Vector2(328f, 28f), "OVERSPEED!");
            warnPanel.SetActive(false);

            var resPanel = MakePanel("MissionResultPanel", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(-240f, 110f), new Vector2(480f, 220f), new Color(0.05f, 0.09f, 0.14f, 0.95f));
            hud.missionResultPanel = resPanel;
            hud.missionResultText = MakeText("MissionResultText", resPanel.transform, font, 18, FontStyle.Bold, Color.white, new Vector2(20f, -20f), new Vector2(440f, 180f), "MISSION COMPLETE");
            resPanel.SetActive(false);

            hud.RefreshHUD();
        }

        private static GameObject MakePanel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = bg;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static Text MakeText(string name, Transform parent, Font font, int size, FontStyle style, Color col, Vector2 pos, Vector2 rectSize, string txt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.text = txt;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = rectSize;
            return t;
        }
    }
}
