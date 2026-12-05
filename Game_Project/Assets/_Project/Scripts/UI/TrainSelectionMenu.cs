using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.Core;
using IndianRailSim.Train;

namespace IndianRailSim.UI
{
    public enum TrainCategory
    {
        All = 0,
        ElectricLocomotives = 1,
        DieselLocomotives = 2,
        PassengerTrains = 3,
        FreightTrains = 4,
        MEMU = 5,
        DEMU = 6,
        VandeBharat = 7
    }

    [Serializable]
    public struct TrainCardData
    {
        public string trainId;
        public string trainName;
        public TrainCategory category;
        public TrainFormationType trainType;
        public string powerType;
        public float maxSpeedKmh;
        public float powerOutputKw;
        public float totalWeightTons;
        public float tractiveEffortKn;
        public bool electrificationRequired;
        public int coachCount;
        public bool dedicated3DModelAvailable;
        public TrainDifficulty difficulty;
        public GameObject previewModel;
    }

    /// <summary>
    /// Complete Train Selection Menu architecture with 7 Indian Railways categories,
    /// computed TrainCardData specs, single-instance 3D preview + rotation, Previous/Next,
    /// Select Train (invoking TrainFormationController.BuildFromFormationConfig), and Back.
    /// </summary>
    public class TrainSelectionMenu : MonoBehaviour
    {
        [Header("Available Fleet Formations")]
        public List<TrainFormationConfig> availableFormations = new List<TrainFormationConfig>();

        [Header("Preview & Active Train")]
        public Transform previewStageAnchor;
        public TrainController targetTrainController;
        public bool rotatePreview = true;
        public float previewRotateSpeedDeg = 18f;

        [Header("UI Panels & Card Texts")]
        public GameObject menuPanel;
        public Text categoryTitleText;
        public Text cardTrainNameText;
        public Text cardTrainTypeText;
        public Text cardSpecsText;
        public Text cardPowerTypeText;
        public Text cardMaxSpeedText;
        public Text cardCoachCountText;
        public Text cardDifficultyText;

        private readonly List<TrainFormationConfig> _filteredFormations = new List<TrainFormationConfig>();
        private GameObject _activePreviewInstance;

        public TrainCategory ActiveCategory { get; private set; } = TrainCategory.All;
        public int SelectedIndex { get; private set; }
        public IReadOnlyList<TrainFormationConfig> FilteredFormations => _filteredFormations;
        public TrainFormationConfig SelectedFormation =>
            (SelectedIndex >= 0 && SelectedIndex < _filteredFormations.Count)
                ? _filteredFormations[SelectedIndex]
                : null;

        public GameObject ActivePreviewInstance => _activePreviewInstance;
        public event Action<TrainCardData> OnFormationSelected;

        private void Start()
        {
            SelectCategory(TrainCategory.All);
        }

        private void Update()
        {
            if (rotatePreview && _activePreviewInstance != null && (menuPanel == null || menuPanel.activeSelf))
            {
                _activePreviewInstance.transform.Rotate(Vector3.up, previewRotateSpeedDeg * Time.unscaledDeltaTime, Space.Self);
            }
        }

        public void OpenMenu()
        {
            if (menuPanel != null) menuPanel.SetActive(true);
            SelectCategory(ActiveCategory);
        }

        public void Back()
        {
            ClearPreview();
            if (menuPanel != null) menuPanel.SetActive(false);
        }

        public void ToggleRotatePreview() => rotatePreview = !rotatePreview;

        public void SelectCategory(TrainCategory category)
        {
            ActiveCategory = category;
            _filteredFormations.Clear();

            if (availableFormations != null)
            {
                for (int i = 0; i < availableFormations.Count; i++)
                {
                    var f = availableFormations[i];
                    if (f == null) continue;
                    if (category == TrainCategory.All || MatchesCategory(f, category))
                        _filteredFormations.Add(f);
                }
            }

            if (categoryTitleText != null)
                categoryTitleText.text = $"CATEGORY: {category}";

            if (_filteredFormations.Count > 0)
                SelectFormation(0);
            else
                ClearPreview();
        }

