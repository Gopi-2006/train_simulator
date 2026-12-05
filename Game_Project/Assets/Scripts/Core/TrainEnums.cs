namespace IndianRailSim.Core
{
    public enum TrainFormationType
    {
        SingleLocoCoaches,
        DoubleLocoCoaches,
        LocoFreightWagons,
        EMU,
        MEMU,
        DEMU,
        IntegratedTrainset,
        VandeBharat,
        TopAndTail,
        PassengerTrain,
        ExpressTrain,
        FreightTrain
    }

    public enum VehicleRole
    {
        Locomotive,
        DrivingTrailer,
        PassengerCoach,
        MotorCoach,
        TrailerCoach,
        FreightWagon
    }

    public enum CoachVariantType
    {
        None = 0,
        LHB_AC,
        LHB_Sleeper,
        LHB_General,
        LHB_Pantry,
        LHB_LuggageParcel,
        ICF_Passenger,
        Freight_Wagon,
        MEMU_Motor,
        MEMU_Trailer,
        DEMU_PowerCar,
        VandeBharat_Driving,
        VandeBharat_Intermediate
    }

    public enum TractionType
    {
        Electric25kV,
        DieselElectric,
        EMU_25kV,
        MEMU_25kV,
        DEMU_Diesel
    }

    public enum TrainDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    public enum ReverserState
    {
        Reverse = -1,
        Neutral = 0,
        Forward = 1
    }

    public enum CameraViewMode
    {
        DriverCabin = 0,
        LocomotiveFront = 1,
        LocomotiveRear = 2,
        ExteriorSide = 3,
        FrontChase = 4,
        RearChase = 5,
        Free = 6
    }
}
