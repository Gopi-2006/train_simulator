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
using IndianRailSim.World;

namespace IndianRailSim.Editor
{
    public static class LongRouteTerrainBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Route_02_Long_10km.unity";
        public const string RouteAssetPath = "Assets/_Project/Data/Routes/Route_02_10km.asset";
        public const string TerrainConfigPath = "Assets/_Project/Terrain/TerrainConfig_Default.asset";

        private const string TexDir = "Assets/_Project/Terrain/Textures";
        private const string LayerDir = "Assets/_Project/Terrain/Layers";
        private const string DataDir = "Assets/_Project/Terrain/Data";
        private const string EnvPrefabDir = "Assets/_Project/Prefabs/Environment";
        private const string StationPrefabDir = "Assets/_Project/Prefabs/Station";
        private const string OHEPrefabDir = "Assets/_Project/Prefabs/OHE";
        private const string TrackCompDir = "Assets/_Project/Prefabs/Track/Components";
        private const string Wap7PrefabPath = "Assets/_Project/Prefabs/Trains/WAP7_Passenger_Train.prefab";

        [MenuItem("IndianRailSim/Stage 13 - Build 10km Terrain Route & Streaming")]
        public static void BuildLongRouteAndTerrain()
        {
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(LayerDir);
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory("Assets/_Project/Data/Routes");

            TerrainConfig tCfg = CreateOrLoadTerrainConfig();
            TerrainLayer[] layers = CreatePBRTerrainLayers();
            Build10KmScene(tCfg, layers);
        }

