using System.Collections.Generic;
using UnityEngine;

namespace IndianRailSim.Audio
{
    /// <summary>
    /// Complete Indian Railways audio controller managing WAP-7 locomotive channels,
    /// coach/bogie/flange-squeal & rail-joint pooled audio, primary/secondary horn with hold/release,
    /// environment ambience with station proximity gating, 3D attenuation, and persistent volume settings.
    /// </summary>
    public class TrainAudioController : MonoBehaviour
    {
        private const string PrefMaster = "IRS_Audio_Master";
        private const string PrefEngine = "IRS_Audio_Engine";
        private const string PrefHorn = "IRS_Audio_Horn";
        private const string PrefEnv = "IRS_Audio_Env";
        private const string PrefUI = "IRS_Audio_UI";
        private const string PrefMute = "IRS_Audio_Mute";

        [Header("Locomotive Audio Channels")]
        public AudioSource tractionSource;
        public AudioSource tractionHighSpeedSource;
        public AudioSource locoHumSource;
        public AudioSource compressorSource;
        public AudioSource coolingFanSource;
        public AudioSource pantographSource;
        public AudioSource trackRollSource;
        public AudioSource locoIdleSource;

        [Header("Horn Channels")]
        public AudioSource hornSource;
        public AudioSource secondaryHornSource;

        [Header("Coach, Bogie & Brake Audio Channels")]
        public AudioSource coachRollSource;
        public AudioSource coachVibrationSource;
        public AudioSource bogieMovementSource;
        public AudioSource wheelFlangeSquealSource;
        public AudioSource brakeHissSource;
        public AudioSource brakeReleaseSource;
        public AudioSource emergencyBrakeSource;
        public AudioClip railJointClip;

        [Header("Environment & UI Audio Channels")]
        public AudioSource stationAmbienceSource;
        public AudioSource platformCrowdSource;
        public AudioSource platformAnnouncementSource;
        public AudioSource crossingBellSource;
        public AudioSource rainThunderSource;
        public AudioSource thunderSource;
        public AudioSource windAmbienceSource;
        public AudioSource tracksideAmbienceSource;
        public AudioSource uiAudioSource;

        [Header("Audio Settings (0..1)")]
        [Range(0f, 1f)] public float masterVolume = 1.0f;
        [Range(0f, 1f)] public float engineVolume = 0.85f;
        [Range(0f, 1f)] public float hornVolume = 0.90f;
        [Range(0f, 1f)] public float environmentVolume = 0.75f;
        [Range(0f, 1f)] public float uiVolume = 0.80f;
        public bool isMuted;

        [Header("Environment State")]
        [SerializeField] private bool isNearStation;

        [Header("3D Attenuation & Pooling")]
        [SerializeField] private float locoMinDistance = 6f;
        [SerializeField] private float locoMaxDistance = 180f;
        [SerializeField] private float hornMaxDistance = 350f;
        [SerializeField] private float railJointSpacingMeters = 13.0f;
        [SerializeField] private int railJointPoolSize = 3;

        private readonly List<AudioSource> _railJointPool = new List<AudioSource>();
        private int _railJointPoolIndex;
        private float _railJointAccumulatedMeters;
        private float _prevBrake01;
        private bool _prevEmergencyActive;
        private bool _prevPantographRaised = true;
        private float _brakeEventCooldown;

        public bool IsNearStation => isNearStation;
        public bool IsPrimaryHornActive { get; private set; }
        public bool IsSecondaryHornActive { get; private set; }
        public float LastTractionPitch { get; private set; } = 1f;
        public float LastTractionVolume { get; private set; }
        public float LastHighSpeedTractionVolume { get; private set; }
        public float LastRollVolume { get; private set; }
        public float LastBrakeHissVolume { get; private set; }
        public float LastFlangeSquealVolume { get; private set; }
        public float LastStationAmbienceVolume { get; private set; }
        public int RailJointTriggerCount { get; private set; }
        public int BrakeApplyTriggerCount { get; private set; }
        public int BrakeReleaseTriggerCount { get; private set; }
        public int EmergencyBrakeTriggerCount { get; private set; }

