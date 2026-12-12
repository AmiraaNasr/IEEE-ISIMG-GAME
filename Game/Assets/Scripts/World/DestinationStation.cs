using System;
using UnityEngine;
using IEEE.Noosphere.Core;

namespace IEEE.Noosphere.World
{
    public enum StationKind
    {
        CommunityQuiz,
        WelcomePavilionQuiz,
        CoreTerminal
    }

    /// <summary>
    /// Interactive station in the 3D world (6 Community Quiz Stations, Welcome Pavilion, or Core Terminal).
    /// Handles proximity discovery, beacon color updates, and camera focus target.
    /// </summary>
    public class DestinationStation : MonoBehaviour, IInteractable
    {
        public string stationId;
        public StationKind kind = StationKind.CommunityQuiz;
        public string promptVerb = "Explore & Start Quiz";
        public string displayTitle;
        public Transform cameraFocusPoint;
        public Transform lookAtPoint;
        public Renderer beaconRenderer;
        public Light beaconLight;

        private bool _isCompleted;
        private Color _inactiveColor = new Color(0.15f, 0.45f, 0.85f);
        private Color _activeColor = new Color(0f, 0.92f, 1f);

        public event Action<DestinationStation> OnStationInteracted;
        public event Action<string> OnZoneEntered;

        public void ConfigureColors(Color accent)
        {
            _activeColor = accent;
            _inactiveColor = Color.Lerp(accent, new Color(0.12f, 0.22f, 0.42f), 0.55f);
            RefreshVisuals();
        }

        public void SetCompleted(bool completed)
        {
            _isCompleted = completed;
            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            Color target = _isCompleted ? _activeColor : _inactiveColor;
            float emission = _isCompleted ? 3.2f : 1.0f;
            if (beaconRenderer != null && beaconRenderer.material != null)
            {
                beaconRenderer.material.SetColor("_BaseColor", target);
                if (beaconRenderer.material.HasProperty("_EmissionColor"))
                    beaconRenderer.material.SetColor("_EmissionColor", target * emission);
            }
            if (beaconLight != null)
            {
                beaconLight.color = target;
                beaconLight.intensity = _isCompleted ? 4.5f : 1.8f;
            }
        }

        public string GetPromptVerb() => promptVerb;
        public string GetTargetTitle() => displayTitle;
        public Transform GetTransform() => transform;
        public bool CanInteract() => true;

        public void Interact()
        {
            OnStationInteracted?.Invoke(this);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                OnZoneEntered?.Invoke(stationId);
            }
        }
    }
}
