using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.Gameplay;

namespace IndianRailSim.UI
{
    /// <summary>
    /// Displays recorded mission outcome telemetry (distance, punctuality, stop accuracy,
    /// overspeeds, red signal violations, emergency brakes, objectives, XP & credits awarded).
    /// </summary>
    public class MissionResultsUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public Text headerText;
        public Text statsBodyText;
        public Text rewardText;
        public Button restartButton;
        public Button mainMenuButton;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (restartButton != null)
                restartButton.onClick.AddListener(() => GameSessionManager.EnsureInstance().RestartActiveMission());
            if (mainMenuButton != null)
                mainMenuButton.onClick.AddListener(() => GameSessionManager.EnsureInstance().ReturnToMainMenu());
        }

        public void ShowResults(MissionResultData result)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            if (headerText != null)
                headerText.text = result.completed ? $"MISSION COMPLETE  |  GRADE: {result.performanceGrade}" : "MISSION ENDED";

            if (statsBodyText != null)
            {
                statsBodyText.text =
                    $"Score: {result.finalScore}\n" +
                    $"Distance Travelled: {result.distanceTravelledMeters:F0} m ({result.distanceTravelledMeters / 1000f:F2} km)\n" +
                    $"Arrival Delay: {result.finalDelayMinutes:F1} min\n" +
                    $"Avg Station Stop Accuracy: {result.averageStopAccuracyMeters:F2} m\n" +
                    $"Objectives Completed: {result.objectivesCompleted} / {result.totalObjectives}\n" +
                    $"Overspeed Incidents: {result.overspeedIncidents}  |  Red Signal Violations: {result.redSignalViolations}  |  Emergency Brakes: {result.emergencyBrakeCount}";
            }

            if (rewardText != null)
            {
                rewardText.text = result.completed
                    ? $"REWARDS EARNED: +{result.xpAwarded} XP  |  +{result.creditsAwarded} Credits"
                    : "REWARDS EARNED: 0 XP | 0 Credits (Complete mission to earn rewards)";
            }
        }

        public static MissionResultsUI BuildDefaultUI(Transform canvasTransform)
        {
            var existing = FindFirstObjectByType<MissionResultsUI>();
            if (existing != null) return existing;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var panel = new GameObject("MissionResultsPanel");
            panel.transform.SetParent(canvasTransform, false);
            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);
            var rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0.22f, 0.16f);
            rt.anchorMax = new Vector2(0.78f, 0.84f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var ui = panel.AddComponent<MissionResultsUI>();
            ui.panelRoot = panel;

            ui.headerText = CreateText(panel.transform, "Header", "MISSION COMPLETE", 28, FontStyle.Bold, new Color(0.95f, 0.56f, 0.12f), TextAnchor.MiddleCenter, font, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.95f));
            ui.statsBodyText = CreateText(panel.transform, "StatsBody", "Telemetry", 20, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, font, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.80f));
            ui.rewardText = CreateText(panel.transform, "RewardText", "REWARDS", 22, FontStyle.Bold, new Color(0.45f, 0.95f, 0.55f), TextAnchor.MiddleCenter, font, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.28f));

            ui.restartButton = CreateButton(panel.transform, "BtnRestart", "RESTART MISSION", font, new Color(0.16f, 0.22f, 0.32f), Color.white, new Vector2(0.08f, 0.05f), new Vector2(0.47f, 0.15f));
            ui.mainMenuButton = CreateButton(panel.transform, "BtnMainMenu", "MAIN MENU", font, new Color(0.95f, 0.56f, 0.12f), Color.black, new Vector2(0.53f, 0.05f), new Vector2(0.92f, 0.15f));

            ui.restartButton.onClick.AddListener(() => GameSessionManager.EnsureInstance().RestartActiveMission());
            ui.mainMenuButton.onClick.AddListener(() => GameSessionManager.EnsureInstance().ReturnToMainMenu());

            panel.SetActive(false);
            return ui;
        }

        private static Text CreateText(Transform p, string n, string t, int size, FontStyle st, Color c, TextAnchor al, Font f, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            var txt = go.AddComponent<Text>();
            txt.text = t; txt.font = f; txt.fontSize = size; txt.fontStyle = st; txt.color = c; txt.alignment = al;
            txt.rectTransform.anchorMin = aMin; txt.rectTransform.anchorMax = aMax;
            txt.rectTransform.offsetMin = Vector2.zero; txt.rectTransform.offsetMax = Vector2.zero;
            return txt;
        }

        private static Button CreateButton(Transform p, string n, string label, Font f, Color bg, Color tc, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            var img = go.AddComponent<Image>(); img.color = bg;
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
            img.rectTransform.anchorMin = aMin; img.rectTransform.anchorMax = aMax;
            img.rectTransform.offsetMin = Vector2.zero; img.rectTransform.offsetMax = Vector2.zero;
            CreateText(go.transform, "Label", label, 18, FontStyle.Bold, tc, TextAnchor.MiddleCenter, f, Vector2.zero, Vector2.one);
            return btn;
        }
    }
}
