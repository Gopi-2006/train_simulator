using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.Camera;
using IndianRailSim.Input;
using IndianRailSim.Audio;
using IndianRailSim.OHE;

namespace IndianRailSim.Editor
{
    public static class OHESystemBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/OHE_Test.unity";
        private const string PrefabDir = "Assets/_Project/Prefabs/OHE";
        private const string MatDir = "Assets/_Project/Materials/OHE";
        private const string Straight20mPath = "Assets/_Project/Prefabs/Track/Modules/Track_Straight_20m.prefab";
        private const string Double20mPath = "Assets/_Project/Prefabs/Track/Modules/Track_Double_20m.prefab";
        private const string TurnoutLeftPath = "Assets/_Project/Prefabs/Track/Modules/Track_Turnout_Left.prefab";
        private const string CurveR300Path = "Assets/_Project/Prefabs/Track/Modules/Track_Curve_R300_15deg.prefab";
        private const string Wap7PrefabPath = "Assets/_Project/Prefabs/Trains/WAP7_Passenger_Train.prefab";
        private const string GroundMatPath = "Assets/_Project/Materials/Track/MAT_Track_Ground.mat";

        [MenuItem("IndianRailSim/Build OHE_Test Scene")]
        public static void BuildOHEAssetsAndScene()
        {
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(MatDir);

            var mats = CreateOrLoadMaterials();
            var prefabs = CreateAllOHEPrefabs(mats);
            BuildOHETestScene(mats, prefabs);
        }

        private static Dictionary<string, Material> CreateOrLoadMaterials()
        {
            var mats = new Dictionary<string, Material>();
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

            mats["Steel"] = GetOrCreate("MAT_OHE_GalvanizedSteel", new Color(0.62f, 0.65f, 0.68f), 0.78f, 0.58f);
            mats["Copper"] = GetOrCreate("MAT_OHE_ContactCopper", new Color(0.76f, 0.42f, 0.22f), 0.90f, 0.72f);
            mats["Insulator"] = GetOrCreate("MAT_OHE_InsulatorPorcelain", new Color(0.38f, 0.14f, 0.08f), 0.05f, 0.82f);
            mats["Concrete"] = GetOrCreate("MAT_OHE_Foundation", new Color(0.55f, 0.56f, 0.54f), 0.02f, 0.25f);
            mats["Marker"] = GetOrCreate("MAT_OHE_NeutralMarker", new Color(0.95f, 0.78f, 0.05f), 0.1f, 0.65f, new Color(0.95f, 0.78f, 0.05f) * 0.45f);
            mats["Feeder"] = GetOrCreate("MAT_OHE_FeederEquip", new Color(0.32f, 0.36f, 0.38f), 0.55f, 0.48f);
            mats["Ground"] = AssetDatabase.LoadAssetAtPath<Material>(GroundMatPath);

            AssetDatabase.SaveAssets();
            return mats;
        }