        private void Awake()
        {
            LoadAudioSettings();
            EnsureDefaultAudioSources();
            ApplyMasterMute();
        }

        public void SetStationProximity(bool nearStation)
        {
            isNearStation = nearStation;
        }

        /// <summary>
        /// Ensures placeholder AudioSources exist with Android/Windows-friendly 3D attenuation
        /// and initializes the pooled rail-joint AudioSources.
        /// </summary>
        public void EnsureDefaultAudioSources()
        {
            tractionSource = EnsureChannel("Audio_WAP7_TractionMotor", tractionSource, true, true, locoMinDistance, locoMaxDistance);
            tractionHighSpeedSource = EnsureChannel("Audio_WAP7_TractionHighSpeed", tractionHighSpeedSource, true, true, locoMinDistance, locoMaxDistance);
            locoHumSource = EnsureChannel("Audio_WAP7_ElectricHum", locoHumSource, true, true, locoMinDistance, locoMaxDistance * 0.7f);
            compressorSource = EnsureChannel("Audio_WAP7_Compressor", compressorSource, true, true, locoMinDistance, locoMaxDistance * 0.6f);
            coolingFanSource = EnsureChannel("Audio_WAP7_CoolingFan", coolingFanSource, true, true, locoMinDistance, locoMaxDistance * 0.75f);
            pantographSource = EnsureChannel("Audio_WAP7_Pantograph", pantographSource, false, true, locoMinDistance, locoMaxDistance * 0.6f);
            trackRollSource = EnsureChannel("Audio_WAP7_WheelRailRoll", trackRollSource, true, true, locoMinDistance, locoMaxDistance);
            locoIdleSource = EnsureChannel("Audio_WAP7_Idle", locoIdleSource, true, true, locoMinDistance, locoMaxDistance * 0.6f);

            hornSource = EnsureChannel("Audio_Horn_Primary", hornSource, true, true, 10f, hornMaxDistance);
            secondaryHornSource = EnsureChannel("Audio_Horn_Secondary", secondaryHornSource, true, true, 10f, hornMaxDistance);

            coachRollSource = EnsureChannel("Audio_Coach_WheelRoll", coachRollSource, true, true, locoMinDistance, locoMaxDistance);
            coachVibrationSource = EnsureChannel("Audio_Coach_Vibration", coachVibrationSource, true, true, locoMinDistance, locoMaxDistance * 0.6f);
            bogieMovementSource = EnsureChannel("Audio_Coach_Bogie", bogieMovementSource, true, true, locoMinDistance, locoMaxDistance * 0.6f);
            wheelFlangeSquealSource = EnsureChannel("Audio_Wheel_FlangeSqueal", wheelFlangeSquealSource, true, true, locoMinDistance, locoMaxDistance * 0.75f);
            brakeHissSource = EnsureChannel("Audio_Brake_Apply", brakeHissSource, true, true, locoMinDistance, locoMaxDistance * 0.7f);
            brakeReleaseSource = EnsureChannel("Audio_Brake_Release", brakeReleaseSource, false, true, locoMinDistance, locoMaxDistance * 0.7f);
            emergencyBrakeSource = EnsureChannel("Audio_Brake_Emergency", emergencyBrakeSource, false, true, locoMinDistance, locoMaxDistance);

            stationAmbienceSource = EnsureChannel("Audio_Env_Station", stationAmbienceSource, true, false, 10f, 120f);
            platformCrowdSource = EnsureChannel("Audio_Env_PlatformCrowd", platformCrowdSource, true, false, 10f, 120f);
            platformAnnouncementSource = EnsureChannel("Audio_Env_Announcement", platformAnnouncementSource, false, false, 10f, 150f);
            crossingBellSource = EnsureChannel("Audio_Env_CrossingBell", crossingBellSource, true, true, 5f, 140f);
            rainThunderSource = EnsureChannel("Audio_Env_Rain", rainThunderSource, true, false, 10f, 200f);
            thunderSource = EnsureChannel("Audio_Env_Thunder", thunderSource, false, false, 10f, 250f);
            windAmbienceSource = EnsureChannel("Audio_Env_Wind", windAmbienceSource, true, false, 10f, 200f);
            tracksideAmbienceSource = EnsureChannel("Audio_Env_Trackside", tracksideAmbienceSource, true, false, 10f, 180f);
            uiAudioSource = EnsureChannel("Audio_UI", uiAudioSource, false, false, 1f, 50f);

            if (_railJointPool.Count == 0)
            {
                for (int i = 0; i < Mathf.Max(1, railJointPoolSize); i++)
                {
                    AudioSource pooled = EnsureChannel($"Audio_RailJoint_Pool_{i}", null, false, true, 4f, 110f);
                    _railJointPool.Add(pooled);
                }
            }
        }

