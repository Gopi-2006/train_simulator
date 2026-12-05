using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IndianRailSim.AI;
using IndianRailSim.Gameplay;
using IndianRailSim.Route;
using IndianRailSim.Save;
using IndianRailSim.Train;
using IndianRailSim.UI;

namespace IndianRailSim.Editor
{
    /// <summary>
    /// Comprehensive Stage 15 Completion Validation covering versioned JSON save/backup/recovery/migration,
    /// Career progression & train unlocks, Easy/Normal/Expert difficulty gameplay effects,
    /// MissionResultData/Scoring/XP/Credits, PauseMenuUI + AI pause integration, Settings persistence,
    /// Main Menu navigation, and Route 01 / Route 02 loading.
    /// </summary>
    public static class Stage15CompletionValidation
    {
        private const string ScreenshotDir = @"C:\Users\Lathish V P\.gemini\antigravity\brain\830a5850-3d16-4815-b201-5789e5c95186\scratch\screenshots";

        [MenuItem("IndianRailSim/Stage 15/Run Stage 15 Completion Validation")]
        public static void RunStage15CompletionValidation()
        {
            bool ok = ExecuteAllTests();
            if (Application.isBatchMode)
                EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool ExecuteAllTests()
        {
            bool passed = true;
            string tempDir = Path.Combine(Path.GetTempPath(), "IndianRailSim_SaveTest");
            Directory.CreateDirectory(tempDir);
            string testSavePath = Path.Combine(tempDir, "test_save.json");
            string testBakPath = GameSaveSystem.GetBackupPath(testSavePath);
            if (File.Exists(testSavePath)) File.Delete(testSavePath);
            if (File.Exists(testBakPath)) File.Delete(testBakPath);

            // 1. Save Creation
            var initial = GameSaveData.CreateDefault();
            initial.xp = 250;
            initial.credits = 120;
            GameSaveSystem.Save(initial, testSavePath);
            bool t1 = File.Exists(testSavePath) && initial.saveVersion == GameSaveData.CurrentSaveVersion;
            Debug.Log($"[Stage15Comp Test 1 - Save Creation] {(t1 ? "PASS" : "FAIL")} | Path:{testSavePath}, Ver:{initial.saveVersion}");
            passed &= t1;

            // 2. Save Loading
            var loaded = GameSaveSystem.Load(testSavePath);
            bool t2 = loaded != null && loaded.xp == 250 && loaded.credits == 120 && loaded.saveVersion == 2;
            Debug.Log($"[Stage15Comp Test 2 - Save Loading] {(t2 ? "PASS" : "FAIL")} | XP:{loaded?.xp}");
            passed &= t2;

            // 3. Save Backup
            loaded.xp = 600;
            GameSaveSystem.Save(loaded, testSavePath);
            bool t3 = File.Exists(testBakPath);
            Debug.Log($"[Stage15Comp Test 3 - Save Backup] {(t3 ? "PASS" : "FAIL")}");
            passed &= t3;

            // 4. Corrupted Save Recovery
            File.WriteAllText(testSavePath, "{ CORRUPTED_JSON !!!");
            var recovered = GameSaveSystem.Load(testSavePath);
            bool t4 = GameSaveSystem.LastLoadRecoveredFromBackup && recovered != null && recovered.xp == 250;
            Debug.Log($"[Stage15Comp Test 4 - Corrupted Save Recovery] {(t4 ? "PASS" : "FAIL")} | Recovered:{GameSaveSystem.LastLoadRecoveredFromBackup}, XP:{recovered?.xp}");
            passed &= t4;

            // 5. Save Version Migration (v1 -> v2)
            string v1Json = "{\"saveVersion\":1,\"xp\":1500,\"unlockedTrainIds\":[\"FM_WAP7_LHB_Express\"],\"settings\":{\"masterVolume\":0.75}}";
            File.WriteAllText(testSavePath, v1Json);
            if (File.Exists(testBakPath)) File.Delete(testBakPath);
            var migrated = GameSaveSystem.Load(testSavePath);
            bool t5 = GameSaveSystem.LastLoadMigrated && migrated.saveVersion == 2 && migrated.xp == 1500 && migrated.playerLevel >= 2 && migrated.settings.cameraSensitivity > 0.5f;
            Debug.Log($"[Stage15Comp Test 5 - Save Version Migration] {(t5 ? "PASS" : "FAIL")} | Migrated:{GameSaveSystem.LastLoadMigrated}, Ver:{migrated.saveVersion}, Lvl:{migrated.playerLevel}");
            passed &= t5;

            // 6 & 7. Career Progression & Train Unlock Persistence (JSON)
            if (File.Exists(testSavePath)) File.Delete(testSavePath);
            if (File.Exists(testBakPath)) File.Delete(testBakPath);
            var career1 = new CareerProgressionSystem(testSavePath);
            career1.RecordMissionResult("CAREER_01", new MissionResultData { completed = true, finalScore = 1150, performanceGrade = "S", xpAwarded = 600, creditsAwarded = 300 });
            var career2 = new CareerProgressionSystem(testSavePath);
            bool t6 = career2.CareerPoints == 600 && career2.Credits == 300 && career2.Missions[0].completed && career2.Missions[0].bestScore == 1150;
            bool t7 = career2.IsFormationUnlocked("FM_WAP5_Express", GameModeType.Career) && career2.IsFormationUnlocked("FM_WAG9_Freight", GameModeType.Career);
            Debug.Log($"[Stage15Comp Test 6 - Career Progression Persistence] {(t6 ? "PASS" : "FAIL")} | XP:{career2.CareerPoints}, Credits:{career2.Credits}");
            Debug.Log($"[Stage15Comp Test 7 - Train Unlock Persistence] {(t7 ? "PASS" : "FAIL")}");
            passed &= t6 && t7;

            // 8. Difficulty Gameplay Effects (Easy / Normal / Expert)
            var easy = DifficultyParameters.For(DifficultyLevel.Easy);
            var norm = DifficultyParameters.For(DifficultyLevel.Normal);
            var exp = DifficultyParameters.For(DifficultyLevel.Expert);
            var brakeGo = new GameObject("TempBrakeTest");
            var brakeCtrl = brakeGo.AddComponent<TrainBrakeController>();
            brakeCtrl.DifficultyBrakeAssistMultiplier = easy.brakeAssistMultiplier;
            brakeCtrl.SetBrakeInput(0.5f);
            brakeCtrl.StepBrake(0.2f);
            float easyBrake = brakeCtrl.AssistedEffectiveBrake01;
            Object.DestroyImmediate(brakeGo);
            bool t8 = easy.brakeAssistMultiplier > norm.brakeAssistMultiplier &&
                      norm.brakeAssistMultiplier > exp.brakeAssistMultiplier &&
                      easy.overspeedToleranceKmh > exp.overspeedToleranceKmh &&
                      easy.penaltyMultiplier < exp.penaltyMultiplier &&
                      easyBrake > 0f;
            Debug.Log($"[Stage15Comp Test 8 - Difficulty Gameplay Effects] {(t8 ? "PASS" : "FAIL")} | EasyAssist:{easy.brakeAssistMultiplier}, ExpertAssist:{exp.brakeAssistMultiplier}");
            passed &= t8;

            // 9 & 10. Mission Scoring + XP & Credits only on valid completion
            var scoreGo = new GameObject("TempScoreTest");
            var scorer = scoreGo.AddComponent<MissionScoringController>();
            var routeCfg = AssetDatabase.LoadAssetAtPath<RouteConfig>("Assets/_Project/Data/Routes/Route_01_BNC_KJM.asset");
            scorer.activeDifficulty = DifficultyLevel.Normal;
            var resComplete = scorer.CalculateResult(true, routeCfg, 1848f, 0.5f, 2.0f, 1, 0, 0, 3, 3);
            var resIncomplete = scorer.CalculateResult(false, routeCfg, 900f, 0f, 0f, 0, 0, 0, 1, 3);
            Object.DestroyImmediate(scoreGo);
            bool t9 = resComplete.finalScore > 900 && resComplete.distanceTravelledMeters > 1800f && resComplete.objectivesCompleted == 3;
            bool t10 = resComplete.xpAwarded > 0 && resComplete.creditsAwarded > 0 && resIncomplete.xpAwarded == 0 && resIncomplete.creditsAwarded == 0;
            Debug.Log($"[Stage15Comp Test 9 - Mission Scoring] {(t9 ? "PASS" : "FAIL")} | Score:{resComplete.finalScore}, Grade:{resComplete.performanceGrade}");
            Debug.Log($"[Stage15Comp Test 10 - XP & Credits] {(t10 ? "PASS" : "FAIL")} | WinXP:{resComplete.xpAwarded}, FailXP:{resIncomplete.xpAwarded}");
            passed &= t9 && t10;

            // 13. Settings Persistence (JSON)
            var sData = GameSaveSystem.Load(testSavePath);
            sData.settings.masterVolume = 0.55f;
            sData.settings.engineVolume = 0.70f;
            sData.settings.hornVolume = 0.65f;
            sData.settings.environmentVolume = 0.45f;
            sData.settings.qualityLevel = 1;
            sData.settings.resolutionWidth = 1280;
            sData.settings.resolutionHeight = 720;
            sData.settings.fullscreen = false;
            sData.settings.cameraSensitivity = 1.8f;
            sData.settings.hudVisible = false;
            GameSaveSystem.Save(sData, testSavePath);
            var sReload = GameSaveSystem.Load(testSavePath);
            bool t13 = Mathf.Abs(sReload.settings.masterVolume - 0.55f) < 0.01f &&
                       Mathf.Abs(sReload.settings.engineVolume - 0.70f) < 0.01f &&
                       Mathf.Abs(sReload.settings.hornVolume - 0.65f) < 0.01f &&
                       Mathf.Abs(sReload.settings.environmentVolume - 0.45f) < 0.01f &&
                       sReload.settings.resolutionWidth == 1280 &&
                       !sReload.settings.fullscreen &&
                       Mathf.Abs(sReload.settings.cameraSensitivity - 1.8f) < 0.01f &&
                       !sReload.settings.hudVisible;
            Debug.Log($"[Stage15Comp Test 13 - Settings Persistence] {(t13 ? "PASS" : "FAIL")}");
            passed &= t13;

            // 14. Main Menu Navigation
            EditorSceneManager.OpenScene(MainMenuBuilder.MainMenuScenePath, OpenSceneMode.Single);
            var menuCtrl = Object.FindFirstObjectByType<MainMenuController>();
            menuCtrl.ShowScreen(MenuScreenState.RouteSelection);
            bool onRoute = menuCtrl.CurrentScreen == MenuScreenState.RouteSelection;
            menuCtrl.ShowScreen(MenuScreenState.Main);
            bool t14 = onRoute && menuCtrl.CurrentScreen == MenuScreenState.Main;
            Debug.Log($"[Stage15Comp Test 14 - Main Menu Navigation] {(t14 ? "PASS" : "FAIL")}");
            passed &= t14;

            // 15 & 11 & 12. Both Routes Load + Pause/Resume + AI Pause Integration + Screenshots
            var r1Scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Route_01_Gameplay.unity", OpenSceneMode.Single);
            bool r1Loaded = r1Scene.IsValid() && r1Scene.name == "Route_01_Gameplay";
            string r1Name = r1Scene.name;
            var r1Canvas = Object.FindFirstObjectByType<Canvas>();
            var pauseUI = PauseMenuUI.BuildDefaultUI(r1Canvas.transform);
            var resultsUI = MissionResultsUI.BuildDefaultUI(r1Canvas.transform);

            var trafficGo = new GameObject("TempTrafficPauseTest");
            var trafficMgr = trafficGo.AddComponent<RailwayTrafficManager>();
            pauseUI.SetPaused(true);
            bool pausedOk = Mathf.Approximately(Time.timeScale, 0f) && pauseUI.IsPaused && trafficMgr.IsPaused;

            Directory.CreateDirectory(ScreenshotDir);
            var cam = Object.FindFirstObjectByType<UnityEngine.Camera>();
            CaptureSceneScreenshot(cam, r1Canvas, Path.Combine(ScreenshotDir, "17_Pause_Menu.png"));

            pauseUI.SetPaused(false);
            bool resumedOk = Mathf.Approximately(Time.timeScale, 1f) && !pauseUI.IsPaused && !trafficMgr.IsPaused;

            resultsUI.ShowResults(resComplete);
            CaptureSceneScreenshot(cam, r1Canvas, Path.Combine(ScreenshotDir, "18_Mission_Results.png"));
            resultsUI.panelRoot.SetActive(false);

            bool t11 = pausedOk && resumedOk;
            bool t12 = pausedOk && resumedOk;
            Debug.Log($"[Stage15Comp Test 11 - Pause & Resume] {(t11 ? "PASS" : "FAIL")}");
            Debug.Log($"[Stage15Comp Test 12 - AI Pause Integration] {(t12 ? "PASS" : "FAIL")}");
            passed &= t11 && t12;

            var r2Scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Route_02_Long_10km.unity", OpenSceneMode.Single);
            bool t15 = r1Loaded && r2Scene.IsValid() && r2Scene.name == "Route_02_Long_10km";
            Debug.Log($"[Stage15Comp Test 15 - Both Route Loading] {(t15 ? "PASS" : "FAIL")} | R1:{r1Name}, R2:{r2Scene.name}");
            passed &= t15;

            Time.timeScale = 1f;
            Debug.Log($"[Stage15CompletionValidation] SavePath={GameSaveSystem.DefaultSavePath} | SaveVersion={GameSaveData.CurrentSaveVersion}");
            Debug.Log(passed
                ? "[Stage15CompletionValidation] ALL 15 STAGE 15 COMPLETION TESTS PASSED."
                : "[Stage15CompletionValidation] One or more Stage 15 completion tests FAILED.");
            return passed;
        }

        private static void CaptureSceneScreenshot(UnityEngine.Camera cam, Canvas uiCanvas, string filePath)
        {
            if (cam == null) return;
            var prevMode = uiCanvas != null ? uiCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
            if (uiCanvas != null)
            {
                uiCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                uiCanvas.worldCamera = cam;
                uiCanvas.planeDistance = 0.5f;
            }
            int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            cam.targetTexture = prevTarget;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            if (uiCanvas != null)
            {
                uiCanvas.renderMode = prevMode;
                uiCanvas.worldCamera = null;
            }
        }
    }
}
