using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.Track;

namespace IndianRailSim.Editor
{
    public static class TrackSystemBuilder
    {
        private const float InnerGauge = 1.676f;         // 1676 mm Indian Broad Gauge
        private const float RailWidth = 0.070f;          // 70 mm railhead width
        private const float RailCenterHalf = (InnerGauge + RailWidth) * 0.5f; // 0.873 m
        private const float RailHeight = 0.172f;         // 60 kg/m UIC60 rail height
        private const float BallastTopY = 0.25f;
        private const float SleeperHeight = 0.20f;
        private const float SleeperSpacing = 0.60f;      // 1660 sleepers/km
        private const float DoubleTrackSpacing = 5.30f;

        private const string MatDir = "Assets/_Project/Materials/Track";
        private const string CompDir = "Assets/_Project/Prefabs/Track/Components";
        private const string ModDir = "Assets/_Project/Prefabs/Track/Modules";
        private const string ScenePath = "Assets/_Project/Scenes/Track_Test.unity";

        [MenuItem("IndianRailSim/Build & Validate Track System")]
        public static void BuildAllAndValidate()
        {
            EnsureDirs();
            var mats = CreateMaterials();
            var comps = CreateComponentPrefabs(mats);
            var mods = CreateTrackModulePrefabs(mats, comps);
            BuildTrackTestScene(mats, comps, mods);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateAll(comps, mods);
        }

        private static void EnsureDirs()
        {
            string[] dirs = { MatDir, CompDir, ModDir, "Assets/_Project/Scenes" };
            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                    Directory.CreateDirectory(d);
            }
            AssetDatabase.Refresh();
        }