        private AudioSource EnsureChannel(string childName, AudioSource existing, bool loop, bool spatial3D, float minDist, float maxDist)
        {
            AudioSource src = existing;
            if (src == null)
            {
                Transform child = transform.Find(childName);
                if (child == null)
                {
                    var go = new GameObject(childName);
                    go.transform.SetParent(transform, false);
                    child = go.transform;
                }
                src = child.GetComponent<AudioSource>();
                if (src == null) src = child.gameObject.AddComponent<AudioSource>();
            }

            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = spatial3D ? 1.0f : 0.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.dopplerLevel = spatial3D ? 0.35f : 0f;
            return src;
        }

        public void UpdateAudio(float speedKmh, float throttle01, float brake01)
        {
            UpdateAudio(speedKmh, throttle01, Mathf.RoundToInt(throttle01 * 8f), brake01, 0f, 0f, true, 5.0f, false, 0f, Time.deltaTime);
        }

        public void UpdateAudio(
            float speedKmh,
            float throttle01,
            int throttleNotch,
            float brake01,
            float accelerationMs2,
            float travelDeltaMeters,
            bool pantographRaised,
            float brakePipePressureKgCm2,
            float dt)
        {
            UpdateAudio(speedKmh, throttle01, throttleNotch, brake01, accelerationMs2, travelDeltaMeters, pantographRaised, brakePipePressureKgCm2, false, 0f, dt);
        }

