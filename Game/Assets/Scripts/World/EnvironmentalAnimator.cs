using UnityEngine;

namespace IEEE.Noosphere.World
{
    public enum MotionMode
    {
        RotateY,
        RotateZ,
        HoverY,
        OscillateY,
        ConveyorSlideX
    }

    /// <summary>
    /// Lightweight procedural animator for landmark details (robot arms, wind turbines,
    /// floating neural nodes, conveyor items, and holo beacons).
    /// </summary>
    public class EnvironmentalAnimator : MonoBehaviour
    {
        public MotionMode mode = MotionMode.RotateY;
        public float speed = 25f;
        public float amplitude = 0.35f;
        public float phaseOffset = 0f;

        private Vector3 _startLocalPos;
        private Quaternion _startLocalRot;

        private void Awake()
        {
            _startLocalPos = transform.localPosition;
            _startLocalRot = transform.localRotation;
        }

        private void Update()
        {
            float t = Time.time + phaseOffset;
            switch (mode)
            {
                case MotionMode.RotateY:
                    transform.Rotate(Vector3.up, speed * Time.deltaTime, Space.Self);
                    break;
                case MotionMode.RotateZ:
                    transform.Rotate(Vector3.forward, speed * Time.deltaTime, Space.Self);
                    break;
                case MotionMode.HoverY:
                    transform.localPosition = _startLocalPos + Vector3.up * (Mathf.Sin(t * speed) * amplitude);
                    break;
                case MotionMode.OscillateY:
                    float angle = Mathf.Sin(t * speed) * amplitude;
                    transform.localRotation = _startLocalRot * Quaternion.Euler(0f, angle, 0f);
                    break;
                case MotionMode.ConveyorSlideX:
                    float slide = Mathf.Repeat(t * speed, amplitude * 2f) - amplitude;
                    transform.localPosition = _startLocalPos + new Vector3(slide, 0f, 0f);
                    break;
            }
        }
    }
}