        private static Material MakeMat(string name, Color col, float metallic, float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", col);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Dictionary<string, Material> CreateMaterials()
        {
            return new Dictionary<string, Material>
            {
                ["Rail"] = MakeMat("MAT_Track_RailSteel", new Color(0.50f, 0.52f, 0.55f), 0.92f, 0.72f),
                ["Concrete"] = MakeMat("MAT_Track_ConcreteSleeper", new Color(0.62f, 0.62f, 0.60f), 0.05f, 0.25f),
                ["Wood"] = MakeMat("MAT_Track_WoodSleeper", new Color(0.28f, 0.18f, 0.11f), 0.02f, 0.20f),
                ["Ballast"] = MakeMat("MAT_Track_Ballast", new Color(0.32f, 0.31f, 0.30f), 0.02f, 0.12f),
                ["Fastener"] = MakeMat("MAT_Track_Fastener", new Color(0.14f, 0.15f, 0.16f), 0.75f, 0.45f),
                ["Platform"] = MakeMat("MAT_Track_Platform", new Color(0.72f, 0.71f, 0.68f), 0.02f, 0.22f),
                ["Yellow"] = MakeMat("MAT_Track_SafetyYellow", new Color(0.92f, 0.70f, 0.05f), 0.05f, 0.40f),
                ["Buffer"] = MakeMat("MAT_Track_BufferStop", new Color(0.76f, 0.08f, 0.08f), 0.20f, 0.48f),
                ["Ground"] = MakeMat("MAT_Track_Ground", new Color(0.30f, 0.35f, 0.22f), 0.00f, 0.15f),
            };
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject AddCube(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Dictionary<string, GameObject> CreateComponentPrefabs(Dictionary<string, Material> mats)
        {
            var dict = new Dictionary<string, GameObject>();

            // 1. Rail_Section_10m
            var rail = new GameObject("Rail_Section_10m");
            AddCube("Rail_Foot", rail.transform, new Vector3(0f, 0.015f, 5f), new Vector3(0.15f, 0.03f, 10f), mats["Rail"]);
            AddCube("Rail_Web",  rail.transform, new Vector3(0f, 0.085f, 5f), new Vector3(0.024f, 0.11f, 10f), mats["Rail"]);
            AddCube("Rail_Head", rail.transform, new Vector3(0f, 0.152f, 5f), new Vector3(RailWidth, 0.04f, 10f), mats["Rail"]);
            dict["Rail10m"] = SavePrefab(rail, $"{CompDir}/Rail_Section_10m.prefab");

            // 2. Concrete_Sleeper
            var cSleeper = new GameObject("Concrete_Sleeper");
            AddCube("PRC_Block", cSleeper.transform, new Vector3(0f, SleeperHeight * 0.5f, 0f), new Vector3(2.75f, SleeperHeight, 0.26f), mats["Concrete"]);
            dict["ConcreteSleeper"] = SavePrefab(cSleeper, $"{CompDir}/Concrete_Sleeper.prefab");

            // 3. Wooden_Sleeper
            var wSleeper = new GameObject("Wooden_Sleeper");
            AddCube("Timber_Block", wSleeper.transform, new Vector3(0f, SleeperHeight * 0.5f, 0f), new Vector3(2.75f, 0.18f, 0.25f), mats["Wood"]);
            dict["WoodSleeper"] = SavePrefab(wSleeper, $"{CompDir}/Wooden_Sleeper.prefab");

            // 4. Ballast_Bed_10m
            var ballast = new GameObject("Ballast_Bed_10m");
            AddCube("Ballast_Lower", ballast.transform, new Vector3(0f, 0.10f, 5f), new Vector3(4.30f, 0.20f, 10f), mats["Ballast"]);
            AddCube("Ballast_Upper", ballast.transform, new Vector3(0f, 0.22f, 5f), new Vector3(3.60f, 0.10f, 10f), mats["Ballast"]);
            dict["Ballast10m"] = SavePrefab(ballast, $"{CompDir}/Ballast_Bed_10m.prefab");

            // 5. Rail_Joint_Fishplate
            var joint = new GameObject("Rail_Joint_Fishplate");
            AddCube("Fishplate_Out", joint.transform, new Vector3(0.03f, 0.085f, 0f), new Vector3(0.025f, 0.08f, 0.55f), mats["Fastener"]);
            AddCube("Fishplate_In",  joint.transform, new Vector3(-0.03f, 0.085f, 0f), new Vector3(0.025f, 0.08f, 0.55f), mats["Fastener"]);
            dict["Fishplate"] = SavePrefab(joint, $"{CompDir}/Rail_Joint_Fishplate.prefab");

            // 6. Track_Fastener_Clip
            var clip = new GameObject("Track_Fastener_Clip");
            AddCube("Baseplate", clip.transform, new Vector3(0f, 0.01f, 0f), new Vector3(0.22f, 0.02f, 0.20f), mats["Fastener"]);
            AddCube("Pandrol_L", clip.transform, new Vector3(-0.09f, 0.03f, 0f), new Vector3(0.03f, 0.03f, 0.10f), mats["Fastener"]);
            AddCube("Pandrol_R", clip.transform, new Vector3(0.09f, 0.03f, 0f), new Vector3(0.03f, 0.03f, 0.10f), mats["Fastener"]);
            dict["Fastener"] = SavePrefab(clip, $"{CompDir}/Track_Fastener_Clip.prefab");

            // 7. Track_End_Buffer
            var buf = new GameObject("Track_End_Buffer");
            AddCube("CrossBeam", buf.transform, new Vector3(0f, 1.105f, 0f), new Vector3(2.85f, 0.34f, 0.24f), mats["Buffer"]);
            AddCube("Stripe",    buf.transform, new Vector3(0f, 1.105f, -0.13f), new Vector3(2.60f, 0.12f, 0.02f), mats["Yellow"]);
            for (int s = -1; s <= 1; s += 2)
            {
                AddCube($"Strut_{s}", buf.transform, new Vector3(s * 0.873f, 0.65f, 0.55f), new Vector3(0.14f, 0.90f, 1.10f), mats["Fastener"]);
                AddCube($"Head_{s}",  buf.transform, new Vector3(s * 0.976f, 1.105f, -0.22f), new Vector3(0.32f, 0.32f, 0.20f), mats["Fastener"]);
            }
            dict["BufferStop"] = SavePrefab(buf, $"{CompDir}/Track_End_Buffer.prefab");

            return dict;
        }

        private static void PopulateSplineTrackGeometry(
            Transform parent, TrackSpline spline, Dictionary<string, GameObject> comps,
            bool useWoodSleepers = false, bool addBallast = true, bool addLOD = true)
        {
            spline.BakeSpline(24);
            float len = spline.TotalLength;
            float railBaseY = BallastTopY + SleeperHeight * 0.85f;

            // Ballast every 10m
            if (addBallast)
            {
                for (float d = 0f; d < len - 0.5f; d += 10f)
                {
                    spline.SampleAtDistance(d, out Vector3 p, out Quaternion r, out _);
                    var b = (GameObject)PrefabUtility.InstantiatePrefab(comps["Ballast10m"], parent);
                    b.transform.SetPositionAndRotation(p, r);
                }
            }

            // Sleepers & Fasteners every 0.60m
            var sleeperPrefab = useWoodSleepers ? comps["WoodSleeper"] : comps["ConcreteSleeper"];
            var sleeperGroup = new GameObject("Sleepers_LOD");
            sleeperGroup.transform.SetParent(parent, false);

            for (float d = 0.3f; d < len; d += SleeperSpacing)
            {
                spline.SampleAtDistance(d, out Vector3 p, out Quaternion r, out _);
                var sl = (GameObject)PrefabUtility.InstantiatePrefab(sleeperPrefab, sleeperGroup.transform);
                sl.transform.SetPositionAndRotation(p + Vector3.up * (BallastTopY - 0.02f), r);
            }

            // Segmented Broad Gauge Rails (2.5m segments for smooth curve following)
            float segLen = 2.5f;
            for (float d = 0f; d < len - 0.1f; d += segLen)
            {
                float dEnd = Mathf.Min(len, d + segLen);
                float actualLen = dEnd - d;
                spline.SampleAtDistance(d, out Vector3 p0, out Quaternion r0, out _);
                spline.SampleAtDistance(dEnd, out Vector3 p1, out _, out _);
                Vector3 mid = (p0 + p1) * 0.5f;
                Quaternion segRot = Quaternion.LookRotation((p1 - p0).normalized, Vector3.up);

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 railPos = mid + (segRot * new Vector3(side * RailCenterHalf, railBaseY + RailHeight * 0.5f, 0f));
                    var rGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rGo.name = side < 0 ? "Rail_L" : "Rail_R";
                    rGo.transform.SetParent(parent, true);
                    rGo.transform.SetPositionAndRotation(railPos, segRot);
                    rGo.transform.localScale = new Vector3(RailWidth, RailHeight, actualLen + 0.03f);
                    rGo.GetComponent<Renderer>().sharedMaterial = comps["Rail10m"].GetComponentInChildren<Renderer>().sharedMaterial;
                    Object.DestroyImmediate(rGo.GetComponent<Collider>());
                }
            }

            // Fishplate joints every 20m
            for (float d = 10f; d < len - 1f; d += 20f)
            {
                spline.SampleAtDistance(d, out Vector3 p, out Quaternion r, out _);
                for (int side = -1; side <= 1; side += 2)
                {
                    var fp = (GameObject)PrefabUtility.InstantiatePrefab(comps["Fishplate"], parent);
                    fp.transform.SetPositionAndRotation(p + r * new Vector3(side * RailCenterHalf, railBaseY, 0f), r);
                }
            }

            if (addLOD)
            {
                var lodGroup = parent.gameObject.AddComponent<LODGroup>();
                var renderers = parent.GetComponentsInChildren<Renderer>();
                lodGroup.SetLODs(new[] { new LOD(0.03f, renderers) });
                lodGroup.RecalculateBounds();
            }
        }

        private static Dictionary<string, GameObject> CreateTrackModulePrefabs(
            Dictionary<string, Material> mats, Dictionary<string, GameObject> comps)
        {
            var mods = new Dictionary<string, GameObject>();

            // 1. Track_Straight_20m
            var st = new GameObject("Track_Straight_20m");
            var spSt = st.AddComponent<TrackSpline>();
            spSt.controlPoints = new List<Vector3> { Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 20f) };
            PopulateSplineTrackGeometry(st.transform, spSt, comps);
            mods["Straight20m"] = SavePrefab(st, $"{ModDir}/Track_Straight_20m.prefab");

            // 2. Track_Curve_R300_15deg
            var cv = new GameObject("Track_Curve_R300_15deg");
            var spCv = cv.AddComponent<TrackSpline>();
            spCv.controlPoints = BuildArcPoints(300f, 15f, 1f, 6);
            PopulateSplineTrackGeometry(cv.transform, spCv, comps);
            mods["CurveR300"] = SavePrefab(cv, $"{ModDir}/Track_Curve_R300_15deg.prefab");

            // 3 & 4. Track_Turnout_Left & Track_Turnout_Right
            mods["TurnoutLeft"] = CreateTurnoutPrefab("Track_Turnout_Left", -1f, comps);
            mods["TurnoutRight"] = CreateTurnoutPrefab("Track_Turnout_Right", +1f, comps);

            // 5. Track_Double_20m (5.30m center-to-center broad gauge spacing)
            var dbl = new GameObject("Track_Double_20m");
            for (int t = 0; t < 2; t++)
            {
                var sub = new GameObject(t == 0 ? "Track_Up" : "Track_Down");
                sub.transform.SetParent(dbl.transform, false);
                sub.transform.localPosition = new Vector3((t == 0 ? -0.5f : 0.5f) * DoubleTrackSpacing, 0f, 0f);
                var sp = sub.AddComponent<TrackSpline>();
                sp.controlPoints = new List<Vector3> { Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 20f) };
                PopulateSplineTrackGeometry(sub.transform, sp, comps, addLOD: false);
            }
            mods["Double20m"] = SavePrefab(dbl, $"{ModDir}/Track_Double_20m.prefab");

            // 6. Track_Yard_Parallel (3 parallel wooden-sleeper yard tracks + end buffers)
            var yard = new GameObject("Track_Yard_Parallel");
            for (int y = -1; y <= 1; y++)
            {
                var sub = new GameObject($"Yard_Line_{y + 2}");
                sub.transform.SetParent(yard.transform, false);
                sub.transform.localPosition = new Vector3(y * DoubleTrackSpacing, 0f, 0f);
                var sp = sub.AddComponent<TrackSpline>();
                sp.controlPoints = new List<Vector3> { Vector3.zero, new Vector3(0f, 0f, 20f), new Vector3(0f, 0f, 40f) };
                PopulateSplineTrackGeometry(sub.transform, sp, comps, useWoodSleepers: true, addLOD: false);
                var buf = (GameObject)PrefabUtility.InstantiatePrefab(comps["BufferStop"], sub.transform);
                buf.transform.localPosition = new Vector3(0f, BallastTopY + SleeperHeight * 0.85f, 39.5f);
            }
            mods["YardParallel"] = SavePrefab(yard, $"{ModDir}/Track_Yard_Parallel.prefab");

            // 7. Track_Platform_Side (Track + 40m concrete passenger platform + yellow safety line + canopy)
            var plat = new GameObject("Track_Platform_Side");
            var spPl = plat.AddComponent<TrackSpline>();
            spPl.controlPoints = new List<Vector3> { Vector3.zero, new Vector3(0f, 0f, 20f), new Vector3(0f, 0f, 40f) };
            PopulateSplineTrackGeometry(plat.transform, spPl, comps);
            AddCube("Platform_Deck", plat.transform, new Vector3(3.95f, 0.75f, 20f), new Vector3(4.50f, 1.50f, 40f), mats["Platform"]);
            AddCube("Platform_YellowEdge", plat.transform, new Vector3(1.85f, 1.51f, 20f), new Vector3(0.22f, 0.02f, 40f), mats["Yellow"]);
            AddCube("Platform_Canopy", plat.transform, new Vector3(4.20f, 4.40f, 20f), new Vector3(4.20f, 0.16f, 24f), mats["Concrete"]);
            for (float pz = 10f; pz <= 30f; pz += 10f)
                AddCube($"Canopy_Pillar_{pz}", plat.transform, new Vector3(4.20f, 2.95f, pz), new Vector3(0.22f, 2.90f, 0.22f), mats["Fastener"]);
            mods["PlatformSide"] = SavePrefab(plat, $"{ModDir}/Track_Platform_Side.prefab");

            return mods;
        }

