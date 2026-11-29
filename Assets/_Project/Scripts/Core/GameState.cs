namespace NextSpeed.Core
{
    /// <summary>
    /// High-level application and race lifecycle states for NEXT SPEED.
    /// </summary>
    public enum GameState
    {
        Initializing = 0,
        MainMenu = 1,
        Loading = 2,
        Garage = 3,
        Countdown = 4,
        Racing = 5,
        Paused = 6,
        Results = 7
    }
}
