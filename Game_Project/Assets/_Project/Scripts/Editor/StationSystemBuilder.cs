using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.Camera;
using IndianRailSim.Input;
using IndianRailSim.Audio;
using IndianRailSim.Station;
using IndianRailSim.Signalling;
using IndianRailSim.Environment;

namespace IndianRailSim.Editor
{
    public static class StationSystemBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Station_Test.unity";
        private const string PrefabDir = "Assets/_Project/Prefabs/Station";
        private const string MatDir = "Assets/_Project/Materials/Station";
        private const string TrackMatDir = "Assets/_Project/Materials/Track";
        private const string Straight20mPath = "Assets/_Project/Prefabs/Track/Modules/Track_Straight_20m.prefab";
        private const string TurnoutLeftPath = "Assets/_Project/Prefabs/Track/Modules/Track_Turnout_Left.prefab";
        private const string Wap7PrefabPath = "Assets/_Project/Prefabs/Trains/WAP7_Passenger_Train.prefab";

        [MenuItem("IndianRailSim/Build Station_Test Scene & Run Validation")]
        public static void BuildAndValidateStation()
        {
            EnsureDirectories();
            var mats = CreateOrLoadMaterials();
            var prefabs = CreateAllPrefabs(mats);
            BuildStationTestScene(mats, prefabs);
            bool passed = RunStationValidationTests();

            if (!passed)
            {
                Debug.LogError("[StationValidation] One or more station validation tests FAILED.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[StationValidation] ALL 10 STATION & SIGNALLING TESTS PASSED.");
            }
        }

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(MatDir);
        }

        private static Dictionary<string, Material> CreateOrLoadMaterials()
        {
            var mats = new Dictionary<string, Material>();
            // Reuse existing Track materials
            mats["Platform"] = AssetDatabase.LoadAssetAtPath<Material>($"{TrackMatDir}/MAT_Track_Platform.mat");
            mats["Yellow"] = AssetDatabase.LoadAssetAtPath<Material>($"{TrackMatDir}/MAT_Track_SafetyYellow.mat");
            mats["Concrete"] = AssetDatabase.LoadAssetAtPath<Material>($"{TrackMatDir}/MAT_Track_ConcreteSleeper.mat");
            mats["Fastener"] = AssetDatabase.LoadAssetAtPath<Material>($"{TrackMatDir}/MAT_Track_Fastener.mat");
            mats["Ground"] = AssetDatabase.LoadAssetAtPath<Material>($"{TrackMatDir}/MAT_Track_Ground.mat");
            mats["Rail"] = AssetDatabase.LoadAssetAtPath<Material>($"{TrackMatDir}/MAT_Track_RailSteel.mat");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material GetOrCreate(string name, Color color, float metallic, float smooth, Color? emission = null)
            {
                string path = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(urpLit);
                    AssetDatabase.CreateAsset(m, path);
                }
                m.shader = urpLit;
                m.color = color;
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Smoothness", smooth);
                m.enableInstancing = true;
                if (emission.HasValue)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission.Value);
                }
                EditorUtility.SetDirty(m);
                return m;
            }

            mats["BuildingWall"] = GetOrCreate("MAT_Station_BuildingWall", new Color(0.88f, 0.84f, 0.76f), 0.05f, 0.35f);
            mats["BuildingAccent"] = GetOrCreate("MAT_Station_Terracotta", new Color(0.68f, 0.24f, 0.18f), 0.05f, 0.40f);
            mats["Glass"] = GetOrCreate("MAT_Station_Glass", new Color(0.18f, 0.32f, 0.42f), 0.1f, 0.88f);
            mats["SignalOff"] = GetOrCreate("MAT_Signal_Off", new Color(0.08f, 0.08f, 0.08f), 0.1f, 0.3f);
            mats["SignalRed"] = GetOrCreate("MAT_Signal_RedOn", Color.red, 0f, 0.8f, Color.red * 3.5f);
            mats["SignalYellow"] = GetOrCreate("MAT_Signal_YellowOn", new Color(1f, 0.78f, 0f), 0f, 0.8f, new Color(1f, 0.78f, 0f) * 3.2f);
            mats["SignalGreen"] = GetOrCreate("MAT_Signal_GreenOn", new Color(0.1f, 1f, 0.25f), 0f, 0.8f, new Color(0.1f, 1f, 0.25f) * 3.2f);
            mats["LightEmit"] = GetOrCreate("MAT_Station_LightEmit", Color.white, 0f, 0.9f, new Color(1f, 0.94f, 0.80f) * 2.2f);
            mats["LEDBoard"] = GetOrCreate("MAT_Station_LEDBoard", new Color(0.05f, 0.12f, 0.05f), 0f, 0.8f, new Color(1f, 0.55f, 0.1f) * 1.6f);
            mats["Road"] = GetOrCreate("MAT_Env_RoadAsphalt", new Color(0.16f, 0.16f, 0.17f), 0.05f, 0.28f);
            mats["TreeTrunk"] = GetOrCreate("MAT_Env_TreeTrunk", new Color(0.32f, 0.22f, 0.14f), 0f, 0.2f);
            mats["TreeLeaves"] = GetOrCreate("MAT_Env_TreeLeaves", new Color(0.16f, 0.42f, 0.14f), 0f, 0.25f);
            mats["OHESteel"] = GetOrCreate("MAT_Env_OHE_Galvanized", new Color(0.62f, 0.65f, 0.68f), 0.75f, 0.55f);
            mats["Cabinet"] = GetOrCreate("MAT_Env_Cabinet", new Color(0.72f, 0.74f, 0.72f), 0.35f, 0.45f);

            AssetDatabase.SaveAssets();
            return mats;
        }

        private static Dictionary<string, GameObject> CreateAllPrefabs(Dictionary<string, Material> mats)
        {
            var prefabs = new Dictionary<string, GameObject>();

            // 1. Station Main Building
            var bldg = new GameObject("Station_Main_Building");
            AddCube("Main_Concourse", bldg.transform, new Vector3(0f, 3.2f, 0f), new Vector3(12f, 6.4f, 36f), mats["BuildingWall"]);
            AddCube("Entrance_Portico", bldg.transform, new Vector3(7.2f, 2.5f, 0f), new Vector3(4.5f, 5.0f, 12f), mats["BuildingAccent"]);
            AddCube("Ticket_Counter_Hall", bldg.transform, new Vector3(0f, 2.0f, 11f), new Vector3(10f, 4.0f, 10f), mats["BuildingWall"]);
            AddCube("Waiting_Area_Wing", bldg.transform, new Vector3(0f, 2.0f, -11f), new Vector3(10f, 4.0f, 10f), mats["BuildingWall"]);
            AddCube("Station_NameBoard_Platform", bldg.transform, new Vector3(-6.1f, 5.2f, 0f), new Vector3(0.2f, 1.4f, 9.0f), mats["Yellow"]);
            AddCube("Station_NameBoard_Entrance", bldg.transform, new Vector3(9.55f, 4.4f, 0f), new Vector3(0.2f, 1.2f, 8.0f), mats["Yellow"]);
            AddCube("Entrance_Glass_Facade", bldg.transform, new Vector3(6.05f, 2.2f, 0f), new Vector3(0.15f, 3.2f, 8.0f), mats["Glass"]);
            var bldgLightGo = new GameObject("Building_Light");
            bldgLightGo.transform.SetParent(bldg.transform, false);
            bldgLightGo.transform.localPosition = new Vector3(-7.0f, 4.8f, 0f);
            var bl = bldgLightGo.AddComponent<Light>();
            bl.type = LightType.Point;
            bl.range = 28f;
            bl.intensity = 4f;
            bl.color = new Color(1f, 0.94f, 0.80f);
            bl.enabled = false;
            prefabs["StationBuilding"] = SavePrefab(bldg, $"{PrefabDir}/Station_Main_Building.prefab");

            // 2. Foot Overbridge (FOB)
            var fob = new GameObject("Station_Foot_Overbridge");
            AddCube("FOB_Span", fob.transform, new Vector3(0f, 6.4f, 0f), new Vector3(24f, 0.35f, 3.2f), mats["Fastener"]);
            AddCube("FOB_Roof", fob.transform, new Vector3(0f, 8.8f, 0f), new Vector3(24f, 0.15f, 3.6f), mats["Concrete"]);
            AddCube("FOB_Staircase_Right", fob.transform, new Vector3(6.5f, 3.9f, 5.5f), new Vector3(2.8f, 0.3f, 11f), mats["Concrete"], Quaternion.Euler(26f, 0f, 0f));
            AddCube("FOB_Staircase_Left", fob.transform, new Vector3(-6.5f, 3.9f, -5.5f), new Vector3(2.8f, 0.3f, 11f), mats["Concrete"], Quaternion.Euler(-26f, 0f, 0f));
            AddCube("FOB_Pillar_R", fob.transform, new Vector3(6.5f, 3.2f, 0f), new Vector3(0.45f, 6.4f, 0.45f), mats["OHESteel"]);
            AddCube("FOB_Pillar_L", fob.transform, new Vector3(-6.5f, 3.2f, 0f), new Vector3(0.45f, 6.4f, 0.45f), mats["OHESteel"]);
            prefabs["FOB"] = SavePrefab(fob, $"{PrefabDir}/Station_Foot_Overbridge.prefab");

            // 3. Configurable Platform Prefab
            var pfGo = new GameObject("Station_Platform_Module");
            var pf = pfGo.AddComponent<RailwayPlatform>();
            pf.concreteMat = mats["Platform"];
            pf.yellowSafetyMat = mats["Yellow"];
            pf.copingEdgeMat = mats["Concrete"];
            pf.metalMat = mats["Fastener"];
            pf.shelterRoofMat = mats["Concrete"];
            pf.benchMat = mats["BuildingAccent"];
            pf.lightEmitMat = mats["LightEmit"];
            pf.ledDisplayMat = mats["LEDBoard"];
            pf.RebuildPlatform(PlatformLengthPreset.Length400m);
            prefabs["Platform"] = SavePrefab(pfGo, $"{PrefabDir}/Station_Platform_Module.prefab");

            // 4. Signals (2, 3, 4 Aspect)
            prefabs["Signal2"] = CreateSignalPrefab("Signal_2Aspect", SignalAspectType.TwoAspect, mats);
            prefabs["Signal3"] = CreateSignalPrefab("Signal_3Aspect", SignalAspectType.ThreeAspect, mats);
            prefabs["Signal4"] = CreateSignalPrefab("Signal_4Aspect", SignalAspectType.FourAspect, mats);

            // 5. Level Crossing Gate
            var lcGo = new GameObject("Level_Crossing_Gate");
            var lc = lcGo.AddComponent<LevelCrossingController>();
            AddCube("Crossing_Road", lcGo.transform, new Vector3(0f, 0.04f, 0f), new Vector3(44f, 0.08f, 8.5f), mats["Road"]);
            AddCube("Road_Marking_L", lcGo.transform, new Vector3(-4.5f, 0.09f, 0f), new Vector3(0.4f, 0.02f, 8.2f), mats["Yellow"]);
            AddCube("Road_Marking_R", lcGo.transform, new Vector3(4.5f, 0.09f, 0f), new Vector3(0.4f, 0.02f, 8.2f), mats["Yellow"]);
            AddCube("Warning_Sign_L", lcGo.transform, new Vector3(-6.2f, 1.8f, -5.2f), new Vector3(0.15f, 0.9f, 0.9f), mats["Yellow"]);
            AddCube("Warning_Sign_R", lcGo.transform, new Vector3(6.2f, 1.8f, 5.2f), new Vector3(0.15f, 0.9f, 0.9f), mats["Yellow"]);
            var wlL = AddCube("Warning_Light_L", lcGo.transform, new Vector3(-4.2f, 2.8f, -4.6f), new Vector3(0.35f, 0.35f, 0.35f), mats["SignalRed"]);
            var wlR = AddCube("Warning_Light_R", lcGo.transform, new Vector3(4.2f, 2.8f, 4.6f), new Vector3(0.35f, 0.35f, 0.35f), mats["SignalRed"]);
            AddCube("Gate_Post_L", lcGo.transform, new Vector3(-4.0f, 0.7f, -4.6f), new Vector3(0.3f, 1.4f, 0.3f), mats["Fastener"]);
            AddCube("Gate_Post_R", lcGo.transform, new Vector3(4.0f, 0.7f, 4.6f), new Vector3(0.3f, 1.4f, 0.3f), mats["Fastener"]);

            var armLPivot = new GameObject("Left_Barrier_Pivot");
            armLPivot.transform.SetParent(lcGo.transform, false);
            armLPivot.transform.localPosition = new Vector3(-4.0f, 1.2f, -4.6f);
            AddCube("Barrier_Arm_L", armLPivot.transform, new Vector3(2.1f, 0f, 0f), new Vector3(4.2f, 0.12f, 0.12f), mats["Yellow"]);

            var armRPivot = new GameObject("Right_Barrier_Pivot");
            armRPivot.transform.SetParent(lcGo.transform, false);
            armRPivot.transform.localPosition = new Vector3(4.0f, 1.2f, 4.6f);
            AddCube("Barrier_Arm_R", armRPivot.transform, new Vector3(-2.1f, 0f, 0f), new Vector3(4.2f, 0.12f, 0.12f), mats["Yellow"]);

            var bellSrc = lcGo.AddComponent<AudioSource>();
            bellSrc.spatialBlend = 1f;
            bellSrc.maxDistance = 120f;
            bellSrc.loop = true;
            bellSrc.playOnAwake = false;

            lc.leftBarrierArm = armLPivot.transform;
            lc.rightBarrierArm = armRPivot.transform;
            lc.warningLightLeft = wlL;
            lc.warningLightRight = wlR;
            lc.crossingBellAudio = bellSrc;
            prefabs["LevelCrossing"] = SavePrefab(lcGo, $"{PrefabDir}/Level_Crossing_Gate.prefab");

            // 6. Scenery & OHE Prefabs
            var ohe = new GameObject("Env_OHE_Mast");
            AddCube("Mast_Post", ohe.transform, new Vector3(2.8f, 3.6f, 0f), new Vector3(0.22f, 7.2f, 0.22f), mats["OHESteel"]);
            AddCube("Cantilever_Arm", ohe.transform, new Vector3(1.4f, 5.7f, 0f), new Vector3(3.0f, 0.12f, 0.12f), mats["OHESteel"]);
            AddCube("Contact_Wire_50m", ohe.transform, new Vector3(0f, 5.5f, 25f), new Vector3(0.03f, 0.03f, 50f), mats["OHESteel"]);
            prefabs["OHE"] = SavePrefab(ohe, $"{PrefabDir}/Env_OHE_Mast.prefab");

            var wall = new GameObject("Env_Boundary_Wall");
            AddCube("Wall_Panel_20m", wall.transform, new Vector3(0f, 1.0f, 10f), new Vector3(0.25f, 2.0f, 20f), mats["Concrete"]);
            prefabs["BoundaryWall"] = SavePrefab(wall, $"{PrefabDir}/Env_Boundary_Wall.prefab");

            var tree = new GameObject("Env_Tree");
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            trunk.transform.localScale = new Vector3(0.45f, 2.0f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = mats["TreeTrunk"];
            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Canopy";
            crown.transform.SetParent(tree.transform, false);
            crown.transform.localPosition = new Vector3(0f, 5.0f, 0f);
            crown.transform.localScale = new Vector3(3.6f, 3.2f, 3.6f);
            crown.GetComponent<Renderer>().sharedMaterial = mats["TreeLeaves"];
            prefabs["Tree"] = SavePrefab(tree, $"{PrefabDir}/Env_Tree.prefab");

            var cab = new GameObject("Env_Equipment_Cabinet");
            AddCube("Signal_Relay_Box", cab.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.1f, 1.7f, 0.9f), mats["Cabinet"]);
            prefabs["Cabinet"] = SavePrefab(cab, $"{PrefabDir}/Env_Equipment_Cabinet.prefab");

            var house = new GameObject("Env_Small_Building");
            AddCube("Structure", house.transform, new Vector3(0f, 2.2f, 0f), new Vector3(8f, 4.4f, 10f), mats["BuildingWall"]);
            AddCube("Roof", house.transform, new Vector3(0f, 4.55f, 0f), new Vector3(8.4f, 0.3f, 10.4f), mats["BuildingAccent"]);
            prefabs["SmallBuilding"] = SavePrefab(house, $"{PrefabDir}/Env_Small_Building.prefab");

            return prefabs;
        }

        private static GameObject CreateSignalPrefab(string name, SignalAspectType type, Dictionary<string, Material> mats)
        {
            var go = new GameObject(name);
            var sig = go.AddComponent<RailwaySignalController>();
            sig.aspectType = type;
            sig.offMaterial = mats["SignalOff"];
            sig.redOnMaterial = mats["SignalRed"];
            sig.yellowOnMaterial = mats["SignalYellow"];
            sig.greenOnMaterial = mats["SignalGreen"];

            AddCube("Signal_Pole", go.transform, new Vector3(0f, 2.8f, 0f), new Vector3(0.18f, 5.6f, 0.18f), mats["OHESteel"]);
            AddCube("Signal_ID_Board", go.transform, new Vector3(0f, 2.0f, -0.14f), new Vector3(0.55f, 0.30f, 0.05f), mats["Yellow"]);

            float housingH = type == SignalAspectType.FourAspect ? 1.5f : (type == SignalAspectType.ThreeAspect ? 1.15f : 0.8f);
            AddCube("Aspect_Housing", go.transform, new Vector3(0f, 4.9f, 0f), new Vector3(0.45f, housingH, 0.38f), mats["SignalOff"]);

            sig.redLamp = CreateLamp("Lamp_Red", go.transform, new Vector3(0f, 4.55f, -0.20f), mats["SignalRed"]);
            if (type == SignalAspectType.TwoAspect)
            {
                sig.greenLamp = CreateLamp("Lamp_Green", go.transform, new Vector3(0f, 5.10f, -0.20f), mats["SignalOff"]);
            }
            else if (type == SignalAspectType.ThreeAspect)
            {
                sig.yellowLampTop = CreateLamp("Lamp_Yellow", go.transform, new Vector3(0f, 4.90f, -0.20f), mats["SignalOff"]);
                sig.greenLamp = CreateLamp("Lamp_Green", go.transform, new Vector3(0f, 5.25f, -0.20f), mats["SignalOff"]);
            }
            else
            {
                sig.yellowLampBottom = CreateLamp("Lamp_Yellow_Bottom", go.transform, new Vector3(0f, 4.80f, -0.20f), mats["SignalOff"]);
                sig.greenLamp = CreateLamp("Lamp_Green", go.transform, new Vector3(0f, 5.08f, -0.20f), mats["SignalOff"]);
                sig.yellowLampTop = CreateLamp("Lamp_Yellow_Top", go.transform, new Vector3(0f, 5.36f, -0.20f), mats["SignalOff"]);
            }

            return SavePrefab(go, $"{PrefabDir}/{name}.prefab");
        }

        private static Renderer CreateLamp(string name, Transform parent, Vector3 pos, Material mat)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = name;
            s.transform.SetParent(parent, false);
            s.transform.localPosition = pos;
            s.transform.localScale = new Vector3(0.24f, 0.24f, 0.12f);
            var r = s.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            return r;
        }

        private static GameObject AddCube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject SavePrefab(GameObject go, string path)
        {
            var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved;
        }

        private static void BuildStationTestScene(Dictionary<string, Material> mats, Dictionary<string, GameObject> prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(80f, 1f, 140f);
            ground.transform.position = new Vector3(0f, 0f, 450f);
            ground.GetComponent<Renderer>().sharedMaterial = mats["Ground"];

            // Track Layout: 0..640m straight, 640..670m TurnoutLeft, 670..1010m straight
            var trackRoot = new GameObject("Track_System");
            var straightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Straight20mPath);
            var turnoutPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurnoutLeftPath);

            var mainSplines = new List<TrackSpline>();
            for (int i = 0; i < 32; i++) // 0..640m
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(straightPrefab, trackRoot.transform);
                st.name = $"Main_Straight_{i + 1:00}";
                st.transform.position = new Vector3(0f, 0f, i * 20f);
                mainSplines.Add(st.GetComponent<TrackSpline>());
            }

            var turnout = (GameObject)PrefabUtility.InstantiatePrefab(turnoutPrefab, trackRoot.transform);
            turnout.name = "Station_Exit_Turnout";
            turnout.transform.position = new Vector3(0f, 0f, 640f);
            var junction = turnout.GetComponent<TrackJunction>();
            mainSplines[mainSplines.Count - 1].endJunction = junction;

            var postSplines = new List<TrackSpline>();
            for (int i = 0; i < 17; i++) // 670..1010m
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(straightPrefab, trackRoot.transform);
                st.name = $"Departure_Straight_{i + 1:00}";
                st.transform.position = new Vector3(0f, 0f, 670f + i * 20f);
                postSplines.Add(st.GetComponent<TrackSpline>());
            }

            // Station + Platforms (400m Platform 1 on main line at Z=140m..540m, plus 200m Platform 2)
            var stationGo = new GameObject("Bengaluru_Cant_Station");
            var stationCtrl = stationGo.AddComponent<RailwayStationController>();
            stationCtrl.stationZoneStartMeters = 120f;
            stationCtrl.stationZoneEndMeters = 560f;

            var pf1Go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["Platform"], stationGo.transform);
            pf1Go.name = "Platform_1_400m";
            var pf1 = pf1Go.GetComponent<RailwayPlatform>();
            pf1.platformNumber = 1;
            pf1.alignedSpline = mainSplines[7]; // Z = 140m
            pf1.splineStartDistanceMeters = 0f;
            pf1.sideSign = 1f;
            pf1.RebuildPlatform(PlatformLengthPreset.Length400m);
            stationCtrl.platforms.Add(pf1);

            var pf2Go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["Platform"], stationGo.transform);
            pf2Go.name = "Platform_2_200m";
            var pf2 = pf2Go.GetComponent<RailwayPlatform>();
            pf2.platformNumber = 2;
            pf2.alignedSpline = mainSplines[10]; // Z = 200m
            pf2.splineStartDistanceMeters = 0f;
            pf2.sideSign = -1f;
            pf2.RebuildPlatform(PlatformLengthPreset.Length200m);
            stationCtrl.platforms.Add(pf2);

            var bldgGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["StationBuilding"], stationGo.transform);
            bldgGo.transform.position = new Vector3(14f, 0f, 340f);
            stationCtrl.stationLights.AddRange(bldgGo.GetComponentsInChildren<Light>(true));

            var fobGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["FOB"], stationGo.transform);
            fobGo.transform.position = new Vector3(0f, 0f, 310f);

            // Block Sections & Signals
            var sigRoot = new GameObject("Signalling_System");
            var blkApproach = CreateBlock("Block_Approach", sigRoot.transform, mainSplines.GetRange(0, 7));
            var blkPlatform = CreateBlock("Block_Platform1", sigRoot.transform, mainSplines.GetRange(7, 20));
            var blkExitMain = CreateBlock("Block_Exit_Main", sigRoot.transform, new List<TrackSpline> { junction.mainBranch }, junction, TurnoutDirection.Main);
            var blkExitDiv = CreateBlock("Block_Exit_Diverging", sigRoot.transform, new List<TrackSpline> { junction.divergingBranch }, junction, TurnoutDirection.Diverging);
            var blkDep = CreateBlock("Block_Departure", sigRoot.transform, postSplines);

            SpawnSignal(prefabs["Signal4"], "S-01_Home", sigRoot.transform, new Vector3(2.4f, 0f, 130f), mainSplines[6], blkPlatform, blkExitMain, blkDep);
            SpawnSignal(prefabs["Signal3"], "S-02_Starter_Main", sigRoot.transform, new Vector3(2.4f, 0f, 625f), mainSplines[31], blkExitMain, blkDep, null, junction, TurnoutDirection.Main);
            SpawnSignal(prefabs["Signal2"], "S-03_Starter_Loop", sigRoot.transform, new Vector3(-2.4f, 0f, 625f), mainSplines[31], blkExitDiv, null, null, junction, TurnoutDirection.Diverging);

            // Level Crossing at Z = 760m
            var lcGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["LevelCrossing"]);
            lcGo.transform.position = new Vector3(0f, 0f, 760f);
            var lc = lcGo.GetComponent<LevelCrossingController>();
            lc.crossingSpline = postSplines[4];
            lc.crossingRouteDistanceMeters = 760f;

            // Environment Scenery (OHE masts, boundary walls, trees, cabinets, buildings)
            var envRoot = new GameObject("Environment_Scenery");
            for (float z = 0f; z < 950f; z += 50f)
            {
                var ohe = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["OHE"], envRoot.transform);
                ohe.transform.position = new Vector3(0f, 0f, z);
            }
            for (float z = 0f; z < 900f; z += 40f)
            {
                var tL = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["Tree"], envRoot.transform);
                tL.transform.position = new Vector3(-22f, 0f, z + 10f);
                var cab = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["Cabinet"], envRoot.transform);
                cab.transform.position = new Vector3(3.2f, 0f, z + 5f);
            }
            for (float z = 0f; z < 900f; z += 20f)
            {
                var wallL = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["BoundaryWall"], envRoot.transform);
                wallL.transform.position = new Vector3(-16f, 0f, z);
            }
            var sb1 = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["SmallBuilding"], envRoot.transform);
            sb1.transform.position = new Vector3(-26f, 0f, 740f);

            var envCtrl = envRoot.AddComponent<StationEnvironmentController>();
            envCtrl.sunLight = sun;
            envCtrl.stationController = stationCtrl;

            // WAP-7 + 8 LHB Train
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
            var trainCtrl = trainGo.AddComponent<TrainController>();
            var inputCtrl = trainGo.AddComponent<TrainInputController>();
            var camCtrl = trainGo.AddComponent<TrainCameraController>();

            inputCtrl.trainController = trainCtrl;
            inputCtrl.cameraController = camCtrl;
            camCtrl.trainController = trainCtrl;
            camCtrl.inputController = inputCtrl;

            trainCtrl.CacheComponents();
            formationCtrl.SetTrainModelRoot(trainGo.transform);
            moveCtrl.SetTrackRoute(mainSplines[0], 220f);
            moveCtrl.PlaceVehiclesOnSplineRoute(couplingCtrl.Vehicles);

            stationCtrl.trackedTrain = trainCtrl;
            stationCtrl.trainAudio = audioCtrl;
            lc.trackedTrain = trainCtrl;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<UnityEngine.Camera>();
            camCtrl.SnapNow();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[StationValidation] Saved {ScenePath} (RouteLength={moveCtrl.TotalRouteLength:F2}m).");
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

        private static RailwaySignalController SpawnSignal(GameObject prefab, string id, Transform parent, Vector3 pos, TrackSpline spline, RailwayBlockSection prot, RailwayBlockSection next, RailwayBlockSection far = null, TrackJunction junc = null, TurnoutDirection dir = TurnoutDirection.Main)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = id;
            go.transform.position = pos;
            var s = go.GetComponent<RailwaySignalController>();
            s.signalId = id;
            s.owningSpline = spline;
            s.protectedBlock = prot;
            s.nextBlock = next;
            s.farBlock = far;
            s.junctionLink = junc;
            s.requiredJunctionRoute = dir;
            s.EvaluateSignal();
            return s;
        }

        private static bool RunStationValidationTests()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var station = Object.FindFirstObjectByType<RailwayStationController>();
            var train = Object.FindFirstObjectByType<TrainController>();
            var env = Object.FindFirstObjectByType<StationEnvironmentController>();
            var lc = Object.FindFirstObjectByType<LevelCrossingController>();
            var junction = Object.FindFirstObjectByType<TrackJunction>();

            train.CacheComponents();
            train.formationController.InitializeFormation();
            var startSpline = GameObject.Find("Main_Straight_01")?.GetComponent<TrackSpline>();
            train.movementController.SetTrackRoute(startSpline, 220f);
            train.movementController.PlaceVehiclesOnSplineRoute(train.couplingController.Vehicles);

            bool passed = true;

            // Test 1: Station building loads correctly
            bool s1 = station != null && GameObject.Find("Station_Main_Building") != null && GameObject.Find("Station_Foot_Overbridge") != null;
            Debug.Log($"[Station Test 1 - Building & FOB Load] {(s1 ? "PASS" : "FAIL")}");
            passed &= s1;

            // Test 2: Platform aligns with railway track
            var pf1 = station.platforms[0];
            pf1.alignedSpline.SampleAtDistance(pf1.splineStartDistanceMeters, out Vector3 spPos, out _, out _);
            bool s2 = Vector3.Distance(pf1.transform.position, spPos) < 0.05f && Mathf.Abs(pf1.trackEdgeOffsetMeters - 1.65f) < 0.05f;
            Debug.Log($"[Station Test 2 - Platform Track Alignment] {(s2 ? "PASS" : "FAIL")} | PosDelta:{Vector3.Distance(pf1.transform.position, spPos):F4}m");
            passed &= s2;

            // Test 3: All platform lengths (200m, 400m, 600m)
            pf1.RebuildPlatform(PlatformLengthPreset.Length200m);
            bool l200 = Mathf.Abs(pf1.ActualLengthMeters - 200f) < 0.01f;
            pf1.RebuildPlatform(PlatformLengthPreset.Length600m);
            bool l600 = Mathf.Abs(pf1.ActualLengthMeters - 600f) < 0.01f;
            pf1.RebuildPlatform(PlatformLengthPreset.Length400m);
            bool l400 = Mathf.Abs(pf1.ActualLengthMeters - 400f) < 0.01f;
            bool s3 = l200 && l400 && l600;
            Debug.Log($"[Station Test 3 - Platform Lengths 200/400/600m] {(s3 ? "PASS" : "FAIL")}");
            passed &= s3;

            // Test 4: Signal aspects change correctly (Green, DoubleYellow, Yellow, Red)
            var homeSig = GameObject.Find("S-01_Home").GetComponent<RailwaySignalController>();
            homeSig.protectedBlock.ForceClear();
            homeSig.nextBlock.ForceClear();
            homeSig.farBlock.ForceClear();
            bool g = homeSig.EvaluateSignal() == SignalAspect.Green;
            homeSig.farBlock.TryEnterBlock(train);
            bool dy = homeSig.EvaluateSignal() == SignalAspect.DoubleYellow;
            homeSig.farBlock.ForceClear();
            homeSig.nextBlock.TryEnterBlock(train);
            bool y = homeSig.EvaluateSignal() == SignalAspect.Yellow;
            homeSig.nextBlock.ForceClear();
            homeSig.protectedBlock.TryEnterBlock(train);
            bool r = homeSig.EvaluateSignal() == SignalAspect.Red;
            homeSig.protectedBlock.ForceClear();
            bool s4 = g && dy && y && r;
            Debug.Log($"[Station Test 4 - Signal Aspects (G/DY/Y/R)] {(s4 ? "PASS" : "FAIL")} | G:{g}, DY:{dy}, Y:{y}, R:{r}");
            passed &= s4;

            // Test 5: Occupied block prevents another train from proceeding
            var dummyTrainGo = new GameObject("Second_Train_Dummy");
            var dummyTrain = dummyTrainGo.AddComponent<TrainController>();
            homeSig.protectedBlock.TryEnterBlock(train);
            bool blocked = !homeSig.CanProceed(dummyTrain) && !homeSig.protectedBlock.CanTrainEnter(dummyTrain);
            homeSig.protectedBlock.ForceClear();
            Object.DestroyImmediate(dummyTrainGo);
            Debug.Log($"[Station Test 5 - Occupied Block Protection] {(blocked ? "PASS" : "FAIL")}");
            passed &= blocked;

            // Test 6: Junction switching works with signal logic
            var mainSig = GameObject.Find("S-02_Starter_Main").GetComponent<RailwaySignalController>();
            var divSig = GameObject.Find("S-03_Starter_Loop").GetComponent<RailwaySignalController>();
            junction.activeRoute = TurnoutDirection.Main;
            bool mOpen = mainSig.EvaluateSignal() == SignalAspect.Green && divSig.EvaluateSignal() == SignalAspect.Red;
            junction.activeRoute = TurnoutDirection.Diverging;
            bool dOpen = mainSig.EvaluateSignal() == SignalAspect.Red && divSig.EvaluateSignal() == SignalAspect.Green;
            junction.activeRoute = TurnoutDirection.Main;
            bool s6 = mOpen && dOpen;
            Debug.Log($"[Station Test 6 - Junction & Signal Interlock] {(s6 ? "PASS" : "FAIL")} | MainOpen:{mOpen}, DivOpen:{dOpen}");
            passed &= s6;

            // Test 7 & 8: Level crossing approach detection + barrier lower/raise
            lc.StepCrossing(0.1f, 300f, 210f);
            bool openInitially = lc.State == CrossingState.Open && !lc.WarningLightsActive;
            for (int i = 0; i < 60; i++) lc.StepCrossing(0.05f, 650f, 210f); // Approaching 760m crossing
            bool lowered = lc.State == CrossingState.Closed && lc.WarningLightsActive && lc.BellActive && lc.CurrentBarrierAngleZ < 1f;
            for (int i = 0; i < 60; i++) lc.StepCrossing(0.05f, 1020f, 210f); // Tail at 810m > 785m cleared
            bool raised = lc.State == CrossingState.Open && !lc.WarningLightsActive && !lc.BellActive && lc.CurrentBarrierAngleZ > 80f;
            Debug.Log($"[Station Test 7 - Crossing Detection] {(openInitially && lowered ? "PASS" : "FAIL")}");
            Debug.Log($"[Station Test 8 - Barrier Lower & Raise] {(lowered && raised ? "PASS" : "FAIL")} | AngleClosed->Open:{raised}");
            passed &= openInitially && lowered && raised;

            // Test 9: Night lighting works
            env.ApplyTimeOfDay(TimeOfDayPreset.Night);
            bool nightOn = station.NightLightsEnabled && RenderSettings.fog;
            env.ApplyTimeOfDay(TimeOfDayPreset.Day);
            bool dayOff = !station.NightLightsEnabled;
            bool s9 = nightOn && dayOff;
            Debug.Log($"[Station Test 9 - Night Lighting & Atmosphere] {(s9 ? "PASS" : "FAIL")}");
            passed &= s9;

            // Test 10: Existing train physics remains functional on station track
            train.SetReverser(ReverserState.Forward);
            train.SetBrake(0f);
            train.SetThrottleNotch(8);
            for (int i = 0; i < 200; i++) train.StepSimulation(0.02f);
            bool s10 = train.SpeedKmh > 5f && train.movementController.LeadDistanceMeters > 220f;
            Debug.Log($"[Station Test 10 - Train Physics on Station Track] {(s10 ? "PASS" : "FAIL")} | Speed:{train.SpeedKmh:F2} km/h, Dist:{train.movementController.LeadDistanceMeters:F2}m");
            passed &= s10;

            return passed;
        }
    }
}