        public void UpdateAudio(
            float speedKmh,
            float throttle01,
            int throttleNotch,
            float brake01,
            float accelerationMs2,
            float travelDeltaMeters,
            bool pantographRaised,
            float brakePipePressureKgCm2,
            bool emergencyBrakeActive,
            float curveYawRateDegPerSec,
            float dt)
        {
            float absSpeed = Mathf.Abs(speedKmh);
            float speedT = Mathf.Clamp01(absSpeed / 130f);
            float notchT = Mathf.Clamp01(throttleNotch / 8f);
            float effectiveMaster = isMuted ? 0f : masterVolume;
            float engScale = effectiveMaster * engineVolume;
            float envScale = effectiveMaster * environmentVolume;

            if (_brakeEventCooldown > 0f) _brakeEventCooldown -= Mathf.Max(0f, dt);

            // 1. Pantograph state change sound
            if (pantographRaised != _prevPantographRaised)
            {
                _prevPantographRaised = pantographRaised;
                PlayClipSafe(pantographSource, engScale * 0.8f);
            }

            // 2. Traction motor (low/mid accel + high-speed running crossfade) & electric hum
            float accelLoad = Mathf.Clamp01(Mathf.Abs(accelerationMs2) / 0.8f);
            float highSpeedBlend = Mathf.Clamp01((absSpeed - 35f) / 45f);
            float totalTractionVol = pantographRaised
                ? Mathf.Clamp01(0.08f + notchT * 0.65f + speedT * 0.25f + accelLoad * 0.15f) * engScale
                : 0f;
            float tractionPitch = Mathf.Lerp(0.65f, 2.05f, speedT) + notchT * 0.12f;

            LastTractionVolume = totalTractionVol;
            LastHighSpeedTractionVolume = totalTractionVol * highSpeedBlend;
            LastTractionPitch = tractionPitch;
            ApplyLoopState(tractionSource, totalTractionVol * (1f - highSpeedBlend * 0.55f), tractionPitch);
            ApplyLoopState(tractionHighSpeedSource, LastHighSpeedTractionVolume, Mathf.Lerp(0.85f, 1.35f, speedT));

            float humVol = (pantographRaised ? Mathf.Lerp(0.22f, 0.45f, notchT) : 0f) * engScale;
            ApplyLoopState(locoHumSource, humVol, Mathf.Lerp(0.95f, 1.15f, notchT));

            float idleVol = (pantographRaised ? 0.20f : 0.06f) * engScale;
            ApplyLoopState(locoIdleSource, idleVol, 1.0f);

            // 3. Cooling fans & compressor
            float fanVol = Mathf.Lerp(0.10f, 0.65f, Mathf.Max(notchT * 0.8f, speedT * 0.6f)) * engScale;
            ApplyLoopState(coolingFanSource, fanVol, Mathf.Lerp(0.85f, 1.35f, notchT));

            bool compressorNeeded = pantographRaised && brakePipePressureKgCm2 < 4.85f;
            ApplyLoopState(compressorSource, compressorNeeded ? 0.45f * engScale : 0f, 1.0f);

            // 4. Locomotive, Coach, Bogie rolling & Curve Flange Squeal
            float rollVol = (absSpeed > 0.3f ? Mathf.Clamp01(absSpeed / 45f) * 0.72f : 0f) * engScale;
            float rollPitch = Mathf.Lerp(0.60f, 1.55f, speedT);
            LastRollVolume = rollVol;
            ApplyLoopState(trackRollSource, rollVol, rollPitch);
            ApplyLoopState(coachRollSource, rollVol * 0.85f, rollPitch * 0.98f);
            ApplyLoopState(coachVibrationSource, speedT * 0.55f * engScale, Mathf.Lerp(0.8f, 1.2f, speedT));
            ApplyLoopState(bogieMovementSource, rollVol * 0.50f, Mathf.Lerp(0.85f, 1.25f, speedT));

            float squealVol = (absSpeed > 4f && Mathf.Abs(curveYawRateDegPerSec) > 0.8f)
                ? Mathf.Clamp01((Mathf.Abs(curveYawRateDegPerSec) - 0.8f) / 6.0f) * 0.55f * engScale
                : 0f;
            LastFlangeSquealVolume = squealVol;
            ApplyLoopState(wheelFlangeSquealSource, squealVol, Mathf.Lerp(0.92f, 1.18f, speedT));

            // 5. Braking hiss, air release & emergency brake
            if (emergencyBrakeActive && !_prevEmergencyActive)
            {
                EmergencyBrakeTriggerCount++;
                PlayClipSafe(emergencyBrakeSource, engScale * 0.95f);
            }
            _prevEmergencyActive = emergencyBrakeActive;

            float brakeVol = (absSpeed > 0.5f && brake01 > 0.08f) ? Mathf.Clamp01(brake01) * 0.60f * engScale : 0f;
            LastBrakeHissVolume = brakeVol;
            ApplyLoopState(brakeHissSource, brakeVol, Mathf.Lerp(0.9f, 1.15f, brake01));

            if (_brakeEventCooldown <= 0f)
            {
                if (brake01 - _prevBrake01 > 0.12f)
                {
                    BrakeApplyTriggerCount++;
                    _brakeEventCooldown = 0.25f;
                }
                else if (_prevBrake01 - brake01 > 0.12f)
                {
                    BrakeReleaseTriggerCount++;
                    PlayClipSafe(brakeReleaseSource, engScale * 0.65f);
                    _brakeEventCooldown = 0.25f;
                }
            }
            _prevBrake01 = brake01;

            // 6. Distance-based pooled rail-joint clacks (non-repetitive)
            _railJointAccumulatedMeters += Mathf.Abs(travelDeltaMeters);
            if (_railJointAccumulatedMeters >= railJointSpacingMeters)
            {
                _railJointAccumulatedMeters -= railJointSpacingMeters;
                TriggerPooledRailJoint(speedT * engScale * 0.65f);
            }

            // 7. Environment ambience (station gated by proximity; wind/trackside scale with speed)
            float stationVol = isNearStation ? 0.50f * envScale : 0f;
            LastStationAmbienceVolume = stationVol;
            ApplyLoopState(stationAmbienceSource, stationVol, 1.0f);
            ApplyLoopState(platformCrowdSource, stationVol * 0.85f, 1.0f);

            if (windAmbienceSource != null)
            {
                float windVol = Mathf.Lerp(0.12f, 0.55f, speedT) * envScale;
                ApplyLoopState(windAmbienceSource, windVol, Mathf.Lerp(0.9f, 1.25f, speedT));
            }
            if (tracksideAmbienceSource != null)
            {
                ApplyLoopState(tracksideAmbienceSource, Mathf.Lerp(0.18f, 0.45f, speedT) * envScale, 1.0f);
            }
        }

