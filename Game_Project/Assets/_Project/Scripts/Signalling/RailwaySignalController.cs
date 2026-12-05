using UnityEngine;
using IndianRailSim.Track;
using IndianRailSim.Train;

namespace IndianRailSim.Signalling
{
    public enum SignalAspectType
    {
        TwoAspect = 2,
        ThreeAspect = 3,
        FourAspect = 4
    }

    public enum SignalAspect
    {
        Red = 0,          // Stop
        Yellow = 1,       // Caution (next block occupied)
        DoubleYellow = 2, // Attention (2nd block ahead occupied)
        Green = 3         // Proceed
    }

    /// <summary>
    /// Modular Indian Railway colour-light signal (2, 3, or 4 aspect) connected to TrackSpline,
    /// RailwayBlockSection occupancy, and optional TrackJunction alignment.
    /// </summary>
    public class RailwaySignalController : MonoBehaviour
    {
        [Header("Identification & Type")]
        public string signalId = "S-01";
        public SignalAspectType aspectType = SignalAspectType.ThreeAspect;

        [Header("Track & Block Links")]
        public TrackSpline owningSpline;
        public float splineDistanceMeters;
        public RailwayBlockSection protectedBlock;
        public RailwayBlockSection nextBlock;
        public RailwayBlockSection farBlock;
        public TrackJunction junctionLink;
        public TurnoutDirection requiredJunctionRoute = TurnoutDirection.Main;

        [Header("Lamp Renderers")]
        public Renderer redLamp;
        public Renderer yellowLampTop;
        public Renderer yellowLampBottom;
        public Renderer greenLamp;

        [Header("Lamp Materials")]
        public Material offMaterial;
        public Material redOnMaterial;
        public Material yellowOnMaterial;
        public Material greenOnMaterial;

        public SignalAspect CurrentAspect { get; private set; } = SignalAspect.Red;

        private void Start()
        {
            EvaluateSignal();
        }

        public SignalAspect EvaluateSignal()
        {
            SignalAspect computed;

            bool junctionBlocked = junctionLink != null && junctionLink.activeRoute != requiredJunctionRoute;
            bool blockOccupied = protectedBlock != null && (protectedBlock.IsOccupied || !protectedBlock.IsJunctionAligned());

            if (junctionBlocked || blockOccupied || protectedBlock == null)
            {
                computed = SignalAspect.Red;
            }
            else if (aspectType != SignalAspectType.TwoAspect && nextBlock != null && nextBlock.IsOccupied)
            {
                computed = SignalAspect.Yellow;
            }
            else if (aspectType == SignalAspectType.FourAspect && farBlock != null && farBlock.IsOccupied)
            {
                computed = SignalAspect.DoubleYellow;
            }
            else
            {
                computed = SignalAspect.Green;
            }

            SetAspect(computed);
            return computed;
        }

        public bool CanProceed(TrainController requester)
        {
            EvaluateSignal();
            if (CurrentAspect == SignalAspect.Red) return false;
            return protectedBlock == null || protectedBlock.CanTrainEnter(requester);
        }

        public void SetAspect(SignalAspect aspect)
        {
            CurrentAspect = aspect;
            ApplyLampVisuals();
        }

        public void ApplyLampVisuals()
        {
            SetLamp(redLamp, CurrentAspect == SignalAspect.Red ? redOnMaterial : offMaterial);
            SetLamp(greenLamp, CurrentAspect == SignalAspect.Green ? greenOnMaterial : offMaterial);

            bool topY = CurrentAspect == SignalAspect.Yellow || CurrentAspect == SignalAspect.DoubleYellow;
            bool botY = CurrentAspect == SignalAspect.DoubleYellow;
            SetLamp(yellowLampTop, topY ? yellowOnMaterial : offMaterial);
            SetLamp(yellowLampBottom, botY ? yellowOnMaterial : offMaterial);
        }

        private static void SetLamp(Renderer r, Material m)
        {
            if (r != null && m != null)
                r.sharedMaterial = m;
        }
    }
}
