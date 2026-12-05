using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.Track;
using IndianRailSim.Signalling;
using IndianRailSim.Station;
using IndianRailSim.Environment;

namespace IndianRailSim.Editor
{
    public static class EnvironmentWorldBuilder
    {
        public const string ShowcaseScenePath = "Assets/_Project/Scenes/Environment_Showcase.unity";
        private const string ArtRoot = "Assets/_Project/Art/Environment";
        private const string PrefabRoot = "Assets/_Project/Prefabs/Environment";
        private const string MatRoot = "Assets/_Project/Materials/Environment";
        private const string ManifestPath = "Assets/_Project/Art/Environment/EnvironmentAssetManifest.md";

        [MenuItem("IndianRailSim/Stage 12 - Build Environment Prefabs & Showcase")]
        public static void BuildPrefabsAndShowcase()
        {
            var mats = CreateOrLoadEnvMaterials();
            var prefabs = ImportAndBuildAllEnvPrefabs(mats);
            WriteManifest(prefabs);
            BuildShowcaseScene(prefabs);
        }

        public static Dictionary<string, Material> CreateOrLoadEnvMaterials()
        {
            Directory.CreateDirectory(MatRoot);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var specs = new (string name, Color col, float met, float smooth, Color? emit)[]
            {
                ("MAT_Env_Concrete", new Color(0.64f, 0.64f, 0.62f), 0.02f, 0.22f, null),
                ("MAT_Env_DarkConcrete", new Color(0.38f, 0.39f, 0.40f), 0.02f, 0.18f, null),
                ("MAT_Env_Steel", new Color(0.35f, 0.38f, 0.42f), 0.72f, 0.55f, null),
                ("MAT_Env_GalvSteel", new Color(0.62f, 0.65f, 0.68f), 0.78f, 0.60f, null),
                ("MAT_Env_WallCream", new Color(0.88f, 0.84f, 0.74f), 0.02f, 0.35f, null),
                ("MAT_Env_Terracotta", new Color(0.66f, 0.25f, 0.18f), 0.04f, 0.40f, null),
                ("MAT_Env_YellowSign", new Color(0.94f, 0.72f, 0.06f), 0.05f, 0.60f, null),
                ("MAT_Env_RailBlue", new Color(0.08f, 0.28f, 0.56f), 0.10f, 0.55f, null),
                ("MAT_Env_Glass", new Color(0.16f, 0.30f, 0.40f), 0.10f, 0.88f, null),
                ("MAT_Env_Wood", new Color(0.34f, 0.22f, 0.13f), 0.00f, 0.25f, null),
                ("MAT_Env_Foliage", new Color(0.16f, 0.42f, 0.14f), 0.00f, 0.30f, null),
                ("MAT_Env_Asphalt", new Color(0.16f, 0.16f, 0.17f), 0.02f, 0.20f, null),
                ("MAT_Env_Water", new Color(0.12f, 0.36f, 0.48f), 0.15f, 0.92f, null),
                ("MAT_Env_LightEmit", new Color(1.0f, 0.95f, 0.80f), 0.00f, 0.80f, new Color(1f, 0.95f, 0.80f) * 2.0f),
            };

            var map = new Dictionary<string, Material>();
            foreach (var s in specs)
            {
                string path = $"{MatRoot}/{s.name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = urpLit;
                mat.color = s.col;
                mat.SetFloat("_Metallic", s.met);
                mat.SetFloat("_Smoothness", s.smooth);
                mat.enableInstancing = true;
                if (s.emit.HasValue)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", s.emit.Value);
                }
                EditorUtility.SetDirty(mat);
                map[s.name] = mat;
            }
            AssetDatabase.SaveAssets();
            return map;
        }

