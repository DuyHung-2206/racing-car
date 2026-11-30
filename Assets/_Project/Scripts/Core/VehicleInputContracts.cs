namespace NextSpeed.Core
{
    /// <summary>
    /// Complete per-tick driving input frame shared by both Player and AI drivers.
    /// </summary>
    public struct VehicleDriveInput
    {
        public float Throttle;
        public float Brake;
        public float Steer;
        public bool DriftHeld;
        public bool DriftPressed;
        public bool NitroPressed;
        public bool NitroDoubleTap;
        public bool Spin360DoubleTap;
    }

    /// <summary>
    /// Common input abstraction allowing PlayerInput and AIVehicleDriver to drive identical VehiclePhysics.
    /// </summary>
    public interface IVehicleInputSource
    {
        VehicleDriveInput DriveInput { get; }
        void SetInputEnabled(bool enabled);
    }

    /// <summary>
    /// Allows Layer-1 Track RampTriggers to launch vehicles without Track depending on Vehicle assembly.
    /// </summary>
    public interface IRampLaunchable
    {
        void LaunchFromRamp(RampType rampType, float forwardBoostMs, float upwardSpeedMs, int rollDirection);
    }

    /// <summary>
    /// Allows Track NitroPickup bottles to recharge vehicle Nitro without Track depending on Vehicle assembly.
    /// </summary>
    public interface INitroReceiver
    {
        void ReceiveNitroPickup(float amount, bool isGold);
    }
}
