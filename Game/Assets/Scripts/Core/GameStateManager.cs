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

            ApplyCursorState(false);

            OnStateChanged?.Invoke(PreviousState, CurrentState);
        }

        private void ApplyCursorState(bool forceRelock)
        {
            bool freePlay = CurrentState == GameState.Exploring;
            Cursor.visible = !freePlay;
            if (freePlay && forceRelock) Cursor.lockState = CursorLockMode.None; // toggle forces OS re-lock
            Cursor.lockState = freePlay ? CursorLockMode.Locked : CursorLockMode.None;
        }

        // Alt-tab, OS popups or focus loss drop the cursor lock and mouse look dies silently. Re-assert it.
        private void Update()
        {
            if (CurrentState == GameState.Exploring && Cursor.lockState != CursorLockMode.Locked)
                ApplyCursorState(false);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) ApplyCursorState(true);
        }

        public bool IsPlayerControlActive => CurrentState == GameState.Exploring;
    }
}
