using UnityEngine;

namespace IEEE.Noosphere.World
{
    /// <summary>Slow motion for the cosmos decor: spin, tumble, orbit, bob, face-the-camera.</summary>
    public class CosmicMotion : MonoBehaviour
    {
        public float spinDegPerSec;          // about the object's own up axis
        public Vector3 tumbleDegPerSec;      // asteroids
        public Transform orbitAround;        // moons
        public float orbitRadius = 1.5f, orbitSpeedDeg = 40f, orbitHeight, orbitPhaseDeg;
        public float bobAmplitude, bobSpeed = 0.6f;
        public bool faceCamera;

        private Vector3 _basePos;
        private float _phase;
        private Camera _cam;

        private void Start()
        {
            _basePos = transform.position;
            _phase = Random.value * 20f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (spinDegPerSec != 0f) transform.Rotate(Vector3.up, spinDegPerSec * dt, Space.Self);
            if (tumbleDegPerSec != Vector3.zero) transform.Rotate(tumbleDegPerSec * dt, Space.Self);

            if (orbitAround != null)
            {
                float a = (orbitPhaseDeg + Time.time * orbitSpeedDeg) * Mathf.Deg2Rad;
                transform.position = orbitAround.position + new Vector3(Mathf.Cos(a) * orbitRadius, orbitHeight, Mathf.Sin(a) * orbitRadius);
            }
            else if (bobAmplitude != 0f)
            {
                transform.position = _basePos + Vector3.up * (Mathf.Sin((Time.time + _phase) * bobSpeed) * bobAmplitude);
            }
        }

        private void LateUpdate()
        {
            if (!faceCamera) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam != null) transform.rotation = _cam.transform.rotation;
        }
    }
}
