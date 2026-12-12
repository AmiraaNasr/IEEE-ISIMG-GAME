using System;
using UnityEngine;

namespace IEEE.Noosphere.Core
{
    /// <summary>
    /// Monitors exhibition idle time and cleanly resets visitor session back to Attract Screen
    /// without erasing saved settings or configuration.
    /// </summary>
    public class ExhibitionModeManager : MonoBehaviour
    {
        private float _idleTimer;
        private ExhibitionConfig _config = new ExhibitionConfig();
        private GameStateManager _stateManager;

        public event Action OnInactivityResetTriggered;

        public void Initialize(ExhibitionConfig config, GameStateManager stateManager)
        {
            if (config != null) _config = config;
            _stateManager = stateManager;
            _idleTimer = 0f;
        }

        public void RegisterActivity()
        {
            _idleTimer = 0f;
        }

        private void Update()
        {
            if (_config == null || !_config.enableAutoInactivityReset || _stateManager == null) return;
            if (_stateManager.CurrentState == GameState.Attract)
            {
                _idleTimer = 0f;
                return;
            }

            _idleTimer += Time.unscaledDeltaTime;
            if (_idleTimer >= Mathf.Max(15f, _config.inactivityTimeoutSeconds))
            {
                _idleTimer = 0f;
                OnInactivityResetTriggered?.Invoke();
            }
        }

        public float RemainingSeconds => Mathf.Max(0f, (_config?.inactivityTimeoutSeconds ?? 120f) - _idleTimer);
    }
}
