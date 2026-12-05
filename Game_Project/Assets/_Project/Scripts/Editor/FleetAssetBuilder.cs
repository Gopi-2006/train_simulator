using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using IndianRailSim.Core;

namespace IndianRailSim.Editor
{
    public static class FleetAssetBuilder
    {
        private const string DataDir = "Assets/_Project/Data/Fleet";
        private const string LocoDir = DataDir + "/Locomotives";
        private const string CoachDir = DataDir + "/Coaches";
        private const string FormDir = DataDir + "/Formations";
        private const string PrefabRoot = "Assets/_Project/Prefabs/Trains/Fleet";

        [MenuItem("IndianRailSim/Build Fleet Configs & Prefabs")]
        public static void BuildAllFleetAssets()
        {
            Directory.CreateDirectory(LocoDir);
            Directory.CreateDirectory(CoachDir);
            Directory.CreateDirectory(FormDir);
            Directory.CreateDirectory(PrefabRoot);

            // 1. Extract usable individual vehicle prefabs from imported FBXs
            var wap7TrainPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Trains/WAP7_Passenger_Train.prefab");
            var wap4Prefab = PrepareFbxPrefab("Assets/_Project/Art/Trains/Electric/WAP4/WAP4_Locomotive.fbx", $"{PrefabRoot}/WAP4_Locomotive.prefab");
            var wap5Prefab = PrepareFbxPrefab("Assets/_Project/Art/Trains/Electric/WAP5/WAP5_Passenger_Train.fbx", $"{PrefabRoot}/WAP5_Passenger_Train.prefab");
            var wag9Prefab = PrepareFbxPrefab("Assets/_Project/Art/Trains/Electric/WAG9/WAG9_Freight_Train.fbx", $"{PrefabRoot}/WAG9_Freight_Train.prefab");
            var wdm3aPrefab = PrepareFbxPrefab("Assets/_Project/Art/Trains/Diesel/WDM3A/WDM3A_Passenger_Train.fbx", $"{PrefabRoot}/WDM3A_Passenger_Train.prefab");
            var memuPrefab = PrepareFbxPrefab("Assets/_Project/Art/Trains/EMU/MEMU/MEMU_Trainset.fbx", $"{PrefabRoot}/MEMU_Trainset.prefab");
            var demuPrefab = PrepareFbxPrefab("Assets/_Project/Art/Trains/Diesel/DEMU/DEMU_Trainset.fbx", $"{PrefabRoot}/DEMU_Trainset.prefab");
            var vbPrefab = PrepareFbxPrefab("Assets/_Project/Art/Trains/EMU/VandeBharat/Vande_Bharat_16_Coach.fbx", $"{PrefabRoot}/Vande_Bharat_16_Coach.prefab");

            var memuMotor = ExtractChildPrefab(memuPrefab, "MEMU_MotorCoach_Root", $"{PrefabRoot}/MEMU_MotorCoach.prefab", new Vector3(3.24f, 3.10f, 21.34f)) ?? memuPrefab;
            var memuTrailer = ExtractChildPrefab(memuPrefab, "MEMU_TrailerCoach_Root", $"{PrefabRoot}/MEMU_TrailerCoach.prefab", new Vector3(3.24f, 3.10f, 21.34f)) ?? memuPrefab;
            var demuPower = ExtractChildPrefab(demuPrefab, "DEMU_PowerCar_Root", $"{PrefabRoot}/DEMU_PowerCar.prefab", new Vector3(3.24f, 3.10f, 21.34f)) ?? demuPrefab;
            var demuTrailer = ExtractChildPrefab(demuPrefab, "DEMU_TrailerCoach_Root", $"{PrefabRoot}/DEMU_TrailerCoach.prefab", new Vector3(3.24f, 3.10f, 21.34f)) ?? demuPrefab;
            var lhbBaseCoach = ExtractChildPrefab(wap7TrainPrefab, "Coach_01_Root", $"{PrefabRoot}/LHB_Coach_Base.prefab", new Vector3(3.24f, 3.30f, 23.54f));
            var wap7LocoOnly = ExtractPrefixedSubPrefab(wap7TrainPrefab, "WAP7_", $"{PrefabRoot}/WAP7_Locomotive_Only.prefab", new Vector3(3.15f, 3.40f, 20.56f)) ?? wap7TrainPrefab;
            var wap5LocoOnly = ExtractPrefixedSubPrefab(wap5Prefab, "WAP5_", $"{PrefabRoot}/WAP5_Locomotive_Only.prefab", new Vector3(3.15f, 3.40f, 18.16f)) ?? wap5Prefab;
            var wag9LocoOnly = ExtractPrefixedSubPrefab(wag9Prefab, "WAG9_", $"{PrefabRoot}/WAG9_Locomotive_Only.prefab", new Vector3(3.15f, 3.40f, 20.56f)) ?? wag9Prefab;
            var boxnWagon = ExtractChildPrefab(wag9Prefab, "BOXN_Wagon_01_Root", $"{PrefabRoot}/BOXN_Freight_Wagon.prefab", new Vector3(3.10f, 2.90f, 10.71f)) ?? wag9Prefab;
            var wdm3aLocoOnly = ExtractPrefixedSubPrefab(wdm3aPrefab, "WDM3A_", $"{PrefabRoot}/WDM3A_Locomotive_Only.prefab", new Vector3(3.10f, 3.30f, 17.13f)) ?? wdm3aPrefab;
            var vbDriving = ExtractChildPrefab(vbPrefab, "Coach_01_Root", $"{PrefabRoot}/VB_Driving_Coach.prefab", new Vector3(3.24f, 3.30f, 23.54f)) ?? vbPrefab;
            var vbInter = ExtractChildPrefab(vbPrefab, "Coach_02_Root", $"{PrefabRoot}/VB_Intermediate_Coach.prefab", new Vector3(3.24f, 3.30f, 23.54f)) ?? vbPrefab;
            EnsureBoxColliderOnPrefab(wap4Prefab, new Vector3(0f, 2.25f, 0f), new Vector3(3.15f, 3.30f, 18.79f));

            // 2. Locomotive VehicleConfigs (distinct specs per class)
            var locos = new Dictionary<string, VehicleConfig>();
            locos["WAP4"] = CreateVehicle("LOCO_WAP4", LocoDir, "WAP4_01", "WAP-4 Electric Locomotive",
                VehicleRole.Locomotive, CoachVariantType.None, TractionType.Electric25kV,
                18.79f, 112.8f, 0.546f, 3730f, 308f, 140f, 0.90f, 1.10f, 155f, true, "Electric_25kV", true, true, false, wap4Prefab, true);

            locos["WAP5"] = CreateVehicle("LOCO_WAP5", LocoDir, "WAP5_01", "WAP-5 High-Speed Electric",
                VehicleRole.Locomotive, CoachVariantType.None, TractionType.Electric25kV,
                18.16f, 78.0f, 0.546f, 4000f, 258f, 160f, 1.15f, 1.25f, 145f, true, "Electric_25kV", true, true, false, wap5LocoOnly, true);

            locos["WAP7"] = CreateVehicle("LOCO_WAP7", LocoDir, "WAP7_01", "WAP-7 Electric Locomotive",
                VehicleRole.Locomotive, CoachVariantType.None, TractionType.Electric25kV,
                20.56f, 123.0f, 0.546f, 4500f, 322f, 140f, 1.00f, 1.15f, 165f, true, "Electric_25kV", true, true, false, wap7LocoOnly, true);

            locos["WAG9"] = CreateVehicle("LOCO_WAG9", LocoDir, "WAG9_01", "WAG-9 Heavy Freight Electric",
                VehicleRole.Locomotive, CoachVariantType.None, TractionType.Electric25kV,
                20.56f, 135.0f, 0.546f, 4500f, 460f, 100f, 0.82f, 1.20f, 185f, true, "Electric_25kV", true, true, false, wag9LocoOnly, true);

            locos["WDM3A"] = CreateVehicle("LOCO_WDM3A", LocoDir, "WDM3A_01", "WDM-3A Diesel-Electric",
                VehicleRole.Locomotive, CoachVariantType.None, TractionType.DieselElectric,
                17.13f, 112.8f, 0.546f, 2310f, 304f, 120f, 0.78f, 1.10f, 150f, false, "Diesel_ALCO", false, true, false, wdm3aLocoOnly, true);

            // 3. Coach Library (12 vehicle types)
            var coaches = new Dictionary<string, VehicleConfig>();
            coaches["LHB_AC"] = CreateVehicle("COACH_LHB_AC", CoachDir, "LHB_AC", "LHB AC Coach",
                VehicleRole.PassengerCoach, CoachVariantType.LHB_AC, TractionType.Electric25kV,
                23.54f, 43.0f, 0.4575f, 0f, 0f, 160f, 1f, 1.15f, 0f, false, "Coach_LHB", false, false, true, lhbBaseCoach, true);

            coaches["LHB_Sleeper"] = CreateVehicle("COACH_LHB_Sleeper", CoachDir, "LHB_SL", "LHB Sleeper Coach",
                VehicleRole.PassengerCoach, CoachVariantType.LHB_Sleeper, TractionType.Electric25kV,
                23.54f, 41.5f, 0.4575f, 0f, 0f, 160f, 1f, 1.15f, 0f, false, "Coach_LHB", false, false, true, lhbBaseCoach, false);

            coaches["LHB_General"] = CreateVehicle("COACH_LHB_General", CoachDir, "LHB_GS", "LHB General Coach",
                VehicleRole.PassengerCoach, CoachVariantType.LHB_General, TractionType.Electric25kV,
                23.54f, 39.5f, 0.4575f, 0f, 0f, 160f, 1f, 1.15f, 0f, false, "Coach_LHB", false, false, true, lhbBaseCoach, false);

            coaches["LHB_Pantry"] = CreateVehicle("COACH_LHB_Pantry", CoachDir, "LHB_PC", "LHB Pantry Car",
                VehicleRole.PassengerCoach, CoachVariantType.LHB_Pantry, TractionType.Electric25kV,
                23.54f, 44.0f, 0.4575f, 0f, 0f, 160f, 1f, 1.15f, 0f, false, "Coach_LHB", false, false, true, lhbBaseCoach, false);

            coaches["LHB_Luggage"] = CreateVehicle("COACH_LHB_LuggageParcel", CoachDir, "LHB_EOG", "LHB Luggage/Parcel Coach",
                VehicleRole.PassengerCoach, CoachVariantType.LHB_LuggageParcel, TractionType.Electric25kV,
                23.54f, 48.0f, 0.4575f, 0f, 0f, 160f, 1f, 1.15f, 0f, false, "Coach_LHB", false, false, true, lhbBaseCoach, false);

            coaches["ICF_Passenger"] = CreateVehicle("COACH_ICF_Passenger", CoachDir, "ICF_GS", "ICF Passenger Coach",
                VehicleRole.PassengerCoach, CoachVariantType.ICF_Passenger, TractionType.Electric25kV,
                21.34f, 38.5f, 0.4575f, 0f, 0f, 110f, 1f, 1.05f, 0f, false, "Coach_ICF", false, false, true, lhbBaseCoach, false);

            coaches["Freight_Wagon"] = CreateVehicle("WAGON_Freight", CoachDir, "BOXN_01", "BOXNHL Freight Wagon",
                VehicleRole.FreightWagon, CoachVariantType.Freight_Wagon, TractionType.Electric25kV,
                10.71f, 82.0f, 0.50f, 0f, 0f, 100f, 1f, 0.95f, 0f, false, "Freight_Wagon", false, false, false, boxnWagon, true);

            coaches["MEMU_Motor"] = CreateVehicle("MEMU_MotorCoach", CoachDir, "MEMU_MC", "MEMU Motor Coach",
                VehicleRole.MotorCoach, CoachVariantType.MEMU_Motor, TractionType.MEMU_25kV,
                21.34f, 54.0f, 0.4575f, 1150f, 110f, 105f, 1.25f, 1.30f, 80f, true, "EMU_MEMU", true, true, true, memuMotor, true);

            coaches["MEMU_Trailer"] = CreateVehicle("MEMU_TrailerCoach", CoachDir, "MEMU_TC", "MEMU Trailer Coach",
                VehicleRole.TrailerCoach, CoachVariantType.MEMU_Trailer, TractionType.MEMU_25kV,
                21.34f, 38.0f, 0.4575f, 0f, 0f, 105f, 1f, 1.20f, 0f, false, "EMU_MEMU", false, false, true, memuTrailer, true);

            coaches["DEMU_Power"] = CreateVehicle("DEMU_PowerCar", CoachDir, "DEMU_DPC", "DEMU Diesel Power Car",
                VehicleRole.MotorCoach, CoachVariantType.DEMU_PowerCar, TractionType.DEMU_Diesel,
                21.34f, 58.0f, 0.4575f, 1044f, 115f, 100f, 1.05f, 1.20f, 85f, false, "DEMU_Diesel", false, true, true, demuPower, true);

            coaches["DEMU_Trailer"] = CreateVehicle("DEMU_TrailerCoach", CoachDir, "DEMU_TC", "DEMU Trailer Coach",
                VehicleRole.TrailerCoach, CoachVariantType.MEMU_Trailer, TractionType.DEMU_Diesel,
                21.34f, 36.0f, 0.4575f, 0f, 0f, 100f, 1f, 1.15f, 0f, false, "DEMU_Diesel", false, false, true, demuTrailer, true);

            coaches["VB_Driving"] = CreateVehicle("VB_DrivingCoach", CoachDir, "VB_DTC", "Vande Bharat Driving Trailer",
                VehicleRole.DrivingTrailer, CoachVariantType.VandeBharat_Driving, TractionType.EMU_25kV,
                23.54f, 44.0f, 0.4575f, 0f, 0f, 160f, 1.35f, 1.40f, 90f, true, "VandeBharat_EMU", false, true, true, vbDriving, true);

            coaches["VB_Motor"] = CreateVehicle("VB_IntermediateCoach", CoachDir, "VB_MC", "Vande Bharat Motor/Intermediate Coach",
                VehicleRole.MotorCoach, CoachVariantType.VandeBharat_Intermediate, TractionType.EMU_25kV,
                23.54f, 47.0f, 0.4575f, 1200f, 95f, 160f, 1.35f, 1.40f, 0f, true, "VandeBharat_EMU", true, false, true, vbInter, true);

            // 4. Train Formation Configs
            CreateFormation("FM_WAP7_LHB_Express", "WAP7_EXP", "WAP-7 + 8 LHB Express",
                TrainFormationType.ExpressTrain, "25kV AC Electric", 140f, TrainDifficulty.Easy, wap7TrainPrefab,
                BuildLocoPlusCoaches(locos["WAP7"], coaches["LHB_AC"], 8));

            CreateFormation("FM_WAP4_Passenger", "WAP4_PASS", "WAP-4 + 8 ICF/LHB Passenger",
                TrainFormationType.PassengerTrain, "25kV AC Electric", 110f, TrainDifficulty.Medium, wap4Prefab,
                BuildLocoPlusCoaches(locos["WAP4"], coaches["ICF_Passenger"], 8));

            CreateFormation("FM_WAP5_Express", "WAP5_EXP", "WAP-5 High-Speed Express",
                TrainFormationType.ExpressTrain, "25kV AC Electric", 160f, TrainDifficulty.Medium, wap5Prefab,
                BuildLocoPlusCoaches(locos["WAP5"], coaches["LHB_AC"], 6));

            CreateFormation("FM_WAG9_Freight", "WAG9_FRT", "WAG-9 + 12 Freight Wagons",
                TrainFormationType.FreightTrain, "25kV AC Electric", 100f, TrainDifficulty.Hard, wag9Prefab,
                BuildLocoPlusCoaches(locos["WAG9"], coaches["Freight_Wagon"], 12));

            CreateFormation("FM_WDM3A_DieselPassenger", "WDM3A_PASS", "WDM-3A Diesel + 8 Coaches",
                TrainFormationType.PassengerTrain, "Diesel-Electric", 120f, TrainDifficulty.Medium, wdm3aPrefab,
                BuildLocoPlusCoaches(locos["WDM3A"], coaches["LHB_Sleeper"], 8));

            var dblEntries = new List<FormationVehicleEntry>
            {
                new FormationVehicleEntry { vehicleConfig = locos["WAG9"], isReversed = false, unitNumberOverride = "WAG9_LEAD" },
                new FormationVehicleEntry { vehicleConfig = locos["WAG9"], isReversed = false, unitNumberOverride = "WAG9_TRAIL" }
            };
            for (int i = 0; i < 12; i++)
                dblEntries.Add(new FormationVehicleEntry { vehicleConfig = coaches["Freight_Wagon"] });
            CreateFormation("FM_DoubleHeaded_WAG9", "WAG9_DBL", "Double-Headed WAG-9 Freight",
                TrainFormationType.DoubleLocoCoaches, "25kV AC Electric (MU)", 100f, TrainDifficulty.Hard, wag9Prefab, dblEntries);

            var ttEntries = new List<FormationVehicleEntry>
            {
                new FormationVehicleEntry { vehicleConfig = locos["WAP5"], isReversed = false, unitNumberOverride = "WAP5_FRONT" }
            };
            for (int i = 0; i < 6; i++)
                ttEntries.Add(new FormationVehicleEntry { vehicleConfig = coaches["LHB_AC"] });
            ttEntries.Add(new FormationVehicleEntry { vehicleConfig = locos["WAP5"], isReversed = true, unitNumberOverride = "WAP5_REAR" });
            CreateFormation("FM_TopAndTail_WAP5", "WAP5_TT", "Top-and-Tail WAP-5 Express",
                TrainFormationType.TopAndTail, "25kV AC Push-Pull", 160f, TrainDifficulty.Medium, wap5Prefab, ttEntries);

            var memuEntries = new List<FormationVehicleEntry>
            {
                new FormationVehicleEntry { vehicleConfig = coaches["MEMU_Motor"] },
                new FormationVehicleEntry { vehicleConfig = coaches["MEMU_Trailer"] },
                new FormationVehicleEntry { vehicleConfig = coaches["MEMU_Trailer"] },
                new FormationVehicleEntry { vehicleConfig = coaches["MEMU_Motor"] },
                new FormationVehicleEntry { vehicleConfig = coaches["MEMU_Trailer"] },
                new FormationVehicleEntry { vehicleConfig = coaches["MEMU_Trailer"] },
                new FormationVehicleEntry { vehicleConfig = coaches["MEMU_Trailer"] },
                new FormationVehicleEntry { vehicleConfig = coaches["MEMU_Motor"], isReversed = true }
            };
            CreateFormation("FM_MEMU_8Car", "MEMU_8C", "8-Car MEMU Suburban",
                TrainFormationType.MEMU, "25kV AC EMU", 105f, TrainDifficulty.Easy, memuPrefab, memuEntries);

            var demuEntries = new List<FormationVehicleEntry>
            {
                new FormationVehicleEntry { vehicleConfig = coaches["DEMU_Power"] },
                new FormationVehicleEntry { vehicleConfig = coaches["DEMU_Trailer"] },
                new FormationVehicleEntry { vehicleConfig = coaches["DEMU_Trailer"] },
                new FormationVehicleEntry { vehicleConfig = coaches["DEMU_Trailer"] },
                new FormationVehicleEntry { vehicleConfig = coaches["DEMU_Trailer"] },
                new FormationVehicleEntry { vehicleConfig = coaches["DEMU_Power"], isReversed = true }
            };
            CreateFormation("FM_DEMU_6Car", "DEMU_6C", "6-Car DEMU Branchline",
                TrainFormationType.DEMU, "Diesel-Electric DMU", 100f, TrainDifficulty.Easy, demuPrefab, demuEntries);

            var vbEntries = new List<FormationVehicleEntry>
            {
                new FormationVehicleEntry { vehicleConfig = coaches["VB_Driving"], unitNumberOverride = "VB_01_DTC" }
            };
            for (int i = 2; i <= 15; i++)
            {
                bool isMotor = (i % 2 == 0);
                vbEntries.Add(new FormationVehicleEntry
                {
                    vehicleConfig = isMotor ? coaches["VB_Motor"] : coaches["LHB_AC"],
                    unitNumberOverride = $"VB_{i:00}"
                });
            }
            vbEntries.Add(new FormationVehicleEntry { vehicleConfig = coaches["VB_Driving"], isReversed = true, unitNumberOverride = "VB_16_DTC" });
            CreateFormation("FM_VandeBharat_16Coach", "VB_16C", "Vande Bharat 16-Coach EMU",
                TrainFormationType.VandeBharat, "25kV AC Distributed EMU", 160f, TrainDifficulty.Easy, vbPrefab, vbEntries);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FleetAssetBuilder] Built 5 Locomotive configs, 13 Coach/Unit configs, and 10 TrainFormationConfigs.");
        }

