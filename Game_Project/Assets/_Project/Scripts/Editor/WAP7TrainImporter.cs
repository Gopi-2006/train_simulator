using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IndianRailSim.Editor
{
    public static class WAP7TrainImporter
    {
        private const string FbxPath = "Assets/_Project/Art/Trains/Electric/WAP7/Indian_Passenger_Train.fbx";
        private const string TexDir = "Assets/_Project/Art/Trains/Electric/WAP7/Textures";
        private const string MatDir = "Assets/_Project/Materials/Trains/WAP7";
        private const string PrefabPath = "Assets/_Project/Prefabs/Trains/WAP7_Passenger_Train.prefab";

        [MenuItem("IndianRailSim/Import & Prepare WAP-7 Train Prefab")]
        public static void ImportAndPrepare()
        {
            ConfigureTextures();
            ConfigureFbxImporter();
            var materialMap = CreateAndConfigureURPMaterials();
            RemapFbxMaterials(materialMap);
            BuildAndVerifyPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WAP7Importer] Import, URP material setup, and prefab creation completed.");
        }

        private static void ConfigureTextures()
        {
            string[] pngs = Directory.GetFiles(TexDir, "*.png", SearchOption.TopDirectoryOnly);
            foreach (string full in pngs)
            {
                string assetPath = full.Replace('\\', '/');
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
                {
                    bool changed = false;
                    if (assetPath.EndsWith("Normal.png"))
                    {
                        if (ti.textureType != TextureImporterType.NormalMap)
                        {
                            ti.textureType = TextureImporterType.NormalMap;
                            changed = true;
                        }
                    }
                    if (ti.maxTextureSize != 1024)
                    {
                        ti.maxTextureSize = 1024;
                        changed = true;
                    }
                    if (changed) ti.SaveAndReimport();
                }
            }
        }

        private static void ConfigureFbxImporter()
        {
            if (AssetImporter.GetAtPath(FbxPath) is ModelImporter mi)
            {
                mi.globalScale = 1.0f;
                mi.useFileScale = true;
                mi.importBlendShapes = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.meshCompression = ModelImporterMeshCompression.Medium;
                mi.SaveAndReimport();
            }
        }

        private static Dictionary<string, Material> CreateAndConfigureURPMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Texture2D texDecal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/WAP7_Decals_Signage.png");
            Texture2D texDetail = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/WAP7_Metal_Detail.png");
            Texture2D texNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/WAP7_Metal_Normal.png");

            var specs = new (string name, Color col, float met, float smooth, bool glass, Color? emit, Texture2D mainTex, Texture2D bump)[]
            {
                ("MAT_WAP7_BodyWhite",   new Color(0.86f, 0.87f, 0.85f), 0.15f, 0.65f, false, null, texDetail, texNormal),
                ("MAT_WAP7_SignalRed",   new Color(0.68f, 0.04f, 0.04f), 0.15f, 0.68f, false, null, texDetail, texNormal),
                ("MAT_WAP7_AccentYellow",new Color(0.90f, 0.65f, 0.04f), 0.10f, 0.62f, false, null, null, null),
                ("MAT_WAP7_BlackMask",   new Color(0.04f, 0.04f, 0.05f), 0.10f, 0.55f, false, null, null, null),
                ("MAT_WAP7_DarkMetal",   new Color(0.09f, 0.095f,0.10f), 0.75f, 0.48f, false, null, null, null),
                ("MAT_WAP7_BogieGrey",   new Color(0.14f, 0.145f,0.155f),0.65f, 0.42f, false, null, texDetail, texNormal),
                ("MAT_WAP7_WheelSteel",  new Color(0.58f, 0.60f, 0.63f), 0.95f, 0.75f, false, null, null, null),
                ("MAT_WAP7_Chrome",      new Color(0.85f, 0.87f, 0.90f), 0.98f, 0.88f, false, null, null, null),
                ("MAT_WAP7_Copper",      new Color(0.72f, 0.35f, 0.18f), 0.92f, 0.72f, false, null, null, null),
                ("MAT_WAP7_Rubber",      new Color(0.03f, 0.03f, 0.03f), 0.00f, 0.15f, false, null, null, null),
                ("MAT_WAP7_Glass",       new Color(0.72f, 0.85f, 0.90f, 0.32f), 0.00f, 0.95f, true, null, null, null),
                ("MAT_WAP7_Insulator",   new Color(0.35f, 0.12f, 0.08f), 0.00f, 0.78f, false, null, null, null),
                ("MAT_WAP7_VentGrill",   new Color(0.18f, 0.19f, 0.20f), 0.55f, 0.52f, false, null, null, null),
                ("MAT_WAP7_HeadlightEmit", new Color(1.0f, 0.96f, 0.85f), 0.0f, 0.90f, false, new Color(1.0f, 0.95f, 0.82f) * 3.0f, null, null),
                ("MAT_WAP7_MarkerRed",   new Color(0.90f, 0.05f, 0.05f), 0.0f, 0.85f, false, new Color(1.0f, 0.05f, 0.05f) * 2.0f, null, null),
                ("MAT_WAP7_CabWall",     new Color(0.72f, 0.74f, 0.70f), 0.05f, 0.35f, false, null, null, null),
                ("MAT_WAP7_ControlDesk", new Color(0.16f, 0.18f, 0.20f), 0.35f, 0.55f, false, null, null, null),
                ("MAT_WAP7_SeatFabric",  new Color(0.12f, 0.18f, 0.30f), 0.00f, 0.18f, false, null, null, null),
                ("MAT_WAP7_GaugeEmit",   new Color(0.85f, 0.95f, 1.00f), 0.00f, 0.90f, false, new Color(0.45f, 0.85f, 1.0f) * 1.8f, null, null),
                ("MAT_WAP7_CabLightEmit",new Color(1.0f, 0.94f, 0.80f),  0.00f, 0.90f, false, new Color(1.0f, 0.92f, 0.75f) * 2.5f, null, null),
                ("MAT_WAP7_Decals",      Color.white, 0.25f, 0.65f, false, null, texDecal, null),
                ("MAT_LHB_Blue",         new Color(0.06f, 0.22f, 0.52f), 0.18f, 0.65f, false, null, texDetail, texNormal),
                ("MAT_LHB_Grey",         new Color(0.72f, 0.74f, 0.76f), 0.22f, 0.62f, false, null, texDetail, texNormal),
                ("MAT_LHB_AccentStripe", new Color(0.85f, 0.86f, 0.88f), 0.10f, 0.68f, false, null, null, null),
                ("MAT_LHB_Door",         new Color(0.82f, 0.58f, 0.08f), 0.15f, 0.62f, false, null, null, null),
                ("MAT_LHB_Roof",         new Color(0.45f, 0.47f, 0.49f), 0.35f, 0.48f, false, null, texDetail, texNormal),
                ("MAT_LHB_WindowGlass",  new Color(0.08f, 0.14f, 0.18f, 0.45f), 0.05f, 0.94f, true, null, null, null),
                ("MAT_LHB_Seat",         new Color(0.08f, 0.28f, 0.55f), 0.00f, 0.20f, false, null, null, null),
                ("MAT_LHB_InteriorWall", new Color(0.82f, 0.82f, 0.78f), 0.00f, 0.35f, false, null, null, null),
                ("MAT_LHB_CeilingLight", new Color(1.0f, 0.96f, 0.85f),  0.00f, 0.90f, false, new Color(1.0f, 0.95f, 0.82f) * 2.2f, null, null),
                ("MAT_LHB_LuggageRack",  new Color(0.68f, 0.70f, 0.72f), 0.85f, 0.70f, false, null, null, null),
            };

            var map = new Dictionary<string, Material>();
            foreach (var s in specs)
            {
                string path = $"{MatDir}/{s.name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = urpLit;
                }

                mat.SetColor("_BaseColor", s.col);
                mat.SetFloat("_Metallic", s.met);
                mat.SetFloat("_Smoothness", s.smooth);
                mat.enableInstancing = true;

                if (s.mainTex != null) mat.SetTexture("_BaseMap", s.mainTex);
                if (s.bump != null)
                {
                    mat.SetTexture("_BumpMap", s.bump);
                    mat.SetFloat("_BumpScale", 0.3f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (s.glass)
                {
                    mat.SetFloat("_Surface", 1f); // Transparent
                    mat.SetFloat("_Blend", 0f);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                    mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                if (s.emit.HasValue)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", s.emit.Value);
                }

                EditorUtility.SetDirty(mat);
                map[s.name] = mat;
            }
            return map;
        }

        private static void RemapFbxMaterials(Dictionary<string, Material> map)
        {
            if (AssetImporter.GetAtPath(FbxPath) is ModelImporter mi)
            {
                foreach (var kv in map)
                {
                    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                }
                mi.SaveAndReimport();
            }
        }

        private static void BuildAndVerifyPrefab()
        {
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError("[WAP7Importer] Failed to load FBX at " + FbxPath);
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            instance.name = "WAP7_Passenger_Train";

            // Disable LOD1/LOD2/UCX helper objects in default active hierarchy
            int childCount = instance.transform.childCount;
            int locoParts = 0, coachRoots = 0, wheels = 0, bogies = 0, pantos = 0, couplers = 0;

            for (int i = 0; i < childCount; i++)
            {
                Transform t = instance.transform.GetChild(i);
                string n = t.name;
                if (n.StartsWith("LOD") || n.StartsWith("UCX_"))
                {
                    t.gameObject.SetActive(false);
                    continue;
                }

                if (n.StartsWith("WAP7_")) locoParts++;
                if (n.StartsWith("Coach_") && n.EndsWith("_Root"))
                {
                    coachRoots++;
                    // Add simplified BoxCollider per coach
                    var bc = t.gameObject.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0f, 2.25f, 0f);
                    bc.size = new Vector3(3.24f, 3.30f, 23.54f);
                }
            }

            // Add simplified BoxCollider for the WAP-7 locomotive
            var locoCol = instance.AddComponent<BoxCollider>();
            locoCol.center = new Vector3(0f, 2.35f, 0f);
            locoCol.size = new Vector3(3.15f, 3.40f, 20.56f);

            foreach (Transform t in instance.GetComponentsInChildren<Transform>(false))
            {
                if (t.name.Contains("_Wheel_")) wheels++;
                else if (t.name.Contains("_Bogie_")) bogies++;
                else if (t.name.StartsWith("WAP7_Pantograph_") && !t.name.Contains("Arm") && !t.name.Contains("PanHead")) pantos++;
                else if (t.name.Contains("_Coupler")) couplers++;
            }

            // Compute combined render bounds
            Bounds b = new Bounds(instance.transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(false))
            {
                if (!hasBounds) { b = r.bounds; hasBounds = true; }
                else b.Encapsulate(r.bounds);
            }

            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            Object.DestroyImmediate(instance);

            Debug.Log($"[WAP7Importer] Report -> LocoParts:{locoParts}, Coaches:{coachRoots}, Bogies:{bogies}, Wheels:{wheels}, Pantographs:{pantos}, Couplers:{couplers}, BoundsSize:{b.size}");
        }
    }
}