        private static GameObject CreateTurnoutPrefab(string name, float signX, Dictionary<string, GameObject> comps)
        {
            var root = new GameObject(name);
            var junction = root.AddComponent<TrackJunction>();

            var mainGo = new GameObject("Main_Line");
            mainGo.transform.SetParent(root.transform, false);
            var spMain = mainGo.AddComponent<TrackSpline>();
            spMain.controlPoints = new List<Vector3> { Vector3.zero, new Vector3(0f, 0f, 15f), new Vector3(0f, 0f, 30f) };
            PopulateSplineTrackGeometry(mainGo.transform, spMain, comps, addLOD: false);

            var divGo = new GameObject("Diverging_Line");
            divGo.transform.SetParent(root.transform, false);
            var spDiv = divGo.AddComponent<TrackSpline>();
            spDiv.controlPoints = BuildArcPoints(180f, 12f, signX, 5);
            PopulateSplineTrackGeometry(divGo.transform, spDiv, comps, addBallast: false, addLOD: false);

            junction.mainBranch = spMain;
            junction.divergingBranch = spDiv;

            return SavePrefab(root, $"{ModDir}/{name}.prefab");
        }

        private static List<Vector3> BuildArcPoints(float radius, float totalDeg, float signX, int segments)
        {
            var pts = new List<Vector3>();
            float totalRad = totalDeg * Mathf.Deg2Rad;
            for (int i = 0; i <= segments; i++)
            {
                float a = (i / (float)segments) * totalRad;
                float x = signX * radius * (1f - Mathf.Cos(a));
                float z = radius * Mathf.Sin(a);
                pts.Add(new Vector3(x, 0f, z));
            }
            return pts;
        }

