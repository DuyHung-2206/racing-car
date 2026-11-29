namespace NextSpeed.Core
{
    /// <summary>
    /// Common contract for core singleton managers initialized deterministically by GameBootstrapper.
    /// </summary>
    public interface ICoreSystem
    {
        bool IsInitialized { get; }
        void Initialize();
    }
}
