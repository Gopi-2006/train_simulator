using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.Core;
using IndianRailSim.UI;

namespace IndianRailSim.Editor
{
    public static class FleetShowcaseBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Fleet_Showcase.unity";
        private const string PrefabRoot = "Assets/_Project/Prefabs/Trains/Fleet";
        private const string FormDir = "Assets/_Project/Data/Fleet/Formations";
        private const string GroundMatPath = "Assets/_Project/Materials/Track/MAT_Track_Ground.mat";

        [MenuItem("IndianRailSim/Build Fleet_Showcase Scene")]
        public static void BuildShowcaseScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting
            var lightGo = new GameObject("Directional Light");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.65f;
            sun.color = new Color(1.0f, 0.97f, 0.93f);
            lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.52f);

            // Ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Showcase_Ground";
            ground.transform.localScale = new Vector3(30f, 1f, 35f);
            ground.transform.position = new Vector3(0f, 0f, 40f);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(GroundMatPath);
            if (groundMat != null) ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var showcaseRoot = new GameObject("Fleet_Showcase_Bays");

            // Row 1: Locomotives (Z = 0)
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/WAP4_Locomotive.prefab", "WAP-4", "Electric Locomotive", new Vector3(-32f, 0f, 0f));
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/WAP5_Locomotive_Only.prefab", "WAP-5", "Electric Locomotive", new Vector3(-16f, 0f, 0f));
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/WAP7_Locomotive_Only.prefab", "WAP-7", "Electric Locomotive", new Vector3(0f, 0f, 0f));
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/WAG9_Locomotive_Only.prefab", "WAG-9", "Heavy Freight Electric", new Vector3(16f, 0f, 0f));
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/WDM3A_Locomotive_Only.prefab", "WDM-3A", "Diesel-Electric", new Vector3(32f, 0f, 0f));

            // Row 2: Coaches & Wagons (Z = 38)
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/LHB_Coach_Base.prefab", "LHB / ICF Base Coach", "Shared Coach Model", new Vector3(-24f, 0f, 38f));
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/BOXN_Freight_Wagon.prefab", "BOXN Freight Wagon", "Dedicated Freight Wagon", new Vector3(-8f, 0f, 38f));
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/VB_Driving_Coach.prefab", "Vande Bharat Driving", "Integrated EMU", new Vector3(8f, 0f, 38f));
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/VB_Intermediate_Coach.prefab", "Vande Bharat Motor", "Integrated EMU", new Vector3(24f, 0f, 38f));

            // Row 3: Trainsets (Z = 78, separated cleanly from Row 1 & Row 2)
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/MEMU_Trainset.prefab", "MEMU Trainset", "25kV Suburban EMU", new Vector3(-22f, 0f, 78f));
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/DEMU_Trainset.prefab", "DEMU Trainset", "Diesel DMU", new Vector3(0f, 0f, 78f));
            SpawnBay(showcaseRoot.transform, $"{PrefabRoot}/Vande_Bharat_16_Coach.prefab", "Vande Bharat 16-Coach", "Complete Trainset", new Vector3(58f, 0f, 0f));

            // Overview Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.farClipPlane = 800f;
            camGo.transform.position = new Vector3(38f, 26f, -34f);
            camGo.transform.LookAt(new Vector3(0f, 2.5f, 28f));

            // Train Selection Menu UI + Preview Stage
            CreateSelectionMenuUI();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FleetShowcaseBuilder] Saved {ScenePath}.");
        }

        private static void SpawnBay(Transform parent, string prefabPath, string title, string category, Vector3 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[FleetShowcaseBuilder] Missing prefab at {prefabPath}");
                return;
            }

            var bay = new GameObject($"Bay_{title}");
            bay.transform.SetParent(parent, false);
            bay.transform.position = pos;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, bay.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(bay.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 6.2f, 0f);
            var tm = labelGo.AddComponent<TextMesh>();
            tm.text = $"{title}\n[{category}]";
            tm.fontSize = 36;
            tm.characterSize = 0.22f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
        }

        public static TrainSelectionMenu CreateSelectionMenuUI()
        {
            var previewStage = new GameObject("TrainPreviewStage");
            previewStage.transform.position = new Vector3(120f, 0f, 0f);

            var canvasGo = new GameObject("TrainSelectionCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            var menu = canvasGo.AddComponent<TrainSelectionMenu>();
            menu.previewStageAnchor = previewStage.transform;

            string[] formationNames =
            {
                "FM_WAP7_LHB_Express", "FM_WAP4_Passenger", "FM_WAP5_Express",
                "FM_WAG9_Freight", "FM_WDM3A_DieselPassenger", "FM_DoubleHeaded_WAG9",
                "FM_TopAndTail_WAP5", "FM_MEMU_8Car", "FM_DEMU_6Car", "FM_VandeBharat_16Coach"
            };
            foreach (string fn in formationNames)
            {
                var fc = AssetDatabase.LoadAssetAtPath<TrainFormationConfig>($"{FormDir}/{fn}.asset");
                if (fc != null) menu.availableFormations.Add(fc);
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var panel = CreatePanel("SelectionMenuPanel", canvasGo.transform, new Vector2(36f, 36f), new Vector2(560f, 520f), new Color(0.06f, 0.09f, 0.14f, 0.88f));
            menu.menuPanel = panel;

            menu.categoryTitleText = CreateText("CategoryTitle", panel.transform, font, 20, FontStyle.Bold, new Color(0.98f, 0.78f, 0.2f), new Vector2(20f, -18f), new Vector2(520f, 30f), "CATEGORY: All");
            menu.cardTrainNameText = CreateText("TrainName", panel.transform, font, 28, FontStyle.Bold, Color.white, new Vector2(20f, -58f), new Vector2(520f, 38f), "WAP-7 + 8 LHB Express");
            menu.cardTrainTypeText = CreateText("TrainType", panel.transform, font, 18, FontStyle.Normal, new Color(0.75f, 0.9f, 1f), new Vector2(20f, -104f), new Vector2(520f, 28f), "Category: PassengerTrains");
            menu.cardPowerTypeText = CreateText("PowerType", panel.transform, font, 18, FontStyle.Normal, new Color(0.75f, 0.95f, 0.8f), new Vector2(20f, -136f), new Vector2(520f, 28f), "25kV AC Electric");
            menu.cardMaxSpeedText = CreateText("MaxSpeed", panel.transform, font, 18, FontStyle.Normal, Color.white, new Vector2(20f, -168f), new Vector2(250f, 28f), "Max Speed: 140 km/h");
            menu.cardDifficultyText = CreateText("Difficulty", panel.transform, font, 18, FontStyle.Normal, new Color(1f, 0.85f, 0.45f), new Vector2(280f, -168f), new Vector2(250f, 28f), "Difficulty: Medium");
            menu.cardCoachCountText = CreateText("CoachCount", panel.transform, font, 18, FontStyle.Normal, Color.white, new Vector2(20f, -200f), new Vector2(520f, 28f), "Vehicles: 9");
            menu.cardSpecsText = CreateText("Specs", panel.transform, font, 16, FontStyle.Normal, new Color(0.85f, 0.88f, 0.92f), new Vector2(20f, -236f), new Vector2(520f, 90f), "Specs");

            // Category filter buttons
            string[] catLabels = { "All", "Electric", "Diesel", "Passenger", "Freight", "MEMU", "DEMU", "VandeBharat" };
            for (int i = 0; i < catLabels.Length; i++)
            {
                int row = i / 4;
                int col = i % 4;
                int catIdx = i;
                var btn = CreateButton($"BtnCat_{catLabels[i]}", panel.transform, font, catLabels[i],
                    new Vector2(20f + col * 130f, -340f - row * 42f), new Vector2(122f, 34f), new Color(0.14f, 0.24f, 0.38f, 1f));
                btn.onClick.AddListener(() => menu.SelectCategoryByInt(catIdx));
            }

            // Navigation & Action buttons
            CreateButton("BtnPrev", panel.transform, font, "< Prev", new Vector2(20f, -440f), new Vector2(115f, 44f), new Color(0.2f, 0.28f, 0.36f, 1f)).onClick.AddListener(menu.Previous);
            CreateButton("BtnNext", panel.transform, font, "Next >", new Vector2(145f, -440f), new Vector2(115f, 44f), new Color(0.2f, 0.28f, 0.36f, 1f)).onClick.AddListener(menu.Next);
            CreateButton("BtnRotate", panel.transform, font, "Rotate", new Vector2(270f, -440f), new Vector2(115f, 44f), new Color(0.24f, 0.24f, 0.36f, 1f)).onClick.AddListener(menu.ToggleRotatePreview);
            CreateButton("BtnSelect", panel.transform, font, "Select Train", new Vector2(395f, -440f), new Vector2(145f, 44f), new Color(0.12f, 0.52f, 0.26f, 1f)).onClick.AddListener(menu.SelectTrain);

            menu.SelectCategory(TrainCategory.All);
            return menu;
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y);
            rt.sizeDelta = size;
            return go;
        }

        private static Text CreateText(string name, Transform parent, Font font, int size, FontStyle style, Color col, Vector2 pos, Vector2 rectSize, string txt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.text = txt;
            t.alignment = TextAnchor.UpperLeft;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = rectSize;
            return t;
        }

        private static Button CreateButton(string name, Transform parent, Font font, string label, Vector2 pos, Vector2 size, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = bg;
            var btn = go.AddComponent<Button>();
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var tGo = new GameObject("Text");
            tGo.transform.SetParent(go.transform, false);
            var t = tGo.AddComponent<Text>();
            t.font = font;
            t.fontSize = 15;
            t.fontStyle = FontStyle.Bold;
            t.color = Color.white;
            t.text = label;
            t.alignment = TextAnchor.MiddleCenter;
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            return btn;
        }
    }
}