        private void TriggerPooledRailJoint(float volume)
        {
            RailJointTriggerCount++;
            if (railJointClip == null || _railJointPool.Count == 0 || volume <= 0.001f) return;

            AudioSource src = _railJointPool[_railJointPoolIndex];
            _railJointPoolIndex = (_railJointPoolIndex + 1) % _railJointPool.Count;
            if (src == null) return;

            src.pitch = Random.Range(0.94f, 1.06f);
            src.volume = volume;
            src.PlayOneShot(railJointClip, volume);
        }

        private static void ApplyLoopState(AudioSource src, float volume, float pitch)
        {
            if (src == null) return;
            src.volume = Mathf.Clamp01(volume);
            src.pitch = Mathf.Clamp(pitch, 0.25f, 3.0f);

            if (src.clip == null) return;
            if (volume > 0.005f && !src.isPlaying)
                src.Play();
            else if (volume <= 0.005f && src.isPlaying)
                src.Pause();
        }

        private static void PlayClipSafe(AudioSource src, float volume)
        {
            if (src == null || src.clip == null || volume <= 0.001f) return;
            src.PlayOneShot(src.clip, Mathf.Clamp01(volume));
        }

        public void StartHorn(bool secondary = false)
        {
            float effectiveHornVol = isMuted ? 0f : masterVolume * hornVolume;
            if (secondary)
            {
                if (IsSecondaryHornActive) return;
                IsSecondaryHornActive = true;
                if (secondaryHornSource != null)
                {
                    secondaryHornSource.volume = effectiveHornVol;
                    if (secondaryHornSource.clip != null && !secondaryHornSource.isPlaying)
                        secondaryHornSource.Play();
                }
            }
            else
            {
                if (IsPrimaryHornActive) return;
                IsPrimaryHornActive = true;
                if (hornSource != null)
                {
                    hornSource.volume = effectiveHornVol;
                    if (hornSource.clip != null && !hornSource.isPlaying)
                        hornSource.Play();
                }
            }
        }

        public void StopHorn(bool secondary = false)
        {
            if (secondary)
            {
                IsSecondaryHornActive = false;
                if (secondaryHornSource != null && secondaryHornSource.isPlaying)
                    secondaryHornSource.Stop();
            }
            else
            {
                IsPrimaryHornActive = false;
                if (hornSource != null && hornSource.isPlaying)
                    hornSource.Stop();
            }
        }

        public void PlayHorn()
        {
            float effectiveHornVol = isMuted ? 0f : masterVolume * hornVolume;
            if (hornSource != null && hornSource.clip != null && !IsPrimaryHornActive)
                hornSource.PlayOneShot(hornSource.clip, effectiveHornVol);
        }

