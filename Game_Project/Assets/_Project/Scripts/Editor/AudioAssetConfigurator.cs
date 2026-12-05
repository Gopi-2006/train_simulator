using System.IO;
using UnityEditor;
using UnityEngine;
using IndianRailSim.Audio;

namespace IndianRailSim.Editor
{
    public static class AudioAssetConfigurator
    {
        private const string AudioRoot = "Assets/_Project/Audio";

        [MenuItem("IndianRailSim/Configure Audio Importers (Android & Windows)")]
        public static void ConfigureAllAudioImporters()
        {
            if (!Directory.Exists(AudioRoot)) return;

            var files = new System.Collections.Generic.List<string>();
            files.AddRange(Directory.GetFiles(AudioRoot, "*.ogg", SearchOption.AllDirectories));
            files.AddRange(Directory.GetFiles(AudioRoot, "*.wav", SearchOption.AllDirectories));
            int configured = 0;

            foreach (string fullPath in files)
            {
                string assetPath = fullPath.Replace('\\', '/');
                if (!(AssetImporter.GetAtPath(assetPath) is AudioImporter importer)) continue;

                bool isEnv = assetPath.Contains("/Environment/");
                long fileBytes = new FileInfo(fullPath).Length;
                bool isLargeStream = fileBytes >= 500_000;

                importer.forceToMono = !isEnv;
                importer.loadInBackground = isLargeStream;

                var sampleSettings = new AudioImporterSampleSettings
                {
                    loadType = isLargeStream ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad,
                    compressionFormat = AudioCompressionFormat.Vorbis,
                    quality = isLargeStream ? 0.65f : 0.72f,
                    sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate
                };

                importer.defaultSampleSettings = sampleSettings;
                importer.SetOverrideSampleSettings("Android", sampleSettings);
                importer.SetOverrideSampleSettings("Standalone", sampleSettings);
                importer.SaveAndReimport();
                configured++;
            }

            Debug.Log($"[AudioAssetConfigurator] Configured {configured} audio assets for Android & Windows.");
        }

        public static int AssignClipsToTrainAudioController(TrainAudioController audio)
        {
            if (audio == null) return 0;
            audio.EnsureDefaultAudioSources();

            int assigned = 0;
            void Assign(AudioSource src, string relPath)
            {
                if (src == null) return;
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{relPath}");
                if (clip != null)
                {
                    src.clip = clip;
                    assigned++;
                }
            }

            Assign(audio.hornSource, "Horns/Horn_Primary_WABCO_E2.ogg");
            Assign(audio.secondaryHornSource, "Horns/Horn_Secondary_WABCO_E2_B1.ogg");
            Assign(audio.locoIdleSource, "Locomotive/Loco_Electric_Idle_323239.ogg");
            Assign(audio.tractionSource, "Locomotive/Loco_Traction_Accel_CRH6A.ogg");
            Assign(audio.tractionHighSpeedSource, "Locomotive/Loco_Traction_HighSpeed_323202.ogg");
            Assign(audio.locoHumSource, "Locomotive/Loco_Transformer_Hum_50Hz.ogg");
            Assign(audio.compressorSource, "Locomotive/Loco_Air_Compressor.wav");
            Assign(audio.trackRollSource, "Movement/Train_Wheel_Rolling_EP727.ogg");
            Assign(audio.coachRollSource, "Movement/Train_Wheel_Rolling_EP727.ogg");
            Assign(audio.tracksideAmbienceSource, "Movement/Train_Trackside_456013.ogg");
            Assign(audio.brakeHissSource, "Braking/Brake_Air_Application.wav");
            Assign(audio.brakeReleaseSource, "Braking/Brake_Arrival_CRH6A.ogg");
            Assign(audio.windAmbienceSource, "Environment/Env_Wind.ogg");
            Assign(audio.rainThunderSource, "Environment/Env_Rain.wav");
            Assign(audio.thunderSource, "Environment/Env_Thunder.wav");

            EditorUtility.SetDirty(audio);
            return assigned;
        }
    }
}