        private static void BuildTrackTestScene(
            Dictionary<string, Material> mats,
            Dictionary<string, GameObject> comps,
            Dictionary<string, GameObject> mods)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(30f, 1f, 40f);
            ground.transform.position = new Vector3(0f, 0f, 120f);
            ground.GetComponent<Renderer>().sharedMaterial = mats["Ground"];

            // 1. Long Straight Track (100m = 5 x 20m)
            for (int i = 0; i < 5; i++)
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(mods["Straight20m"]);
                st.name = $"Straight_{i + 1:02d}";
                st.transform.position = new Vector3(0f, 0f, i * 20f);
            }

            // 2. Platform-Side Track (at Z = 100m..140m)
            var plat = (GameObject)PrefabUtility.InstantiatePrefab(mods["PlatformSide"]);
            plat.transform.position = new Vector3(0f, 0f, 100f);

            // 3. Left Turnout (at Z = 140m..170m)
            var turnL = (GameObject)PrefabUtility.InstantiatePrefab(mods["TurnoutLeft"]);
            turnL.transform.position = new Vector3(0f, 0f, 140f);

            // 4. Curved Section (at Z = 170m)
            var curve = (GameObject)PrefabUtility.InstantiatePrefab(mods["CurveR300"]);
            curve.transform.position = new Vector3(0f, 0f, 170f);

            // 5. Double-Track Section & Parallel Yard Section beside main line
            var dbl = (GameObject)PrefabUtility.InstantiatePrefab(mods["Double20m"]);
            dbl.transform.position = new Vector3(15f, 0f, 20f);

            var yard = (GameObject)PrefabUtility.InstantiatePrefab(mods["YardParallel"]);
            yard.transform.position = new Vector3(-20f, 0f, 20f);

            // Overview Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<UnityEngine.Camera>();
            camGo.transform.position = new Vector3(28f, 22f, 65f);
            camGo.transform.LookAt(new Vector3(0f, 1f, 110f));

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void ValidateAll(Dictionary<string, GameObject> comps, Dictionary<string, GameObject> mods)
        {
            int missingMats = 0;
            foreach (var kv in comps)
            {
                foreach (var r in kv.Value.GetComponentsInChildren<Renderer>(true))
                    if (r.sharedMaterial == null) missingMats++;
            }
            foreach (var kv in mods)
            {
                foreach (var r in kv.Value.GetComponentsInChildren<Renderer>(true))
                    if (r.sharedMaterial == null) missingMats++;
            }

            float actualInnerGauge = (RailCenterHalf * 2f) - RailWidth;
            Debug.Log($"[TrackValidation] Components:{comps.Count}, Modules:{mods.Count}, InnerGauge:{actualInnerGauge:F3}m (1676mm), DoubleSpacing:{DoubleTrackSpacing:F2}m, SleeperSpacing:{SleeperSpacing:F2}m, MissingMaterials:{missingMats}, Scene:{ScenePath}");
        }
    }
}