        public void SelectCategoryByInt(int categoryIndex)
        {
            SelectCategory((TrainCategory)Mathf.Clamp(categoryIndex, 0, 7));
        }

        public static bool MatchesCategory(TrainFormationConfig f, TrainCategory cat)
        {
            if (f == null) return false;
            TrainCategory resolved = ResolveCategory(f);
            if (cat == resolved) return true;

            // Also include electric/diesel loco-hauled passenger/express/freight trains in their traction category
            if (cat == TrainCategory.ElectricLocomotives && f.powerTypeLabel.Contains("25kV") &&
                f.formationType != TrainFormationType.MEMU && f.formationType != TrainFormationType.VandeBharat)
                return true;

            if (cat == TrainCategory.DieselLocomotives && f.powerTypeLabel.Contains("Diesel") &&
                f.formationType != TrainFormationType.DEMU)
                return true;

            return false;
        }

        public static TrainCategory ResolveCategory(TrainFormationConfig f)
        {
            switch (f.formationType)
            {
                case TrainFormationType.MEMU: return TrainCategory.MEMU;
                case TrainFormationType.DEMU: return TrainCategory.DEMU;
                case TrainFormationType.VandeBharat: return TrainCategory.VandeBharat;
                case TrainFormationType.FreightTrain:
                case TrainFormationType.LocoFreightWagons:
                case TrainFormationType.DoubleLocoCoaches:
                    return TrainCategory.FreightTrains;
                case TrainFormationType.PassengerTrain:
                case TrainFormationType.ExpressTrain:
                case TrainFormationType.TopAndTail:
                case TrainFormationType.SingleLocoCoaches:
                    return TrainCategory.PassengerTrains;
                default:
                    return f.powerTypeLabel.Contains("Diesel") ? TrainCategory.DieselLocomotives : TrainCategory.ElectricLocomotives;
            }
        }

        public List<TrainCardData> GetAllTrainCards()
        {
            var cards = new List<TrainCardData>();
            if (availableFormations == null) return cards;
            foreach (var f in availableFormations)
            {
                if (f != null) cards.Add(BuildCardData(f));
            }
            return cards;
        }

        public static TrainCardData BuildCardData(TrainFormationConfig f)
        {
            float totalPower = 0f, totalWeight = 0f, totalTe = 0f;
            bool reqElec = false;
            bool allDedicated = true;

            if (f.vehicles != null)
            {
                foreach (var entry in f.vehicles)
                {
                    if (entry == null || entry.vehicleConfig == null) continue;
                    var vc = entry.vehicleConfig;
                    totalWeight += vc.massTons;
                    if (vc.role == VehicleRole.Locomotive || vc.role == VehicleRole.MotorCoach)
                    {
                        totalPower += vc.maxPowerKw;
                        totalTe += vc.maxTractiveEffortKn;
                        if (vc.requiresElectrification) reqElec = true;
                    }
                    if (!vc.hasDedicated3DModel) allDedicated = false;
                }
            }

            return new TrainCardData
            {
                trainId = f.trainId,
                trainName = f.formationName,
                category = ResolveCategory(f),
                trainType = f.formationType,
                powerType = f.powerTypeLabel,
                maxSpeedKmh = f.maxSpeedKmh,
                powerOutputKw = totalPower,
                totalWeightTons = totalWeight,
                tractiveEffortKn = totalTe,
                electrificationRequired = reqElec,
                coachCount = f.CoachCount,
                dedicated3DModelAvailable = allDedicated,
                difficulty = f.difficulty,
                previewModel = f.previewModel
            };
        }

