using System;
using UnityEngine;

namespace NextSpeed.Core
{
    /// <summary>
    /// Tracks high-level application state and notifies listeners on transitions.
    /// Contains zero gameplay-specific logic.
    /// </summary>
    public sealed class GameManager : MonoBehaviour, ICoreSystem
    {
        private const string LogCategory = "GameManager";

        public static GameManager Instance { get; private set; }

        public bool IsInitialized { get; private set; }
        public GameState CurrentState { get; private set; } = GameState.Initializing;
        public GameState PreviousState { get; private set; } = GameState.Initializing;

        public event Action<GameState, GameState> OnGameStateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            if (Instance != null && Instance != this)
            {
                return;
            }

            Instance = this;
            PreviousState = GameState.Initializing;
            CurrentState = GameState.Initializing;
            IsInitialized = true;
            DebugLogger.Log(LogCategory, $"Initialized in state {CurrentState}.", this);
        }

        public void SetState(GameState newState)
        {
            if (CurrentState == newState)
            {
                return;
            }

            PreviousState = CurrentState;
            CurrentState = newState;
            DebugLogger.Log(LogCategory, $"State transition: {PreviousState} -> {CurrentState}", this);
            OnGameStateChanged?.Invoke(PreviousState, CurrentState);
        }
    }
}
