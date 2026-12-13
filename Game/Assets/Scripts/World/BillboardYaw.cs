using UnityEngine;

namespace IEEE.Noosphere.World
{
    /// <summary>
    /// Turns a world sign about the vertical axis to face the camera, so text is never seen mirrored
    /// whichever side of an island the player stands on.
    /// </summary>
    public class BillboardYaw : MonoBehaviour
    {
        private Camera _cam;

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 away = transform.position - _cam.transform.position;
            away.y = 0f;
            // Text reads correctly when its +Z points away from the viewer
            if (away.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }
}