        private static Dictionary<string, GameObject> CreateAllOHEPrefabs(Dictionary<string, Material> mats)
        {
            var prefabs = new Dictionary<string, GameObject>();

            // 1. Single-Track OHE Mast (Cantilever + Registration arm + Insulators + Bracket + Mast ID)
            var single = new GameObject("OHE_Mast_Single");
            AddCube("Foundation", single.transform, new Vector3(2.85f, 0.25f, 0f), new Vector3(0.65f, 0.5f, 0.65f), mats["Concrete"]);
            AddCube("Mast_HBeam", single.transform, new Vector3(2.85f, 3.8f, 0f), new Vector3(0.20f, 7.6f, 0.20f), mats["Steel"]);
            AddCube("Top_Bracket", single.transform, new Vector3(2.70f, 6.75f, 0f), new Vector3(0.35f, 0.15f, 0.22f), mats["Steel"]);
            AddCube("Cantilever_Arm", single.transform, new Vector3(1.35f, 6.35f, 0f), new Vector3(3.0f, 0.09f, 0.09f), mats["Steel"], Quaternion.Euler(0f, 0f, 14f));
            AddCube("Registration_Arm", single.transform, new Vector3(1.10f, 5.55f, 0f), new Vector3(2.4f, 0.07f, 0.07f), mats["Steel"]);
            AddCube("Insulator_Top", single.transform, new Vector3(2.35f, 6.65f, 0f), new Vector3(0.45f, 0.18f, 0.18f), mats["Insulator"]);
            AddCube("Insulator_Stay", single.transform, new Vector3(2.35f, 5.55f, 0f), new Vector3(0.45f, 0.18f, 0.18f), mats["Insulator"]);
            AddCube("Mast_ID_Board", single.transform, new Vector3(2.85f, 3.2f, -0.14f), new Vector3(0.35f, 0.50f, 0.04f), mats["Marker"]);
            prefabs["MastSingle"] = SavePrefab(single, $"{PrefabDir}/OHE_Mast_Single.prefab");

            // 2. Double-Track OHE Mast (5.30m broad gauge spacing central/dual cantilever)
            var dbl = new GameObject("OHE_Mast_Double");
            AddCube("Foundation", dbl.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.5f, 0.8f), mats["Concrete"]);
            AddCube("Central_Mast", dbl.transform, new Vector3(0f, 3.9f, 0f), new Vector3(0.26f, 7.8f, 0.26f), mats["Steel"]);
            AddCube("Cantilever_Left", dbl.transform, new Vector3(-1.35f, 6.35f, 0f), new Vector3(2.8f, 0.09f, 0.09f), mats["Steel"], Quaternion.Euler(0f, 0f, -14f));
            AddCube("Cantilever_Right", dbl.transform, new Vector3(1.35f, 6.35f, 0f), new Vector3(2.8f, 0.09f, 0.09f), mats["Steel"], Quaternion.Euler(0f, 0f, 14f));
            AddCube("Reg_Left", dbl.transform, new Vector3(-1.35f, 5.55f, 0f), new Vector3(2.7f, 0.07f, 0.07f), mats["Steel"]);
            AddCube("Reg_Right", dbl.transform, new Vector3(1.35f, 5.55f, 0f), new Vector3(2.7f, 0.07f, 0.07f), mats["Steel"]);
            AddCube("Insulator_Left", dbl.transform, new Vector3(-0.55f, 6.55f, 0f), new Vector3(0.45f, 0.18f, 0.18f), mats["Insulator"]);
            AddCube("Insulator_Right", dbl.transform, new Vector3(0.55f, 6.55f, 0f), new Vector3(0.45f, 0.18f, 0.18f), mats["Insulator"]);
            AddCube("Mast_ID_Board", dbl.transform, new Vector3(0f, 3.2f, -0.16f), new Vector3(0.40f, 0.50f, 0.04f), mats["Marker"]);
            prefabs["MastDouble"] = SavePrefab(dbl, $"{PrefabDir}/OHE_Mast_Double.prefab");

            // 3. Portal Structure (Multi-track gantry)
            var portal = new GameObject("OHE_Portal_Structure");
            AddCube("Portal_Leg_Left", portal.transform, new Vector3(-5.2f, 4.1f, 0f), new Vector3(0.32f, 8.2f, 0.32f), mats["Steel"]);
            AddCube("Portal_Leg_Right", portal.transform, new Vector3(5.2f, 4.1f, 0f), new Vector3(0.32f, 8.2f, 0.32f), mats["Steel"]);
            AddCube("Portal_Boom", portal.transform, new Vector3(0f, 7.8f, 0f), new Vector3(10.8f, 0.45f, 0.35f), mats["Steel"]);
            AddCube("Portal_Dropper_A", portal.transform, new Vector3(-2.65f, 6.6f, 0f), new Vector3(0.10f, 2.2f, 0.10f), mats["Steel"]);
            AddCube("Portal_Dropper_B", portal.transform, new Vector3(2.65f, 6.6f, 0f), new Vector3(0.10f, 2.2f, 0.10f), mats["Steel"]);
            AddCube("Portal_Insulator_A", portal.transform, new Vector3(-2.65f, 7.2f, 0f), new Vector3(0.20f, 0.42f, 0.20f), mats["Insulator"]);
            AddCube("Portal_Insulator_B", portal.transform, new Vector3(2.65f, 7.2f, 0f), new Vector3(0.20f, 0.42f, 0.20f), mats["Insulator"]);
            prefabs["Portal"] = SavePrefab(portal, $"{PrefabDir}/OHE_Portal_Structure.prefab");