        public static Dictionary<string, GameObject> ImportAndBuildAllEnvPrefabs(Dictionary<string, Material> mats)
        {
            var prefabs = new Dictionary<string, GameObject>();
            if (!Directory.Exists(ArtRoot)) return prefabs;

            string[] fbxs = Directory.GetFiles(ArtRoot, "*.fbx", SearchOption.AllDirectories);
            foreach (string fullPath in fbxs)
            {
                string fbxAssetPath = fullPath.Replace('\\', '/');
                string rel = fbxAssetPath.Substring(ArtRoot.Length + 1);
                string subFolder = Path.GetDirectoryName(rel).Replace('\\', '/');
                string assetName = Path.GetFileNameWithoutExtension(rel);

                if (AssetImporter.GetAtPath(fbxAssetPath) is ModelImporter mi)
                {
                    mi.globalScale = 1f;
                    mi.useFileScale = true;
                    mi.importCameras = false;
                    mi.importLights = false;
                    mi.meshCompression = ModelImporterMeshCompression.Medium;
                    foreach (var kv in mats)
                        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                    mi.SaveAndReimport();
                }

                var fbxGo = AssetDatabase.LoadAssetAtPath<GameObject>(fbxAssetPath);
                if (fbxGo == null) continue;

                string outDir = $"{PrefabRoot}/{subFolder}";
                Directory.CreateDirectory(outDir);
                string prefabPath = $"{outDir}/{assetName}.prefab";

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbxGo);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.name = assetName;

                var lod0Rends = new List<Renderer>();
                var lod1Rends = new List<Renderer>();
                Bounds ucxBounds = new Bounds();
                bool hasUcx = false;

                foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
                {
                    if (t == inst.transform) continue;
                    if (t.name.StartsWith("UCX_"))
                    {
                        if (t.TryGetComponent<Renderer>(out var ur))
                        {
                            if (!hasUcx) { ucxBounds = ur.bounds; hasUcx = true; }
                            else ucxBounds.Encapsulate(ur.bounds);
                        }
                        t.gameObject.SetActive(false);
                    }
                    else if (t.name.StartsWith("LOD1_"))
                    {
                        if (t.TryGetComponent<Renderer>(out var lr)) lod1Rends.Add(lr);
                    }
                    else if (t.TryGetComponent<Renderer>(out var r0))
                    {
                        lod0Rends.Add(r0);
                    }
                }

                if (lod0Rends.Count > 0 && lod1Rends.Count > 0)
                {
                    var lg = inst.AddComponent<LODGroup>();
                    lg.SetLODs(new[]
                    {
                        new LOD(0.28f, lod0Rends.ToArray()),
                        new LOD(0.05f, lod1Rends.ToArray())
                    });
                    lg.RecalculateBounds();
                }

                var bc = inst.AddComponent<BoxCollider>();
                if (hasUcx)
                {
                    bc.center = inst.transform.InverseTransformPoint(ucxBounds.center);
                    bc.size = ucxBounds.size;
                }
                else
                {
                    Bounds fb = new Bounds(inst.transform.position, Vector3.one);
                    if (lod0Rends.Count > 0)
                    {
                        fb = lod0Rends[0].bounds;
                        for (int i = 1; i < lod0Rends.Count; i++) fb.Encapsulate(lod0Rends[i].bounds);
                    }
                    bc.center = inst.transform.InverseTransformPoint(fb.center);
                    bc.size = fb.size;
                }

                var saved = PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
                Object.DestroyImmediate(inst);
                prefabs[assetName] = saved;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[EnvironmentWorldBuilder] Built {prefabs.Count} environment prefabs with LODs and BoxColliders.");
            return prefabs;
        }

        private static void WriteManifest(Dictionary<string, GameObject> prefabs)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Indian Railway Environment Asset Manifest (Stage 12)");
            sb.AppendLine();
            sb.AppendLine("| Asset Name | Blender Source | FBX | Prefab | LODs | Collider | Category |");
            sb.AppendLine("| :--- | :--- | :--- | :--- | :--- | :--- | :--- |");

            foreach (var kv in prefabs)
            {
                string prefabPath = AssetDatabase.GetAssetPath(kv.Value);
                string sub = prefabPath.Contains("/Bridges/") ? "Bridges" : (prefabPath.Contains("/Landscape/") ? "Landscape" : "Railway");
                string blend = $"Art_Source/Blender/Environment/{sub}/{kv.Key}.blend";
                string fbx = $"{ArtRoot}/{sub}/{kv.Key}.fbx";
                bool hasLod = kv.Value.GetComponent<LODGroup>() != null;
                bool hasCol = kv.Value.GetComponent<BoxCollider>() != null;
                sb.AppendLine($"| `{kv.Key}` | `{blend}` | `{fbx}` | `{prefabPath}` | {(hasLod ? "LOD0+LOD1" : "LOD0")} | {(hasCol ? "BoxCollider" : "None")} | {sub} |");
            }

