using System;
using UnityEngine;

namespace IEEE.Noosphere.World
{
    /// <summary>Fires when the player steps onto a community island.</summary>
    public class IslandZone : MonoBehaviour
    {
        public string communityId;
        public static event Action<string> OnPlayerEntered;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) OnPlayerEntered?.Invoke(communityId);
        }
    }
}