            // 4. Section Insulator & Neutral Section Marker
            var secIns = new GameObject("OHE_Section_Insulator");
            AddCube("Section_Insulator_Contact", secIns.transform, new Vector3(0f, 5.50f, 0f), new Vector3(0.14f, 0.14f, 1.4f), mats["Insulator"]);
            AddCube("Section_Insulator_Catenary", secIns.transform, new Vector3(0f, 6.15f, 0f), new Vector3(0.14f, 0.14f, 1.4f), mats["Insulator"]);
            AddCube("Neutral_Sign_Post", secIns.transform, new Vector3(2.5f, 2.1f, 0f), new Vector3(0.10f, 4.2f, 0.10f), mats["Steel"]);
            AddCube("Neutral_Section_Marker", secIns.transform, new Vector3(2.5f, 3.8f, -0.08f), new Vector3(0.75f, 0.75f, 0.06f), mats["Marker"]);
            prefabs["SectionInsulator"] = SavePrefab(secIns, $"{PrefabDir}/OHE_Section_Insulator.prefab");

            // 5. Feeder & Isolator Equipment
            var feeder = new GameObject("OHE_Feeder_Station");
            AddCube("Transformer_Tank", feeder.transform, new Vector3(0f, 1.4f, 0f), new Vector3(2.4f, 2.8f, 1.8f), mats["Feeder"]);
            AddCube("Bushing_L", feeder.transform, new Vector3(-0.6f, 3.2f, 0f), new Vector3(0.22f, 0.9f, 0.22f), mats["Insulator"]);
            AddCube("Bushing_R", feeder.transform, new Vector3(0.6f, 3.2f, 0f), new Vector3(0.22f, 0.9f, 0.22f), mats["Insulator"]);
            prefabs["Feeder"] = SavePrefab(feeder, $"{PrefabDir}/OHE_Feeder_Station.prefab");

