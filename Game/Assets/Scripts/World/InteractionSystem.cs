using System;
using System.Collections.Generic;
using UnityEngine;

namespace IEEE.Noosphere.World
{
    public interface IInteractable
    {
        string GetPromptVerb();
        string GetTargetTitle();
        Transform GetTransform();
        bool CanInteract();
        void Interact();
    }

    /// <summary>
    /// Detects nearby interactive stations and notifies the UI prompt system.
    /// </summary>
    public class InteractionSystem : MonoBehaviour
    {
        [SerializeField] private float interactionRadius = 4.2f;

        private readonly List<IInteractable> _registered = new List<IInteractable>();
        public IInteractable CurrentTarget { get; private set; }

        public event Action<IInteractable> OnTargetChanged;

        public void Register(IInteractable item)
        {
            if (item != null && !_registered.Contains(item))
                _registered.Add(item);
        }

        public void Unregister(IInteractable item)
        {
            _registered.Remove(item);
            if (CurrentTarget == item)
            {
                CurrentTarget = null;
                OnTargetChanged?.Invoke(null);
            }
        }

        public void UpdateDetection(Vector3 playerPos, bool canInteractNow)
        {
            IInteractable best = null;
            if (canInteractNow)
            {
                float bestDistSq = interactionRadius * interactionRadius;
                for (int i = _registered.Count - 1; i >= 0; i--)
                {
                    var item = _registered[i];
                    if (item == null || item.GetTransform() == null)
                    {
                        _registered.RemoveAt(i);
                        continue;
                    }
                    if (!item.CanInteract()) continue;
                    float dSq = (item.GetTransform().position - playerPos).sqrMagnitude;
                    if (dSq <= bestDistSq)
                    {
                        bestDistSq = dSq;
                        best = item;
                    }
                }
            }

            if (best != CurrentTarget)
            {
                CurrentTarget = best;
                OnTargetChanged?.Invoke(CurrentTarget);
            }
        }

        public bool TryInteract()
        {
            if (CurrentTarget == null || !CurrentTarget.CanInteract()) return false;
            CurrentTarget.Interact();
            return true;
        }
    }
}
