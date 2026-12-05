using UnityEngine;
using IndianRailSim.Station;

namespace IndianRailSim.Environment
{
    public enum TimeOfDayPreset
    {
        Day = 0,
        Sunrise = 1,
        Sunset = 2,
        Night = 3
    }

    /// <summary>
    /// Controls time-of-day lighting (Day, Sunrise, Sunset, Night), fog, rain particles,
    /// mobile-friendly wet-track smoothness, subtle cloud shadow modulation, and environmental reflections.
    /// </summary>
    public class StationEnvironmentController : MonoBehaviour
    {
        [Header("Scene References")]
        public Light sunLight;
        public RailwayStationController stationController;
        public ParticleSystem rainParticles;
        public Material railMaterial;
        public Material ballastMaterial;

        [Header("Atmosphere State")]
        public TimeOfDayPreset currentTimeOfDay = TimeOfDayPreset.Day;
        public bool fogEnabled = true;
        public bool rainEnabled;
        public bool wetTrackEnabled;
        public bool cloudShadowsEnabled = true;

        private float _baseSunIntensity = 1.6f;
        private float _cloudPhase;

        public bool IsWetTrackActive => wetTrackEnabled;

        private void Start()
        {
            ApplyTimeOfDay(currentTimeOfDay);
            SetRain(rainEnabled);
            SetWetTrack(wetTrackEnabled);
        }

        private void Update()
        {
            if (cloudShadowsEnabled && sunLight != null && currentTimeOfDay == TimeOfDayPreset.Day)
            {
                _cloudPhase += Time.deltaTime * 0.12f;
                sunLight.intensity = _baseSunIntensity * (0.92f + 0.08f * Mathf.Sin(_cloudPhase));
            }
        }

        public void ApplyTimeOfDay(TimeOfDayPreset preset)
        {
            currentTimeOfDay = preset;
            if (sunLight == null) sunLight = FindFirstObjectByType<Light>();

            bool nightMode = false;
            switch (preset)
            {
                case TimeOfDayPreset.Day:
                    _baseSunIntensity = 1.6f;
                    if (sunLight != null)
                    {
                        sunLight.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
                        sunLight.color = new Color(1.0f, 0.97f, 0.92f);
                        sunLight.intensity = _baseSunIntensity;
                    }
                    RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.52f);
                    RenderSettings.reflectionIntensity = 1.0f;
                    RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.90f);
                    RenderSettings.fogDensity = 0.0012f;
                    break;

                case TimeOfDayPreset.Sunrise:
                    _baseSunIntensity = 1.1f;
                    if (sunLight != null)
                    {
                        sunLight.transform.rotation = Quaternion.Euler(14f, 65f, 0f);
                        sunLight.color = new Color(1.0f, 0.68f, 0.42f);
                        sunLight.intensity = _baseSunIntensity;
                    }
                    RenderSettings.ambientLight = new Color(0.38f, 0.30f, 0.28f);
                    RenderSettings.reflectionIntensity = 0.85f;
                    RenderSettings.fogColor = new Color(0.85f, 0.68f, 0.55f);
                    RenderSettings.fogDensity = 0.0022f;
                    nightMode = true;
                    break;

                case TimeOfDayPreset.Sunset:
                    _baseSunIntensity = 0.95f;
                    if (sunLight != null)
                    {
                        sunLight.transform.rotation = Quaternion.Euler(10f, -110f, 0f);
                        sunLight.color = new Color(1.0f, 0.52f, 0.28f);
                        sunLight.intensity = _baseSunIntensity;
                    }
                    RenderSettings.ambientLight = new Color(0.32f, 0.24f, 0.26f);
                    RenderSettings.reflectionIntensity = 0.80f;
                    RenderSettings.fogColor = new Color(0.72f, 0.48f, 0.42f);
                    RenderSettings.fogDensity = 0.0024f;
                    nightMode = true;
                    break;

                case TimeOfDayPreset.Night:
                    _baseSunIntensity = 0.28f;
                    if (sunLight != null)
                    {
                        sunLight.transform.rotation = Quaternion.Euler(35f, 140f, 0f);
                        sunLight.color = new Color(0.28f, 0.36f, 0.58f);
                        sunLight.intensity = _baseSunIntensity;
                    }
                    RenderSettings.ambientLight = new Color(0.10f, 0.12f, 0.18f);
                    RenderSettings.reflectionIntensity = 0.45f;
                    RenderSettings.fogColor = new Color(0.05f, 0.07f, 0.11f);
                    RenderSettings.fogDensity = 0.0028f;
                    nightMode = true;
                    break;
            }

            RenderSettings.fog = fogEnabled;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            if (stationController != null)
                stationController.SetNightLighting(nightMode, preset == TimeOfDayPreset.Night ? 1.2f : 0.7f);
        }

        public void SetFog(bool enabled, float density = 0.002f)
        {
            fogEnabled = enabled;
            RenderSettings.fog = enabled;
            RenderSettings.fogDensity = density;
        }

        public void SetRain(bool enabled)
        {
            rainEnabled = enabled;
            SetWetTrack(enabled);
            if (rainParticles != null)
            {
                if (enabled && !rainParticles.isPlaying) rainParticles.Play();
                else if (!enabled && rainParticles.isPlaying) rainParticles.Stop();
            }
        }

        public void SetWetTrack(bool wet)
        {
            wetTrackEnabled = wet;
            if (railMaterial != null)
                railMaterial.SetFloat("_Smoothness", wet ? 0.94f : 0.72f);
            if (ballastMaterial != null)
                ballastMaterial.SetFloat("_Smoothness", wet ? 0.52f : 0.18f);
        }
    }
}
