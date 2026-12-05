using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.AI;
using IndianRailSim.Save;

namespace IndianRailSim.UI
{
    /// <summary>
    /// Single-instance in-game Pause Menu supporting Resume, Restart Mission,
    /// Camera / Control / Audio / Graphics settings, and Return to Main Menu.
    /// Safely freezes Time.timeScale and pauses AI traffic.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public static PauseMenuUI Instance { get; private set; }

        public GameObject panelRoot;
        public Text headerText;
        public Text settingsSummaryText;
        public Button resumeButton;
        public Button restartButton;
        public Button cameraSensButton;
        public Button controlHudButton;
        public Button audioVolButton;
        public Button graphicsQualityButton;
        public Button mainMenuButton;

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (panelRoot != null) panelRoot.SetActive(paused);

            var trafficMgr = FindFirstObjectByType<RailwayTrafficManager>();
            if (trafficMgr != null) trafficMgr.IsPaused = paused;

            var hud = FindFirstObjectByType<TrainHUDController>();
            if (hud != null && hud.pausePanel != null && hud.pausePanel != panelRoot)
                hud.pausePanel.SetActive(false); // Prevent duplicate pause menus

            if (paused) RefreshSummary();
        }

        public void TogglePause() => SetPaused(!IsPaused);
        public void Resume() => SetPaused(false);

        public void RestartMission()
        {
            SetPaused(false);
            GameSessionManager.EnsureInstance().RestartActiveMission();
        }

        public void ReturnToMainMenu()
        {
            SetPaused(false);
            GameSessionManager.EnsureInstance().ReturnToMainMenu();
        }

        public void CycleCameraSensitivity()
        {
            var s = GameSessionManager.EnsureInstance();
            float next = s.cameraSensitivity >= 1.9f ? 0.5f : s.cameraSensitivity + 0.5f;
            s.SaveAndApplyAllSettings(s.masterVolume, s.engineVolume, s.hornVolume, s.environmentVolume,
                s.qualityLevel, s.resolutionWidth, s.resolutionHeight, s.fullscreen, next, s.hudVisible, s.showOperationsBoard, s.currentDifficulty);
            RefreshSummary();
        }

        public void ToggleHudVisibility()
        {
            var s = GameSessionManager.EnsureInstance();
            s.SaveAndApplyAllSettings(s.masterVolume, s.engineVolume, s.hornVolume, s.environmentVolume,
                s.qualityLevel, s.resolutionWidth, s.resolutionHeight, s.fullscreen, s.cameraSensitivity, !s.hudVisible, s.showOperationsBoard, s.currentDifficulty);
            RefreshSummary();
        }

        public void CycleMasterAudio()
        {
            var s = GameSessionManager.EnsureInstance();
            float next = s.masterVolume <= 0.1f ? 1.0f : Mathf.Max(0f, s.masterVolume - 0.25f);
            s.SaveAndApplyAllSettings(next, s.engineVolume, s.hornVolume, s.environmentVolume,
                s.qualityLevel, s.resolutionWidth, s.resolutionHeight, s.fullscreen, s.cameraSensitivity, s.hudVisible, s.showOperationsBoard, s.currentDifficulty);
            RefreshSummary();
        }

        public void CycleGraphicsQuality()
        {
            var s = GameSessionManager.EnsureInstance();
            int count = QualitySettings.names != null ? QualitySettings.names.Length : 1;
            int next = count > 0 ? (s.qualityLevel + 1) % count : 0;
            s.SaveAndApplyAllSettings(s.masterVolume, s.engineVolume, s.hornVolume, s.environmentVolume,
                next, s.resolutionWidth, s.resolutionHeight, s.fullscreen, s.cameraSensitivity, s.hudVisible, s.showOperationsBoard, s.currentDifficulty);
            RefreshSummary();
        }

        public void RefreshSummary()
        {
            if (settingsSummaryText == null) return;
            var s = GameSessionManager.EnsureInstance();
            string qName = (QualitySettings.names != null && QualitySettings.names.Length > 0)
                ? QualitySettings.names[Mathf.Clamp(s.qualityLevel, 0, QualitySettings.names.Length - 1)]
                : "Default";
            settingsSummaryText.text =
                $"Audio: Master {Mathf.RoundToInt(s.masterVolume * 100f)}% | Engine {Mathf.RoundToInt(s.engineVolume * 100f)}% | Horn {Mathf.RoundToInt(s.hornVolume * 100f)}%\n" +
                $"Graphics: {qName} | {s.resolutionWidth}x{s.resolutionHeight} | Fullscreen: {s.fullscreen}\n" +
                $"Camera Sensitivity: {s.cameraSensitivity:F1}x | HUD Visible: {s.hudVisible} | Difficulty: {s.currentDifficulty}";
        }

        public static PauseMenuUI BuildDefaultUI(Transform canvasTransform)
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<PauseMenuUI>();
            if (existing != null) { Instance = existing; return existing; }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var panel = new GameObject("PauseMenuPanel");
            panel.transform.SetParent(canvasTransform, false);
            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.08f, 0.13f, 0.94f);
            var rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0.28f, 0.12f);
            rt.anchorMax = new Vector2(0.72f, 0.88f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var ui = panel.AddComponent<PauseMenuUI>();
            ui.panelRoot = panel;

            ui.headerText = CreateText(panel.transform, "Header", "SIMULATION PAUSED", 28, FontStyle.Bold, new Color(0.95f, 0.56f, 0.12f), TextAnchor.MiddleCenter, font, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.96f));
            ui.settingsSummaryText = CreateText(panel.transform, "Summary", "Settings", 15, FontStyle.Normal, new Color(0.85f, 0.9f, 0.96f), TextAnchor.MiddleCenter, font, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.85f));

            ui.resumeButton = CreateButton(panel.transform, "BtnResume", "RESUME", font, new Color(0.95f, 0.56f, 0.12f), Color.black, new Vector2(0.10f, 0.61f), new Vector2(0.90f, 0.70f));
            ui.restartButton = CreateButton(panel.transform, "BtnRestart", "RESTART MISSION", font, new Color(0.15f, 0.21f, 0.30f), Color.white, new Vector2(0.10f, 0.51f), new Vector2(0.90f, 0.59f));
            ui.cameraSensButton = CreateButton(panel.transform, "BtnCamSens", "CAMERA SETTINGS (SENSITIVITY)", font, new Color(0.15f, 0.21f, 0.30f), Color.white, new Vector2(0.10f, 0.41f), new Vector2(0.90f, 0.49f));
            ui.controlHudButton = CreateButton(panel.transform, "BtnControlHud", "CONTROL SETTINGS (HUD TOGGLE)", font, new Color(0.15f, 0.21f, 0.30f), Color.white, new Vector2(0.10f, 0.31f), new Vector2(0.90f, 0.39f));
            ui.audioVolButton = CreateButton(panel.transform, "BtnAudio", "AUDIO SETTINGS (MASTER VOL)", font, new Color(0.15f, 0.21f, 0.30f), Color.white, new Vector2(0.10f, 0.21f), new Vector2(0.90f, 0.29f));
            ui.graphicsQualityButton = CreateButton(panel.transform, "BtnGraphics", "GRAPHICS SETTINGS (QUALITY)", font, new Color(0.15f, 0.21f, 0.30f), Color.white, new Vector2(0.10f, 0.11f), new Vector2(0.90f, 0.19f));
            ui.mainMenuButton = CreateButton(panel.transform, "BtnMainMenu", "RETURN TO MAIN MENU", font, new Color(0.28f, 0.14f, 0.14f), Color.white, new Vector2(0.10f, 0.02f), new Vector2(0.90f, 0.09f));

            ui.resumeButton.onClick.AddListener(ui.Resume);
            ui.restartButton.onClick.AddListener(ui.RestartMission);
            ui.cameraSensButton.onClick.AddListener(ui.CycleCameraSensitivity);
            ui.controlHudButton.onClick.AddListener(ui.ToggleHudVisibility);
            ui.audioVolButton.onClick.AddListener(ui.CycleMasterAudio);
            ui.graphicsQualityButton.onClick.AddListener(ui.CycleGraphicsQuality);
            ui.mainMenuButton.onClick.AddListener(ui.ReturnToMainMenu);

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
            CreateText(go.transform, "Label", label, 16, FontStyle.Bold, tc, TextAnchor.MiddleCenter, f, Vector2.zero, Vector2.one);
            return btn;
        }
    }
}