        public void SelectFormation(int index)
        {
            if (_filteredFormations.Count == 0) return;
            SelectedIndex = Mathf.Clamp(index, 0, _filteredFormations.Count - 1);
            TrainFormationConfig cfg = SelectedFormation;
            if (cfg == null) return;

            TrainCardData card = BuildCardData(cfg);
            UpdateCardUI(card);
            SpawnPreview(card.previewModel);
            OnFormationSelected?.Invoke(card);
        }

        public void Next()
        {
            if (_filteredFormations.Count == 0) return;
            SelectFormation((SelectedIndex + 1) % _filteredFormations.Count);
        }

        public void Previous()
        {
            if (_filteredFormations.Count == 0) return;
            SelectFormation((SelectedIndex - 1 + _filteredFormations.Count) % _filteredFormations.Count);
        }

        public bool SelectFormationById(string trainId)
        {
            if (_filteredFormations.Count == 0 && availableFormations != null && availableFormations.Count > 0)
                SelectCategory(ActiveCategory);

            for (int i = 0; i < _filteredFormations.Count; i++)
            {
                if (_filteredFormations[i] != null && _filteredFormations[i].trainId == trainId)
                {
                    SelectFormation(i);
                    return true;
                }
            }
            return false;
        }

        public void SelectTrain() => ApplySelectedFormationToTrain();

        public void ApplySelectedFormationToTrain()
        {
            if (targetTrainController == null || SelectedFormation == null) return;
            targetTrainController.formationConfig = SelectedFormation;
            if (targetTrainController.formationController != null)
            {
                targetTrainController.formationController.BuildFromFormationConfig(SelectedFormation);
                if (targetTrainController.movementController != null)
                    targetTrainController.movementController.PlaceVehiclesOnSplineRoute(targetTrainController.couplingController.Vehicles);
            }
        }

        private void UpdateCardUI(TrainCardData card)
        {
            if (cardTrainNameText != null) cardTrainNameText.text = card.trainName;
            if (cardTrainTypeText != null) cardTrainTypeText.text = $"Category: {card.category} | {card.trainType}";
            if (cardPowerTypeText != null) cardPowerTypeText.text = $"{card.powerType} | OHE Req: {(card.electrificationRequired ? "Yes" : "No")}";
            if (cardMaxSpeedText != null) cardMaxSpeedText.text = $"Max Speed: {card.maxSpeedKmh:0} km/h";
            if (cardCoachCountText != null) cardCoachCountText.text = $"Vehicles: {card.coachCount} | 3D Model: {(card.dedicated3DModelAvailable ? "Dedicated" : "Shared Base")}";
            if (cardDifficultyText != null) cardDifficultyText.text = $"Difficulty: {card.difficulty}";
            if (cardSpecsText != null)
            {
                cardSpecsText.text = $"Power: {card.powerOutputKw:0} kW | Weight: {card.totalWeightTons:0.0} t | TE: {card.tractiveEffortKn:0} kN\n" +
                                     $"Speed: {card.maxSpeedKmh:0} km/h | Elec: {(card.electrificationRequired ? "25kV OHE" : "Self-Propelled Diesel")} | Vehicles: {card.coachCount}\n" +
                                     $"3D Assets: {(card.dedicated3DModelAvailable ? "Dedicated Models" : "Shared LHB Base Coach")}";
            }
        }

        private void SpawnPreview(GameObject previewPrefab)
        {
            ClearPreview();
            if (previewPrefab != null && previewStageAnchor != null)
            {
                _activePreviewInstance = Instantiate(previewPrefab, previewStageAnchor, false);
                _activePreviewInstance.name = "Preview_" + previewPrefab.name;
                _activePreviewInstance.transform.localPosition = Vector3.zero;
                _activePreviewInstance.transform.localRotation = Quaternion.identity;
            }
        }

        private void ClearPreview()
        {
            if (_activePreviewInstance != null)
            {
                if (Application.isPlaying) Destroy(_activePreviewInstance);
                else DestroyImmediate(_activePreviewInstance);
                _activePreviewInstance = null;
            }
        }
    }
}