        private static List<FormationVehicleEntry> BuildLocoPlusCoaches(VehicleConfig loco, VehicleConfig coach, int count)
        {
            var list = new List<FormationVehicleEntry> { new FormationVehicleEntry { vehicleConfig = loco } };
            for (int i = 0; i < count; i++)
                list.Add(new FormationVehicleEntry { vehicleConfig = coach });
            return list;
        }

        private static GameObject PrepareFbxPrefab(string fbxPath, string prefabOutPath)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return null;

            if (AssetImporter.GetAtPath(fbxPath) is ModelImporter mi && mi.meshCompression != ModelImporterMeshCompression.Medium)
            {
                mi.meshCompression = ModelImporterMeshCompression.Medium;
                mi.SaveAndReimport();
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("LOD") || t.name.StartsWith("UCX_"))
                    t.gameObject.SetActive(false);
            }

            // Ensure horizontal orientation (length Z > height Y) if FBX root had Z-up -> Y-up offset
            Bounds b = new Bounds();
            bool hasB = false;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(false))
            {
                if (!hasB) { b = r.bounds; hasB = true; }
                else b.Encapsulate(r.bounds);
            }
            if (hasB && b.size.y > b.size.z * 1.2f)
            {
                var wrapper = new GameObject(Path.GetFileNameWithoutExtension(prefabOutPath));
                inst.transform.SetParent(wrapper.transform, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var savedWrapped = PrefabUtility.SaveAsPrefabAsset(wrapper, prefabOutPath);
                Object.DestroyImmediate(wrapper);
                return savedWrapped;
            }

            var saved = PrefabUtility.SaveAsPrefabAsset(inst, prefabOutPath);
            Object.DestroyImmediate(inst);
            return saved;
        }

        private static GameObject ExtractChildPrefab(GameObject sourcePrefab, string childName, string outPath, Vector3 colliderSize)
        {
            if (sourcePrefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(sourcePrefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform target = inst.transform.Find(childName);
            GameObject saved = null;
            if (target != null)
            {
                var wrapper = new GameObject(Path.GetFileNameWithoutExtension(outPath));
                // Preserve target's FBX localRotation (Blender Z-up -> Unity Y-up) inside clean wrapper
                target.SetParent(wrapper.transform, false);
                target.localPosition = Vector3.zero;

                var bc = wrapper.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, colliderSize.y * 0.5f + 0.55f, 0f);
                bc.size = colliderSize;

                saved = PrefabUtility.SaveAsPrefabAsset(wrapper, outPath);
                Object.DestroyImmediate(wrapper);
            }
            Object.DestroyImmediate(inst);
            return saved;
        }

        private static GameObject ExtractPrefixedSubPrefab(GameObject sourcePrefab, string prefix, string outPath, Vector3 colliderSize)
        {
            if (sourcePrefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(sourcePrefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            for (int i = inst.transform.childCount - 1; i >= 0; i--)
            {
                Transform c = inst.transform.GetChild(i);
                if (!c.name.StartsWith(prefix))
                    Object.DestroyImmediate(c.gameObject);
            }
            if (inst.GetComponent<BoxCollider>() == null)
            {
                var bc = inst.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, colliderSize.y * 0.5f + 0.55f, 0f);
                bc.size = colliderSize;
            }
            var saved = PrefabUtility.SaveAsPrefabAsset(inst, outPath);
            Object.DestroyImmediate(inst);
            return saved;
        }

        private static void EnsureBoxColliderOnPrefab(GameObject prefab, Vector3 center, Vector3 size)
        {
            if (prefab == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (inst.GetComponent<BoxCollider>() == null)
            {
                var bc = inst.AddComponent<BoxCollider>();
                bc.center = center;
                bc.size = size;
                PrefabUtility.SaveAsPrefabAsset(inst, AssetDatabase.GetAssetPath(prefab));
            }
            Object.DestroyImmediate(inst);
        }

        private static VehicleConfig CreateVehicle(
            string assetName, string dir, string id, string displayName,
            VehicleRole role, CoachVariantType variant, TractionType traction,
            float len, float massTons, float wheelR, float powerKw, float teKn, float maxSpd,
            float accelScale, float brakePerTon, float locoBrakeKn, bool reqElec, string audioProf,
            bool hasPanto, bool hasHL, bool hasDoors, GameObject prefab, bool hasDedicatedModel)
        {
            string path = $"{dir}/{assetName}.asset";
            var vc = AssetDatabase.LoadAssetAtPath<VehicleConfig>(path);
            if (vc == null)
            {
                vc = ScriptableObject.CreateInstance<VehicleConfig>();
                AssetDatabase.CreateAsset(vc, path);
            }
            vc.vehicleId = id;
            vc.displayName = displayName;
            vc.role = role;
            vc.coachVariant = variant;
            vc.tractionType = traction;
            vc.lengthMeters = len;
            vc.massTons = massTons;
            vc.wheelRadiusMeters = wheelR;
            vc.maxPowerKw = powerKw;
            vc.maxTractiveEffortKn = teKn;
            vc.maxSpeedKmh = maxSpd;
            vc.accelerationScale = accelScale;
            vc.maxBrakeForcePerTonKn = brakePerTon;
            vc.locoIndependentBrakeKn = locoBrakeKn;
            vc.requiresElectrification = reqElec;
            vc.audioProfileId = audioProf;
            vc.hasPantograph = hasPanto;
            vc.hasHeadlights = hasHL;
            vc.hasDoors = hasDoors;
            vc.prefab = prefab;
            vc.hasDedicated3DModel = hasDedicatedModel;
            EditorUtility.SetDirty(vc);
            return vc;
        }

        private static TrainFormationConfig CreateFormation(
            string assetName, string trainId, string formationName,
            TrainFormationType type, string powerLabel, float maxSpeed,
            TrainDifficulty diff, GameObject preview, List<FormationVehicleEntry> entries)
        {
            string path = $"{FormDir}/{assetName}.asset";
            var fc = AssetDatabase.LoadAssetAtPath<TrainFormationConfig>(path);
            if (fc == null)
            {
                fc = ScriptableObject.CreateInstance<TrainFormationConfig>();
                AssetDatabase.CreateAsset(fc, path);
            }
            fc.trainId = trainId;
            fc.formationName = formationName;
            fc.formationType = type;
            fc.powerTypeLabel = powerLabel;
            fc.maxSpeedKmh = maxSpeed;
            fc.difficulty = diff;
            fc.previewModel = preview;
            fc.couplerGapMeters = 0.15f;
            fc.vehicles = entries;
            EditorUtility.SetDirty(fc);
            return fc;
        }
    }
}