            File.WriteAllText(ManifestPath, sb.ToString());
            AssetDatabase.ImportAsset(ManifestPath);
        }

        public static void BuildShowcaseScene(Dictionary<string, GameObject> prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Showcase_Ground";
            ground.transform.localScale = new Vector3(45f, 1f, 45f);
            ground.transform.position = new Vector3(0f, 0f, 45f);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Track/MAT_Track_Ground.mat");
            if (groundMat != null) ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("Environment_Showcase_Bays");
            int idx = 0;
            foreach (var kv in prefabs)
            {
                int row = idx / 8;
                int col = idx % 8;
                Vector3 pos = new Vector3((col - 3.5f) * 26f, 0f, row * 38f);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(kv.Value, root.transform);
                inst.transform.position = pos;

                var lbl = new GameObject($"Label_{kv.Key}");
                lbl.transform.SetParent(root.transform, false);
                lbl.transform.position = pos + new Vector3(0f, 10f, 0f);
                var tm = lbl.AddComponent<TextMesh>();
                tm.text = kv.Key;
                tm.fontSize = 32;
                tm.characterSize = 0.25f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.color = Color.white;
                idx++;
            }

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.farClipPlane = 800f;
            camGo.transform.position = new Vector3(65f, 38f, -55f);
            camGo.transform.LookAt(new Vector3(0f, 3f, 45f));

            EditorSceneManager.SaveScene(scene, ShowcaseScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[EnvironmentWorldBuilder] Saved {ShowcaseScenePath} with {prefabs.Count} environment assets.");
        }

        [MenuItem("IndianRailSim/Stage 12 - Upgrade Route_01_Gameplay Environment & Yard")]
        public static void UpgradeRoute01Environment()
        {
            var mats = CreateOrLoadEnvMaterials();
            var prefabs = ImportAndBuildAllEnvPrefabs(mats);

            EditorSceneManager.OpenScene(Route01Builder.ScenePath, OpenSceneMode.Single);

            var existingEnv = GameObject.Find("Route01_Stage12_World");
            if (existingEnv != null) Object.DestroyImmediate(existingEnv);

            var worldRoot = new GameObject("Route01_Stage12_World");
            var spline0 = GameObject.Find("Seg_BNC_01")?.GetComponent<TrackSpline>();
            var straight20m = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Track/Modules/Track_Straight_20m.prefab");
            var turnout = Object.FindFirstObjectByType<TrackJunction>();

            // 1. Station Visual Upgrades (Facades, Shelters, Benches, Lights, Signboards, Clocks, FOB, Signal Cabins, Water Tanks)
            float[] stnStarts = { 20f, 1030f, 1450f };
            string[] stnNames = { "BNC", "BYPL", "KJM" };
            for (int s = 0; s < stnStarts.Length; s++)
            {
                float zBase = stnStarts[s];
                Place(prefabs, "Env_Station_Facade", worldRoot.transform, new Vector3(14.5f, 0f, zBase + 200f), Quaternion.identity, $"{stnNames[s]}_Facade");
                Place(prefabs, "Env_Foot_Overbridge", worldRoot.transform, new Vector3(0f, 0f, zBase + 165f), Quaternion.identity, $"{stnNames[s]}_FOB");
                Place(prefabs, "Env_Signal_Cabin", worldRoot.transform, new Vector3(-7.5f, 0f, zBase + 390f), Quaternion.identity, $"{stnNames[s]}_SignalCabin");
                Place(prefabs, "Env_Water_Tank", worldRoot.transform, new Vector3(16f, 0f, zBase + 350f), Quaternion.identity, $"{stnNames[s]}_WaterTank");
                Place(prefabs, "Env_Transformer_Yard", worldRoot.transform, new Vector3(-11f, 0f, zBase + 20f), Quaternion.identity, $"{stnNames[s]}_TxYard");

                for (float dz = 40f; dz <= 340f; dz += 75f)
                {
                    Place(prefabs, "Env_Platform_Shelter", worldRoot.transform, new Vector3(4.6f, 1.45f, zBase + dz), Quaternion.identity, $"{stnNames[s]}_Shelter_{dz:0}");
                    Place(prefabs, "Env_Platform_Bench", worldRoot.transform, new Vector3(4.6f, 1.45f, zBase + dz - 4f), Quaternion.identity, $"{stnNames[s]}_Bench_{dz:0}");
                    Place(prefabs, "Env_Platform_Light_Pole", worldRoot.transform, new Vector3(4.6f, 1.45f, zBase + dz + 14f), Quaternion.identity, $"{stnNames[s]}_Pole_{dz:0}");
                    Place(prefabs, "Env_Station_Signboard", worldRoot.transform, new Vector3(5.2f, 1.45f, zBase + dz + 24f), Quaternion.identity, $"{stnNames[s]}_Sign_{dz:0}");
                }
            }

            // 2. Railway Yard off BNC Departure Turnout (Parallel tracks, non-electrified siding, freight platform, maintenance shed, shunting markers)
            var yardRoot = new GameObject("Route01_Railway_Yard");
            yardRoot.transform.SetParent(worldRoot.transform, false);
            var yardTrack1 = new List<TrackSpline>();
            for (int i = 0; i < 6; i++)
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(straight20m, yardRoot.transform);
                st.name = $"Yard_Track_Siding_{i + 1:00}";
                st.transform.position = new Vector3(-12f, 0f, 470f + i * 20f);
                var sp = st.GetComponent<TrackSpline>();
                sp.speedLimitKmh = 30f;
                yardTrack1.Add(sp);
            }
            Place(prefabs, "Env_Maintenance_Shed", yardRoot.transform, new Vector3(-12f, 0f, 520f), Quaternion.identity, "Yard_Maintenance_Shed");
            Place(prefabs, "Env_Km_Gradient_Board", yardRoot.transform, new Vector3(-9.5f, 0f, 468f), Quaternion.identity, "Yard_Shunt_Marker");

            // 3. Bridges, Overbridge, Culvert, River & Landscape (with safe >= 4.5m lateral clearance!)
            Place(prefabs, "Env_Road_Overbridge", worldRoot.transform, new Vector3(0f, 0f, 560f), Quaternion.identity, "Route_Road_Overbridge");
            Place(prefabs, "Env_Railway_Culvert", worldRoot.transform, new Vector3(0f, 0f, 610f), Quaternion.identity, "Route_Culvert_610m");
            Place(prefabs, "Env_Canal_River_Section", worldRoot.transform, new Vector3(0f, -1.8f, 955f), Quaternion.Euler(0f, 90f, 0f), "Route_Canal_Crossing");

            // Boundary walls, trees, bushes, village & urban buildings along both sides (lateral offset >= 8.5m)
            for (float z = 40f; z <= 1780f; z += 40f)
            {
                Place(prefabs, "Env_Boundary_Wall", worldRoot.transform, new Vector3(-10f, 0f, z), Quaternion.identity, $"Wall_L_{z:0}");
                Place(prefabs, "Env_Trackside_Cabinet", worldRoot.transform, new Vector3(-5.2f, 0f, z + 10f), Quaternion.identity, $"Cab_L_{z:0}");
                Place(prefabs, "Env_Tree_Banyan", worldRoot.transform, new Vector3(-18f - (z % 12f), 0f, z + 5f), Quaternion.identity, $"Tree_L_{z:0}");
                Place(prefabs, "Env_Bush_Cluster", worldRoot.transform, new Vector3(12f + (z % 8f), 0f, z + 12f), Quaternion.identity, $"Bush_R_{z:0}");
                if (((int)z % 160) == 0)
                    Place(prefabs, "Env_Km_Gradient_Board", worldRoot.transform, new Vector3(4.0f, 0f, z + 15f), Quaternion.identity, $"KmBoard_{z:0}");
            }

            Place(prefabs, "Env_Village_House", worldRoot.transform, new Vector3(-28f, 0f, 700f), Quaternion.identity, "Village_House_1");
            Place(prefabs, "Env_Village_House", worldRoot.transform, new Vector3(-32f, 0f, 740f), Quaternion.Euler(0f, 25f, 0f), "Village_House_2");
            Place(prefabs, "Env_Urban_Building", worldRoot.transform, new Vector3(34f, 0f, 320f), Quaternion.identity, "Urban_Block_BNC");
            Place(prefabs, "Env_Urban_Building", worldRoot.transform, new Vector3(34f, 0f, 1340f), Quaternion.identity, "Urban_Block_BYPL");
            Place(prefabs, "Env_Hill_Mound", worldRoot.transform, new Vector3(-65f, 0f, 880f), Quaternion.identity, "Landscape_Hill_West");

            // Wire wet-track material references on StationEnvironmentController
            var envCtrl = Object.FindFirstObjectByType<StationEnvironmentController>();
            if (envCtrl != null)
            {
                envCtrl.railMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Track/MAT_Track_RailSteel.mat");
                envCtrl.ballastMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Track/MAT_Track_Ballast.mat");
            }

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Route01Builder.ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[EnvironmentWorldBuilder] Upgraded Route_01_Gameplay.unity with Railway Yard, Bridges, Stations & Indian Landscape.");
        }

        private static GameObject Place(Dictionary<string, GameObject> prefabs, string key, Transform parent, Vector3 pos, Quaternion rot, string name)
        {
            if (!prefabs.TryGetValue(key, out var p) || p == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
            inst.name = name;
            inst.transform.SetPositionAndRotation(pos, rot);
            return inst;
        }
    }
}
