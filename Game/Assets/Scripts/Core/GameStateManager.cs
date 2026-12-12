using System;
using UnityEngine;

namespace IEEE.Noosphere.Core
{
    /// <summary>
    /// Central state machine controlling gameplay, UI focus, cursor lock, and transitions.
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        public GameState CurrentState { get; private set; } = GameState.Attract;
        public GameState PreviousState { get; private set; } = GameState.Attract;

        public event Action<GameState, GameState> OnStateChanged;

        public void SetState(GameState newState, bool force = false)
        {
            if (!force && CurrentState == newState) return;
            PreviousState = CurrentState;
            CurrentState = newState;

            bool freePlay = CurrentState == GameState.Exploring;
            Cursor.visible = !freePlay;
            Cursor.lockState = freePlay ? CursorLockMode.Locked : CursorLockMode.None;

            OnStateChanged?.Invoke(PreviousState, CurrentState);
        }

        public bool IsPlayerControlActive => CurrentState == GameState.Exploring;
    }
}