            return prefabs;
        }

        private static void BuildOHETestScene(Dictionary<string, Material> mats, Dictionary<string, GameObject> prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(50f, 1f, 80f);
            ground.transform.position = new Vector3(0f, 0f, 220f);
            if (mats["Ground"] != null) ground.GetComponent<Renderer>().sharedMaterial = mats["Ground"];

            var trackRoot = new GameObject("Track_System");
            var straightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Straight20mPath);
            var doublePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Double20mPath);
            var turnoutPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurnoutLeftPath);
            var curvePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CurveR300Path);

            var mainRoute = new List<TrackSpline>();

            // 1. Straight Track (0..240m)
            for (int i = 0; i < 12; i++)
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(straightPrefab, trackRoot.transform);
                st.name = $"Straight_{i + 1:00}";
                st.transform.position = new Vector3(0f, 0f, i * 20f);
                mainRoute.Add(st.GetComponent<TrackSpline>());
            }

            // 2. Turnout Left (240..270m)
            var turnL = (GameObject)PrefabUtility.InstantiatePrefab(turnoutPrefab, trackRoot.transform);
            turnL.name = "Turnout_Left";
            turnL.transform.position = new Vector3(0f, 0f, 240f);
            var junction = turnL.GetComponent<TrackJunction>();
            mainRoute[mainRoute.Count - 1].endJunction = junction;
            mainRoute.Add(junction.mainBranch);

            // 3. Curved Track (270..348.5m)
            var curve = (GameObject)PrefabUtility.InstantiatePrefab(curvePrefab, trackRoot.transform);
            curve.name = "Curve_R300";
            curve.transform.position = new Vector3(0f, 0f, 270f);
            var curveSpline = curve.GetComponent<TrackSpline>();
            curveSpline.BakeSpline();
            mainRoute.Add(curveSpline);
            curveSpline.SampleAtDistance(curveSpline.TotalLength, out Vector3 curveEndPos, out Quaternion curveEndRot, out _);

            // 4. Gradient Track (200m @ 1.5%)
            var gradGo = new GameObject("Track_Gradient_1_5pct");
            gradGo.transform.SetParent(trackRoot.transform, false);
            gradGo.transform.SetPositionAndRotation(curveEndPos, curveEndRot);
            var gradSpline = gradGo.AddComponent<TrackSpline>();
            gradSpline.controlPoints = new List<Vector3> { Vector3.zero, new Vector3(0f, 1.5f, 100f), new Vector3(0f, 3.0f, 200f) };
            gradSpline.BakeSpline();
            mainRoute.Add(gradSpline);

            // 5. Double-Track Demo Section beside main line (X = 18m)
            var dblGo = (GameObject)PrefabUtility.InstantiatePrefab(doublePrefab, trackRoot.transform);
            dblGo.name = "Double_Track_Demo";
            dblGo.transform.position = new Vector3(18f, 0f, 40f);
            var dblSplines = dblGo.GetComponentsInChildren<TrackSpline>();

            // OHE Structures & Wire Generators
            var oheRoot = new GameObject("OHE_System");
            for (float z = 0f; z <= 240f; z += 50f)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["MastSingle"], oheRoot.transform);
                m.name = $"OHE_Mast_{z:0}";
                m.transform.position = new Vector3(0f, 0f, z);
            }

            var dblMast = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["MastDouble"], oheRoot.transform);
            dblMast.transform.position = new Vector3(18f, 0f, 50f);

            var portal = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["Portal"], oheRoot.transform);
            portal.transform.position = new Vector3(18f, 0f, 60f);

            var secIns = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["SectionInsulator"], oheRoot.transform);
            secIns.transform.position = new Vector3(0f, 0f, 360f);

            var feeder = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["Feeder"], oheRoot.transform);
            feeder.transform.position = new Vector3(7f, 0f, 100f);

            // Combined Wire Generators: Main Route, Diverging Branch, and Double Track
            var mainWireGen = CreateWireGen("OHE_Wire_MainRoute", oheRoot.transform, mats, mainRoute);
            var divWireGen = CreateWireGen("OHE_Wire_DivergingBranch", oheRoot.transform, mats, new List<TrackSpline> { junction.divergingBranch });
            var dblWireGenA = CreateWireGen("OHE_Wire_DoubleUp", oheRoot.transform, mats, new List<TrackSpline> { dblSplines[0] });
            var dblWireGenB = CreateWireGen("OHE_Wire_DoubleDown", oheRoot.transform, mats, new List<TrackSpline> { dblSplines[1] });

            // OHE Gameplay Section Controller (Electrified 0..350m, Neutral 350..380m, Non-Electrified 480..560m)
            var secCtrl = oheRoot.AddComponent<OHESectionController>();
            secCtrl.zones.Add(new OHESectionZone { sectionId = "SEC_Electrified", sectionType = OHESectionType.Electrified25kV, startDistanceMeters = 0f, endDistanceMeters = 350f });
            secCtrl.zones.Add(new OHESectionZone { sectionId = "SEC_Neutral", sectionType = OHESectionType.NeutralSection, startDistanceMeters = 350f, endDistanceMeters = 380f });
            secCtrl.zones.Add(new OHESectionZone { sectionId = "SEC_NonElectrified", sectionType = OHESectionType.NonElectrified, startDistanceMeters = 480f, endDistanceMeters = 560f });

            // WAP-7 + 8 LHB Train with PantographVisualController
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

            trainCtrl.CacheComponents();
            formationCtrl.SetTrainModelRoot(trainGo.transform);
            moveCtrl.SetTrackRoute(mainRoute[0], 220f);
            moveCtrl.PlaceVehiclesOnSplineRoute(couplingCtrl.Vehicles);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<UnityEngine.Camera>();
            camCtrl.SnapNow();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OHESystemBuilder] Saved {ScenePath} | MainWireVerts:{mainWireGen.GeneratedVertexCount}, DivWireVerts:{divWireGen.GeneratedVertexCount}, DoubleVerts:{dblWireGenA.GeneratedVertexCount + dblWireGenB.GeneratedVertexCount}");
        }

        private static OHEWireGenerator CreateWireGen(string name, Transform parent, Dictionary<string, Material> mats, List<TrackSpline> splines)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var wg = go.AddComponent<OHEWireGenerator>();
            wg.contactWireMaterial = mats["Copper"];
            wg.catenaryWireMaterial = mats["Steel"];
            wg.GenerateOHEMesh(splines, name + "_Mesh");
            return wg;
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
    }
}
