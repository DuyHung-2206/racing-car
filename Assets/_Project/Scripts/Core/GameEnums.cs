namespace NextSpeed.Core
{
    public enum RaceModeType
    {
        QuickRace = 0,
        Career = 1,
        TimeTrial = 2,
        Elimination = 3
    }

    public enum AIDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2
    }

    public enum VehicleClass
    {
        ClassC = 0,
        ClassB = 1,
        ClassA = 2,
        ClassS = 3
    }

    public enum NitroTier
    {
        None = 0,
        Normal = 1,
        Perfect = 2,
        Shockwave = 3
    }

    public enum RampType
    {
        Flat = 0,
        BarrelRoll = 1
    }

    public enum LandingQuality
    {
        Clean = 0,
        Hard = 1,
        Wreck = 2
    }

    public enum StuntType
    {
        RampJump = 0,
        BarrelRoll = 1,
        Spin360 = 2,
        NearMiss = 3,
        Knockdown = 4
    }

    public enum UpgradeStatType
    {
        TopSpeed = 0,
        Acceleration = 1,
        Handling = 2,
        Nitro = 3
    }
}
