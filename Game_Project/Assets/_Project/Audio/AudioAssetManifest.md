# Indian Railway Train Simulator — Audio Asset Manifest

All downloaded audio files in `Assets/_Project/Audio/` are verified **CC0 1.0** or **Public Domain** from Wikimedia Commons.

## Imported Audio Assets (14 Files)

| File | Category | License | Source URL | Assigned `TrainAudioController` Channel |
| :--- | :--- | :--- | :--- | :--- |
| `Horns/Horn_Primary_WABCO_E2.ogg` | Horns | CC0 1.0 | https://commons.wikimedia.org/wiki/File:WABCO_E2.ogg | `hornSource` |
| `Horns/Horn_Secondary_WABCO_E2_B1.ogg` | Horns | CC0 1.0 | https://commons.wikimedia.org/wiki/File:WABCO_E2-B1.ogg | `secondaryHornSource` |
| `Locomotive/Loco_Electric_Idle_323239.ogg` | Locomotive | CC0 1.0 | https://commons.wikimedia.org/wiki/File:Northern_Trains_323239_DMSO_A,_on_the_Crewe_to_Manchester_line,_Jan_2022.ogg | `locoIdleSource` |
| `Locomotive/Loco_Traction_Accel_CRH6A.ogg` | Locomotive | CC0 1.0 | https://commons.wikimedia.org/wiki/File:Departure_sound_of_CRH6A-0640.ogg | `tractionSource` |
| `Locomotive/Loco_Traction_HighSpeed_323202.ogg` | Locomotive | CC0 1.0 | https://commons.wikimedia.org/wiki/File:West_Midlands_Railway_323202_DMSO_B,_between_Sutton_Coldfield_and_Lichfield_City,_Jan_2022.ogg | `tractionHighSpeedSource` |
| `Locomotive/Loco_Transformer_Hum_50Hz.ogg` | Locomotive | Public Domain | https://commons.wikimedia.org/wiki/File:MainsBrum50Hz.ogg | `locoHumSource` |
| `Locomotive/Loco_Air_Compressor.wav` | Locomotive | Public Domain | https://commons.wikimedia.org/wiki/File:Compressor_motor.ogg (converted to 44.1kHz WAV) | `compressorSource` |
| `Movement/Train_Wheel_Rolling_EP727.ogg` | Movement | CC0 1.0 | https://commons.wikimedia.org/wiki/File:Taiwan_railways_EP727_train_cars_sounds.ogg | `trackRollSource` & `coachRollSource` |
| `Movement/Train_Trackside_456013.ogg` | Movement | CC0 1.0 | https://commons.wikimedia.org/wiki/File:South_Western_Railway_456013_between_Ewell_West_and_Bookham,_Jan_2022.ogg | `tracksideAmbienceSource` |
| `Braking/Brake_Air_Application.wav` | Braking | Public Domain | https://commons.wikimedia.org/wiki/File:Can_of_compressed_air.ogg (converted to 44.1kHz WAV) | `brakeHissSource` |
| `Braking/Brake_Arrival_CRH6A.ogg` | Braking | CC0 1.0 | https://commons.wikimedia.org/wiki/File:Arrival_sound_of_CRH6A-0640.ogg | `brakeReleaseSource` |
| `Environment/Env_Wind.ogg` | Environment | CC0 1.0 | https://commons.wikimedia.org/wiki/File:Howling_wind.ogg | `windAmbienceSource` |
| `Environment/Env_Rain.wav` | Environment | Public Domain | https://commons.wikimedia.org/wiki/File:Rain_(1).ogg (converted to 44.1kHz WAV) | `rainThunderSource` |
| `Environment/Env_Thunder.wav` | Environment | Public Domain | https://commons.wikimedia.org/wiki/File:Storm_thunderbolts.ogg (converted to 44.1kHz WAV) | `thunderSource` |

## Unassigned Channels (No Suitable CC0/PD Asset Downloaded)
The following channels remain unassigned (`clip == null`) and safely skip playback until compatible CC0/royalty-free clips are provided:
- `coolingFanSource` (WAP-7 Cooling Fan)
- `pantographSource` (Pantograph Electrical Sound)
- `railJointClip` (Rail Joint Clack)
- `coachVibrationSource` (Coach Vibration)
- `bogieMovementSource` (Bogie Movement)
- `wheelFlangeSquealSource` (Curve Wheel Flange Squeal)
- `emergencyBrakeSource` (Emergency Braking Sound)
- `stationAmbienceSource` (Railway Station Ambience)
- `platformCrowdSource` (Platform Crowd Ambience)
- `platformAnnouncementSource` (Platform Announcements)
- `crossingBellSource` (Railway Crossing Bell)