        public void PlayUISound(AudioClip clip)
        {
            if (uiAudioSource == null || clip == null || isMuted) return;
            uiAudioSource.PlayOneShot(clip, masterVolume * uiVolume);
        }

        public void SetVolumes(float master, float engine, float horn, float environment, float ui, bool mute)
        {
            masterVolume = Mathf.Clamp01(master);
            engineVolume = Mathf.Clamp01(engine);
            hornVolume = Mathf.Clamp01(horn);
            environmentVolume = Mathf.Clamp01(environment);
            uiVolume = Mathf.Clamp01(ui);
            isMuted = mute;
            ApplyMasterMute();
            SaveAudioSettings();
        }

        public void ApplyMasterMute()
        {
            AudioListener.volume = isMuted ? 0f : masterVolume;
            if (IsPrimaryHornActive && hornSource != null)
                hornSource.volume = isMuted ? 0f : masterVolume * hornVolume;
            if (IsSecondaryHornActive && secondaryHornSource != null)
                secondaryHornSource.volume = isMuted ? 0f : masterVolume * hornVolume;
        }

        public void SaveAudioSettings()
        {
            PlayerPrefs.SetFloat(PrefMaster, masterVolume);
            PlayerPrefs.SetFloat(PrefEngine, engineVolume);
            PlayerPrefs.SetFloat(PrefHorn, hornVolume);
            PlayerPrefs.SetFloat(PrefEnv, environmentVolume);
            PlayerPrefs.SetFloat(PrefUI, uiVolume);
            PlayerPrefs.SetInt(PrefMute, isMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void LoadAudioSettings()
        {
            masterVolume = PlayerPrefs.GetFloat(PrefMaster, masterVolume);
            engineVolume = PlayerPrefs.GetFloat(PrefEngine, engineVolume);
            hornVolume = PlayerPrefs.GetFloat(PrefHorn, hornVolume);
            environmentVolume = PlayerPrefs.GetFloat(PrefEnv, environmentVolume);
            uiVolume = PlayerPrefs.GetFloat(PrefUI, uiVolume);
            isMuted = PlayerPrefs.GetInt(PrefMute, isMuted ? 1 : 0) == 1;
        }

        public List<string> GetMissingAudioClipChannels()
        {
            var missing = new List<string>();
            void Check(string label, AudioSource src) { if (src == null || src.clip == null) missing.Add(label); }
            Check("WAP-7 Traction Motor", tractionSource);
            Check("WAP-7 Traction High-Speed", tractionHighSpeedSource);
            Check("WAP-7 Electric Hum", locoHumSource);
            Check("WAP-7 Compressor", compressorSource);
            Check("WAP-7 Cooling Fan", coolingFanSource);
            Check("WAP-7 Pantograph", pantographSource);
            Check("Locomotive Wheel/Rail Roll", trackRollSource);
            Check("Locomotive Idle", locoIdleSource);
            Check("Primary Horn", hornSource);
            Check("Secondary Horn", secondaryHornSource);
            Check("Coach Wheel Roll", coachRollSource);
            Check("Coach Vibration", coachVibrationSource);
            Check("Bogie Movement", bogieMovementSource);
            Check("Wheel Flange Squeal", wheelFlangeSquealSource);
            Check("Air Brake Apply", brakeHissSource);
            Check("Air Brake Release", brakeReleaseSource);
            Check("Emergency Brake", emergencyBrakeSource);
            if (railJointClip == null) missing.Add("Rail Joint Clack");
            Check("Station Ambience", stationAmbienceSource);
            Check("Platform Crowd", platformCrowdSource);
            Check("Platform Announcement", platformAnnouncementSource);
            Check("Railway Crossing Bell", crossingBellSource);
            Check("Rain", rainThunderSource);
            Check("Thunder", thunderSource);
            Check("Wind Ambience", windAmbienceSource);
            Check("Trackside Ambience", tracksideAmbienceSource);
            return missing;
        }
    }
}