        public static TerrainConfig CreateOrLoadTerrainConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TerrainConfig>(TerrainConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<TerrainConfig>();
                AssetDatabase.CreateAsset(cfg, TerrainConfigPath);
            }
            cfg.tileLengthMeters = 1000f;
            cfg.tileWidthMeters = 600f;
            cfg.maxTerrainHeightMeters = 40f;
            cfg.heightmapResolution = 129;
            cfg.alphamapResolution = 64;
            cfg.trackClearanceHalfWidthMeters = 7.0f;
            cfg.embankmentBlendWidthMeters = 18.0f;
            cfg.trackSubgradeOffsetMeters = 0.55f;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return cfg;
        }

        private static TerrainLayer[] CreatePBRTerrainLayers()
        {
            var specs = new (string name, Color c1, Color c2, float tileSize, float smooth, float bump)[]
            {
                ("TL_Grass",       new Color(0.24f, 0.42f, 0.16f), new Color(0.30f, 0.48f, 0.20f), 14f, 0.18f, 0.4f),
                ("TL_RedSoil",     new Color(0.52f, 0.26f, 0.16f), new Color(0.44f, 0.21f, 0.13f), 12f, 0.15f, 0.5f),
                ("TL_Rocky",       new Color(0.42f, 0.42f, 0.40f), new Color(0.32f, 0.32f, 0.30f), 10f, 0.28f, 0.7f),
                ("TL_Agricultural",new Color(0.32f, 0.50f, 0.18f), new Color(0.24f, 0.40f, 0.14f), 22f, 0.16f, 0.3f),
                ("TL_Gravel",      new Color(0.48f, 0.46f, 0.43f), new Color(0.38f, 0.36f, 0.34f), 8f,  0.22f, 0.6f),
                ("TL_Embankment",  new Color(0.36f, 0.31f, 0.26f), new Color(0.28f, 0.24f, 0.20f), 10f, 0.25f, 0.55f),
            };

            var layers = new TerrainLayer[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                string albPath = $"{TexDir}/{s.name}_Albedo.png";
                string nrmPath = $"{TexDir}/{s.name}_Normal.png";
                GeneratePBRTexturePair(albPath, nrmPath, s.c1, s.c2, s.bump, i * 17 + 3);

                string layerPath = $"{LayerDir}/{s.name}.terrainlayer";
                var tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
                if (tl == null)
                {
                    tl = new TerrainLayer();
                    AssetDatabase.CreateAsset(tl, layerPath);
                }
                tl.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
                tl.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
                tl.tileSize = new Vector2(s.tileSize, s.tileSize);
                tl.smoothness = s.smooth;
                tl.metallic = 0.02f;
                EditorUtility.SetDirty(tl);
                layers[i] = tl;
            }
            AssetDatabase.SaveAssets();
            return layers;
        }

        private static void GeneratePBRTexturePair(string albPath, string nrmPath, Color c1, Color c2, float bumpStrength, int seed)
        {
            const int res = 256;
            if (!File.Exists(albPath) || !File.Exists(nrmPath))
            {
                var alb = new Texture2D(res, res, TextureFormat.RGBA32, false);
                var nrm = new Texture2D(res, res, TextureFormat.RGBA32, false);
                float[,] h = new float[res, res];

                for (int y = 0; y < res; y++)
                {
                    for (int x = 0; x < res; x++)
                    {
                        float n1 = Mathf.PerlinNoise((x + seed * 31) * 0.06f, (y + seed * 17) * 0.06f);
                        float n2 = Mathf.PerlinNoise((x + seed * 13) * 0.18f, (y + seed * 29) * 0.18f);
                        float v = n1 * 0.65f + n2 * 0.35f;
                        h[x, y] = v;
                        alb.SetPixel(x, y, Color.Lerp(c1, c2, v));
                    }
                }

                for (int y = 0; y < res; y++)
                {
                    for (int x = 0; x < res; x++)
                    {
                        float dx = (h[(x + 1) % res, y] - h[(x - 1 + res) % res, y]) * bumpStrength;
                        float dy = (h[x, (y + 1) % res] - h[x, (y - 1 + res) % res]) * bumpStrength;
                        Vector3 vec = new Vector3(-dx, -dy, 1f).normalized * 0.5f + Vector3.one * 0.5f;
                        nrm.SetPixel(x, y, new Color(vec.x, vec.y, vec.z, 1f));
                    }
                }

                alb.Apply(); nrm.Apply();
                File.WriteAllBytes(albPath, alb.EncodeToPNG());
                File.WriteAllBytes(nrmPath, nrm.EncodeToPNG());
                Object.DestroyImmediate(alb);
                Object.DestroyImmediate(nrm);
                AssetDatabase.ImportAsset(albPath);
                AssetDatabase.ImportAsset(nrmPath);
            }

            if (AssetImporter.GetAtPath(albPath) is TextureImporter ai && ai.maxTextureSize != 256)
            {
                ai.maxTextureSize = 256;
                ai.SaveAndReimport();
            }
            if (AssetImporter.GetAtPath(nrmPath) is TextureImporter ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.maxTextureSize = 256;
                ni.SaveAndReimport();
            }
        }

        private static void Build10KmScene(TerrainConfig tCfg, TerrainLayer[] layers)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(46f, -35f, 0f);

            // Core Permanent Railway Network (never unloaded)
            var netRoot = new GameObject("Core_Railway_Network");
            var splines = new List<TrackSpline>();
            var railPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{TrackCompDir}/Rail_Section_10m.prefab");
            var sleeperPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{TrackCompDir}/Concrete_Sleeper.prefab");
            var ballastPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{TrackCompDir}/Ballast_Bed_10m.prefab");
            var turnoutPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Track/Modules/Track_Turnout_Left.prefab");

            Vector3 cursorPos = Vector3.zero;
            Quaternion cursorRot = Quaternion.identity;

            TrackSpline AddSplineSegment(string segName, List<Vector3> localCtrl, float speedLimit, bool populateTrack = true)
            {
                var go = new GameObject(segName);
                go.transform.SetParent(netRoot.transform, false);
                go.transform.SetPositionAndRotation(cursorPos, cursorRot);
                var sp = go.AddComponent<TrackSpline>();
                sp.controlPoints = localCtrl;
                sp.speedLimitKmh = speedLimit;
                sp.BakeSpline(24);
                splines.Add(sp);

                if (populateTrack)
                {
                    int steps = Mathf.Max(1, Mathf.RoundToInt(sp.TotalLength / 10f));
                    for (int s = 0; s < steps; s++)
                    {
                        float d = s * 10f + 5f;
                        if (d > sp.TotalLength) break;
                        sp.SampleAtDistance(d, out Vector3 p, out Quaternion r, out _);
                        var bal = (GameObject)PrefabUtility.InstantiatePrefab(ballastPrefab, go.transform);
                        bal.transform.SetPositionAndRotation(p - Vector3.up * 0.16f, r);
                        var rl = (GameObject)PrefabUtility.InstantiatePrefab(railPrefab, go.transform);
                        rl.transform.SetPositionAndRotation(p, r);
                        var sl = (GameObject)PrefabUtility.InstantiatePrefab(sleeperPrefab, go.transform);
                        sl.transform.SetPositionAndRotation(p - Vector3.up * 0.08f, r);
                    }
                }

                sp.SampleAtDistance(sp.TotalLength, out cursorPos, out cursorRot, out _);
                return sp;
            }

            // Build 10,000m (10 km) varied, connected TrackSpline corridor:
            // 0..800m: BNC Starting Station + Urban
            for (int i = 0; i < 4; i++) AddSplineSegment($"Seg_00_BNC_{i}", StraightPts(200f), 80f);
            // 800..830m: Turnout Left into Yard
            var turnGo = (GameObject)PrefabUtility.InstantiatePrefab(turnoutPrefab, netRoot.transform);
            turnGo.name = "Yard_Entry_Turnout";
            turnGo.transform.SetPositionAndRotation(cursorPos, cursorRot);
            var junction = turnGo.GetComponent<TrackJunction>();
            splines[splines.Count - 1].endJunction = junction;
            junction.mainBranch.speedLimitKmh = 90f;
            junction.mainBranch.BakeSpline();
            splines.Add(junction.mainBranch);
            junction.mainBranch.SampleAtDistance(junction.mainBranch.TotalLength, out cursorPos, out cursorRot, out _);

            // 830..2500m: Yard adjacent + Level Crossing + Agricultural
            AddSplineSegment("Seg_01_YardBypass", StraightPts(470f), 100f);
            AddSplineSegment("Seg_02_AgriWest", StraightPts(1200f), 120f);
            // 2500..3500m: Sweeping Curve + Road Overbridge
            AddSplineSegment("Seg_03_CurveA", ArcPts(900f, 22f, 1f, 8), 95f);
            AddSplineSegment("Seg_04_PostCurve", StraightPts(655f), 110f);
            // 3500..4500m: Gradient Climb & Descent (1.2%)
            AddSplineSegment("Seg_05_GradUp", new List<Vector3> { Vector3.zero, new Vector3(0, 3f, 250f), new Vector3(0, 6f, 500f) }, 110f);
            AddSplineSegment("Seg_06_GradDown", new List<Vector3> { Vector3.zero, new Vector3(0, -3f, 250f), new Vector3(0, -6f, 500f) }, 110f);
            // 4500..5500m: BYPL Intermediate Station
            AddSplineSegment("Seg_07_BYPL", StraightPts(1000f), 80f);
            // 5500..7000m: River Bridge + Valley
            AddSplineSegment("Seg_08_RiverCorridor", StraightPts(1500f), 100f);
            // 7000..8500m: High-Speed Agricultural Straight
            AddSplineSegment("Seg_09_HighSpeed", StraightPts(1500f), 130f);
            // 8500..10000m: Approach Curve + KJM Destination Station
            AddSplineSegment("Seg_10_CurveB", ArcPts(800f, 18f, -1f, 8), 90f);
            AddSplineSegment("Seg_11_KJM_Final", StraightPts(1250f), 65f);

            // Compute exact spline lengths and sample table for terrain clearance
            float totalLen = 0f;
            var splineStarts = new List<float>();
            foreach (var sp in splines)
            {
                splineStarts.Add(totalLen);
                totalLen += sp.TotalLength;
            }

            // Sample polyline points every 10m along the 10km route for fast terrain height & distance queries
            var routeSamples = new List<Vector3>();
            for (float d = 0f; d <= totalLen; d += 10f)
            {
                SampleChain(splines, splineStarts, d, out Vector3 pos, out _);
                routeSamples.Add(pos);
            }

            // Build 10 Sculpted Unity Terrain Tiles (each 1000m along route, 600m wide)
            var terrains = new List<Terrain>();
            var terrainRoot = new GameObject("Terrain_Tiles");
            int numTiles = 10;
            for (int t = 0; t < numTiles; t++)
            {
                float tileStartD = t * 1000f;
                SampleChain(splines, splineStarts, Mathf.Min(totalLen, tileStartD + 500f), out Vector3 midPos, out _);
                Terrain ter = CreateSculptedTerrainTile(t, tileStartD, midPos, tCfg, layers, routeSamples);
                ter.transform.SetParent(terrainRoot.transform, false);
                terrains.Add(ter);
            }

            // Build 20 Modular World Chunks (500m each) with Scenery, Bridges, Yard & Vegetation
            var chunkRoot = new GameObject("World_Chunks");
            var chunks = new List<RailwayWorldChunk>();
            var treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvPrefabDir}/Landscape/Env_Tree_Banyan.prefab");
            var bushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvPrefabDir}/Landscape/Env_Bush_Cluster.prefab");
            var rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvPrefabDir}/Landscape/Env_Rock_Outcrop.prefab");
            var housePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvPrefabDir}/Landscape/Env_Village_House.prefab");
            var riverBridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvPrefabDir}/Bridges/Env_River_Bridge.prefab");
            var robPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvPrefabDir}/Bridges/Env_Road_Overbridge.prefab");
            var shedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvPrefabDir}/Railway/Env_Maintenance_Shed.prefab");

            for (int c = 0; c < 20; c++)
            {
                float cStart = c * 500f;
                float cEnd = cStart + 500f;
                var cGo = new GameObject($"WorldChunk_{c:00}_{cStart:0}m");
                cGo.transform.SetParent(chunkRoot.transform, false);
                var chunk = cGo.AddComponent<RailwayWorldChunk>();
                chunk.chunkIndex = c;
                chunk.startDistanceMeters = cStart;
                chunk.endDistanceMeters = cEnd;

                var scenery = new GameObject("Scenery");
                scenery.transform.SetParent(cGo.transform, false);
                chunk.sceneryRoot = scenery;

                int tileIdx = Mathf.Clamp(c / 2, 0, terrains.Count - 1);
                if (c % 2 == 0) chunk.terrainTile = terrains[tileIdx];

                // Controlled vegetation with strict >= 12m track clearance
                int vegCount = 0;
                for (float d = cStart + 30f; d < cEnd - 20f; d += 55f)
                {
                    if (d > totalLen) break;
                    SampleChain(splines, splineStarts, d, out Vector3 p, out Quaternion r);
                    float side = ((int)d % 2 == 0) ? -1f : 1f;
                    float lat = side * (16f + (d % 18f));
                    Vector3 vPos = p + (r * new Vector3(lat, 0f, 0f));

                    if (treePrefab != null)
                    {
                        var tr = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab, scenery.transform);
                        tr.transform.position = vPos;
                        vegCount++;
                    }
                    if (bushPrefab != null)
                    {
                        var bs = (GameObject)PrefabUtility.InstantiatePrefab(bushPrefab, scenery.transform);
                        bs.transform.position = p + (r * new Vector3(-side * 13f, 0f, 8f));
                        vegCount++;
                    }
                }

                // Special landmarks per corridor section
                if (c == 2 && shedPrefab != null)
                {
                    SampleChain(splines, splineStarts, 1100f, out Vector3 spPos, out Quaternion spRot);
                    var sh = (GameObject)PrefabUtility.InstantiatePrefab(shedPrefab, scenery.transform);
                    sh.transform.SetPositionAndRotation(spPos + spRot * new Vector3(-16f, 0f, 0f), spRot);
                }
                if (c == 6 && robPrefab != null)
                {
                    SampleChain(splines, splineStarts, 3100f, out Vector3 rbPos, out Quaternion rbRot);
                    var rb = (GameObject)PrefabUtility.InstantiatePrefab(robPrefab, scenery.transform);
                    rb.transform.SetPositionAndRotation(rbPos, rbRot);
                }
                if (c == 11 && riverBridgePrefab != null)
                {
                    SampleChain(splines, splineStarts, 5800f, out Vector3 rvPos, out Quaternion rvRot);
                    var rv = (GameObject)PrefabUtility.InstantiatePrefab(riverBridgePrefab, scenery.transform);
                    rv.transform.SetPositionAndRotation(rvPos, rvRot);
                }
                if (c == 9 && housePrefab != null)
                {
                    SampleChain(splines, splineStarts, 4700f, out Vector3 hPos, out Quaternion hRot);
                    var hs = (GameObject)PrefabUtility.InstantiatePrefab(housePrefab, scenery.transform);
                    hs.transform.SetPositionAndRotation(hPos + hRot * new Vector3(-28f, 0f, 0f), hRot);
                }
                if (c % 4 == 3 && rockPrefab != null)
                {
                    SampleChain(splines, splineStarts, cStart + 250f, out Vector3 rkPos, out Quaternion rkRot);
                    var rk = (GameObject)PrefabUtility.InstantiatePrefab(rockPrefab, scenery.transform);
                    rk.transform.position = rkPos + rkRot * new Vector3(22f, 0f, 0f);
                }

                chunk.vegetationCount = vegCount;
                chunks.Add(chunk);
            }

            // Stations (BNC @ 300m, BYPL @ 4800m, KJM @ 9500m) + Signals + OHE
            var pfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{StationPrefabDir}/Station_Platform_Module.prefab");
            var sigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{StationPrefabDir}/Signal_3Aspect.prefab");

            var bncStn = SpawnStation("Station_BNC_Start", "Bengaluru Cant.", "BNC", splines, splineStarts, 200f, pfPrefab, netRoot.transform);
            var byplStn = SpawnStation("Station_BYPL_Mid", "Baiyappanahalli", "BYPL", splines, splineStarts, 4700f, pfPrefab, netRoot.transform);
            var kjmStn = SpawnStation("Station_KJM_End", "Krishnarajapuram", "KJM", splines, splineStarts, 9400f, pfPrefab, netRoot.transform);

            var sigList = new List<RailwaySignalController>();
            float[] sigDists = { 760f, 2450f, 4650f, 6900f, 9350f };
            for (int i = 0; i < sigDists.Length; i++)
            {
                SampleChain(splines, splineStarts, sigDists[i], out Vector3 sp, out Quaternion sr);
                var sGo = (GameObject)PrefabUtility.InstantiatePrefab(sigPrefab, netRoot.transform);
                sGo.name = $"S-{i + 1:00}_LongRoute";
                sGo.transform.SetPositionAndRotation(sp + sr * new Vector3(2.4f, 0f, 0f), sr);
                var sc = sGo.GetComponent<RailwaySignalController>();
                sc.signalId = sGo.name;
                sc.splineDistanceMeters = sigDists[i];
                sigList.Add(sc);
            }

            // Continuous 10 km OHE Wire Mesh
            var wireGo = new GameObject("Route10km_OHE_Wires");
            wireGo.transform.SetParent(netRoot.transform, false);
            var wg = wireGo.AddComponent<OHEWireGenerator>();
            wg.contactWireMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/OHE/MAT_OHE_ContactCopper.mat");
            wg.catenaryWireMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/OHE/MAT_OHE_GalvanizedSteel.mat");
            wg.GenerateOHEMesh(splines, "Route10km_OHE_Mesh");

            var secCtrl = netRoot.AddComponent<OHESectionController>();

            // RouteConfig for 10 km Mission
            var routeCfg = CreateOrUpdate10KmRouteConfig(totalLen);

            // WAP-7 Train + World Streaming + Mission Manager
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

            var worldMgrGo = new GameObject("RailwayWorldManager");
            var worldMgr = worldMgrGo.AddComponent<RailwayWorldManager>();
            var streamCtrl = worldMgrGo.AddComponent<RailwayWorldStreamingController>();
            worldMgr.terrainConfig = tCfg;
            worldMgr.streamingController = streamCtrl;
            worldMgr.sceneTerrains.AddRange(terrains);
            streamCtrl.trackedTrain = trainCtrl;
            streamCtrl.RegisterChunks(chunks);

            var missionGo = new GameObject("RailwayMissionManager");
            var missionMgr = missionGo.AddComponent<RailwayMissionManager>();
            var journeyCtrl = missionGo.AddComponent<RailwayJourneyController>();
            missionMgr.activeRoute = routeCfg;
            missionMgr.selectedFormation = AssetDatabase.LoadAssetAtPath<TrainFormationConfig>("Assets/_Project/Data/Fleet/Formations/FM_WAP7_LHB_Express.asset");
            missionMgr.trainController = trainCtrl;
            missionMgr.journeyController = journeyCtrl;
            missionMgr.startingSpline = splines[0];
            missionMgr.routeSignals = sigList;
            missionMgr.oheSectionController = secCtrl;
            missionMgr.StartMission(routeCfg);

            streamCtrl.UpdateStreamingAtDistance(routeCfg.initialSpawnLeadMeters, couplingCtrl.TotalLengthMeters);
            worldMgr.ApplyQualityLevel(WorldQualityLevel.Medium);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.farClipPlane = 1500f;
            camCtrl.SnapNow();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[LongRouteTerrainBuilder] Saved {ScenePath} | TotalLength:{totalLen:F2}m, Splines:{splines.Count}, Terrains:{terrains.Count}, Chunks:{chunks.Count}");
        }

        private static Terrain CreateSculptedTerrainTile(int tileIndex, float startD, Vector3 midPos, TerrainConfig cfg, TerrainLayer[] layers, List<Vector3> routeSamples)
        {
            var td = new TerrainData();
            td.heightmapResolution = cfg.heightmapResolution;
            td.alphamapResolution = cfg.alphamapResolution;
            td.size = new Vector3(cfg.tileWidthMeters, cfg.maxTerrainHeightMeters, cfg.tileLengthMeters);
            td.terrainLayers = layers;

            int hRes = td.heightmapResolution;
            float[,] heights = new float[hRes, hRes];
            float baseOffsetY = 10f; // Allow -10m river valleys below Y=0

            Vector3 origin = new Vector3(midPos.x - cfg.tileWidthMeters * 0.5f, -baseOffsetY, midPos.z - cfg.tileLengthMeters * 0.5f);

            // Heightmap sculpting with strict TrackClearanceHalfWidth
            for (int z = 0; z < hRes; z++)
            {
                float wz = origin.z + (z / (float)(hRes - 1)) * cfg.tileLengthMeters;
                for (int x = 0; x < hRes; x++)
                {
                    float wx = origin.x + (x / (float)(hRes - 1)) * cfg.tileWidthMeters;

                    float minDistSq = float.MaxValue;
                    float nearestRailY = 0f;
                    for (int s = 0; s < routeSamples.Count; s++)
                    {
                        float dx = wx - routeSamples[s].x;
                        float dz = wz - routeSamples[s].z;
                        float d2 = dx * dx + dz * dz;
                        if (d2 < minDistSq)
                        {
                            minDistSq = d2;
                            nearestRailY = routeSamples[s].y;
                        }
                    }

                    float distToTrack = Mathf.Sqrt(minDistSq);
                    float trackSubgradeY = nearestRailY - cfg.trackSubgradeOffsetMeters;

                    // River valley depression near 5800m
                    float riverDepress = (wz > 5740f && wz < 5860f) ? -4.5f * Mathf.Sin(((wz - 5740f) / 120f) * Mathf.PI) : 0f;

                    float hills = (Mathf.PerlinNoise(wx * 0.004f, wz * 0.004f) - 0.35f) * 18f;
                    float naturalY = nearestRailY + hills + riverDepress;

                    float finalY;
                    if (distToTrack <= cfg.trackClearanceHalfWidthMeters)
                    {
                        finalY = wz > 5760f && wz < 5840f ? trackSubgradeY - 3.5f : trackSubgradeY;
                    }
                    else if (distToTrack <= cfg.embankmentBlendWidthMeters)
                    {
                        float blend = (distToTrack - cfg.trackClearanceHalfWidthMeters) / (cfg.embankmentBlendWidthMeters - cfg.trackClearanceHalfWidthMeters);
                        float smooth = blend * blend * (3f - 2f * blend);
                        finalY = Mathf.Lerp(trackSubgradeY, naturalY, smooth);
                    }
                    else
                    {
                        finalY = naturalY;
                    }

                    heights[z, x] = Mathf.Clamp01((finalY + baseOffsetY) / cfg.maxTerrainHeightMeters);
                }
            }
            td.SetHeights(0, 0, heights);

            // Splat alphamap painting across 6 layers
            int aRes = td.alphamapResolution;
            float[,,] alpha = new float[aRes, aRes, layers.Length];
            for (int z = 0; z < aRes; z++)
            {
                float wz = origin.z + (z / (float)(aRes - 1)) * cfg.tileLengthMeters;
                for (int x = 0; x < aRes; x++)
                {
                    float wx = origin.x + (x / (float)(aRes - 1)) * cfg.tileWidthMeters;
                    float hNorm = td.GetInterpolatedHeight(x / (float)(aRes - 1), z / (float)(aRes - 1));
                    float n = Mathf.PerlinNoise(wx * 0.02f, wz * 0.02f);

                    if (hNorm > 0.45f) { alpha[z, x, 2] = 0.7f; alpha[z, x, 1] = 0.3f; } // Rocky + RedSoil
                    else if (n > 0.55f) { alpha[z, x, 3] = 0.8f; alpha[z, x, 0] = 0.2f; } // Agricultural + Grass
                    else { alpha[z, x, 0] = 0.7f; alpha[z, x, 5] = 0.3f; } // Grass + Embankment
                }
            }
            td.SetAlphamaps(0, 0, alpha);

            string tdPath = $"{DataDir}/TerrainTile_{tileIndex:00}.asset";
            AssetDatabase.CreateAsset(td, tdPath);

            GameObject terGo = Terrain.CreateTerrainGameObject(td);
            terGo.name = $"TerrainTile_{tileIndex:00}_{startD:0}m";
            terGo.transform.position = origin;
            return terGo.GetComponent<Terrain>();
        }

        private static RouteConfig CreateOrUpdate10KmRouteConfig(float totalLen)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<RouteConfig>(RouteAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<RouteConfig>();
                AssetDatabase.CreateAsset(cfg, RouteAssetPath);
            }
            cfg.routeId = "ROUTE_02_10KM";
            cfg.routeName = "Bengaluru Cant. - Krishnarajapuram (10 km Long Corridor)";
            cfg.startingStation = "Bengaluru Cant. (BNC)";
            cfg.destinationStation = "Krishnarajapuram (KJM)";
            cfg.totalLengthMeters = totalLen;
            cfg.initialSpawnLeadMeters = 320f;
            cfg.stationStops = new List<RouteStationStop>
            {
                new RouteStationStop { stationName = "Bengaluru Cant.", stationCode = "BNC", platformNumber = 1, stopDistanceMeters = 550f, scheduledArrivalMinutes = 0f, scheduledDepartureMinutes = 1f },
                new RouteStationStop { stationName = "Baiyappanahalli", stationCode = "BYPL", platformNumber = 1, stopDistanceMeters = 5050f, scheduledArrivalMinutes = 7f, scheduledDepartureMinutes = 8f },
                new RouteStationStop { stationName = "Krishnarajapuram", stationCode = "KJM", platformNumber = 1, stopDistanceMeters = 9750f, scheduledArrivalMinutes = 14f, scheduledDepartureMinutes = 14f }
            };
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static RailwayStationController SpawnStation(string objName, string stnName, string code, List<TrackSpline> splines, List<float> starts, float dist, GameObject pfPrefab, Transform parent)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            var sc = go.AddComponent<RailwayStationController>();
            sc.stationName = stnName;
            sc.stationCode = code;
            sc.stationZoneStartMeters = dist - 50f;
            sc.stationZoneEndMeters = dist + 450f;

            SampleChain(splines, starts, dist, out Vector3 pos, out Quaternion rot);
            var pfGo = (GameObject)PrefabUtility.InstantiatePrefab(pfPrefab, go.transform);
            pfGo.transform.SetPositionAndRotation(pos, rot);
            var pf = pfGo.GetComponent<RailwayPlatform>();
            pf.alignedSpline = null; // Keep exact chain position
            pf.RebuildPlatform(PlatformLengthPreset.Length400m);
            sc.platforms.Add(pf);
            return sc;
        }

        private static void SampleChain(List<TrackSpline> splines, List<float> starts, float dist, out Vector3 pos, out Quaternion rot)
        {
            float clamped = Mathf.Max(0f, dist);
            for (int i = splines.Count - 1; i >= 0; i--)
            {
                if (clamped >= starts[i])
                {
                    splines[i].SampleAtDistance(clamped - starts[i], out pos, out rot, out _);
                    return;
                }
            }
            pos = Vector3.zero;
            rot = Quaternion.identity;
        }

        private static List<Vector3> StraightPts(float len) => new List<Vector3> { Vector3.zero, new Vector3(0, 0, len * 0.5f), new Vector3(0, 0, len) };

        private static List<Vector3> ArcPts(float radius, float deg, float signX, int segs)
        {
            var pts = new List<Vector3>();
            float rad = deg * Mathf.Deg2Rad;
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * rad;
                pts.Add(new Vector3(signX * radius * (1f - Mathf.Cos(a)), 0f, radius * Mathf.Sin(a)));
            }
            return pts;
        }
    }
}
