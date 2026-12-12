using UnityEngine;

namespace IEEE.Noosphere.Player
{
    /// <summary>
    /// Smooth third-person orbit camera with obstacle collision avoidance,
    /// optional first-person mode, and smooth focus transitions for quizzes and cinematics.
    /// </summary>
    public class CameraManager : MonoBehaviour
    {
        [Header("Orbit Settings")]
        [SerializeField] private float thirdPersonDistance = 5.4f;
        [SerializeField] private float minZoomDistance = 3.0f;
        [SerializeField] private float maxZoomDistance = 9.5f;
        [SerializeField] private float minCollisionDistance = 1.4f;
        [SerializeField] private float heightOffset = 1.65f;
        private float pitchMin = -30f; // not serialized: old scenes stored -18
        [SerializeField] private float pitchMax = 55f;
        [SerializeField] private float followSmooth = 16f;
        [SerializeField] private LayerMask collisionMask = ~(1 << 2); // exclude Ignore Raycast

        private const float DefaultPitch = 4f; // shallow so the Knowledge Core globe is in frame without looking up

        public float CurrentYaw { get; private set; }
        public float CurrentPitch { get; private set; } = DefaultPitch;
        public bool IsFirstPerson { get; private set; }

        private Transform _target;
        private InputManager _input;
        private PlayerController _player;

        private bool _isFocused;
        private Vector3 _focusPosition;
        private Quaternion _focusRotation;
        private float _desiredZoomDistance;
        private float _currentDistance;
        private bool _orbitEnabled = true;

        public void Bind(Transform target, InputManager input, PlayerController player)
        {
            _target = target;
            _input = input;
            _player = player;
            _desiredZoomDistance = thirdPersonDistance;
            _currentDistance = thirdPersonDistance;
            if (_target != null) CurrentYaw = _target.eulerAngles.y;
        }

        public void SetOrbitEnabled(bool enabled)
        {
            _orbitEnabled = enabled;
        }

        public void ToggleFirstPerson()
        {
            IsFirstPerson = !IsFirstPerson;
            _player?.SetFirstPersonVisuals(IsFirstPerson);
        }

        public void SetFirstPerson(bool firstPerson)
        {
            IsFirstPerson = firstPerson;
            _player?.SetFirstPersonVisuals(IsFirstPerson);
        }

        public void FocusOn(Vector3 camPosition, Vector3 lookAtPosition)
        {
            _isFocused = true;
            _focusPosition = camPosition;
            Vector3 dir = lookAtPosition - camPosition;
            if (dir.sqrMagnitude > 0.001f)
                _focusRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        public void ClearFocus()
        {
            _isFocused = false;
        }

        public void SnapBehindTarget()
        {
            _isFocused = false;
            if (_target == null) return;
            CurrentYaw = _target.eulerAngles.y;
            CurrentPitch = DefaultPitch;
            _desiredZoomDistance = thirdPersonDistance;
            _currentDistance = thirdPersonDistance;
            UpdateThirdPersonImmediate();
        }

        private void LateUpdate()
        {
            if (_isFocused)
            {
                float t = 1f - Mathf.Exp(-6.5f * Time.unscaledDeltaTime);
                transform.position = Vector3.Lerp(transform.position, _focusPosition, t);
                transform.rotation = Quaternion.Slerp(transform.rotation, _focusRotation, t);
                return;
            }

            if (_target == null) return;

            if (_orbitEnabled && _input != null)
            {
                Vector2 look = _input.LookInput;
                CurrentYaw += look.x;
                CurrentPitch = Mathf.Clamp(CurrentPitch - look.y, pitchMin, pitchMax);

                if (Mathf.Abs(_input.ZoomInput) > 0.01f)
                    _desiredZoomDistance = Mathf.Clamp(_desiredZoomDistance - _input.ZoomInput * 0.7f, minZoomDistance, maxZoomDistance);
            }

            if (IsFirstPerson)
            {
                Vector3 eyePos = _target.position + Vector3.up * 1.62f + _target.forward * 0.14f;
                Quaternion eyeRot = Quaternion.Euler(CurrentPitch, CurrentYaw, 0f);
                transform.position = eyePos;
                transform.rotation = eyeRot;
                return;
            }

            UpdateThirdPersonSmooth();
        }

        private void UpdateThirdPersonSmooth()
        {
            Vector3 pivot = _target.position + Vector3.up * heightOffset;
            Quaternion orbitRot = Quaternion.Euler(CurrentPitch, CurrentYaw, 0f);
            Vector3 desiredDir = orbitRot * -Vector3.forward;

            float targetDist = _desiredZoomDistance;
            var hits = Physics.SphereCastAll(pivot, 0.25f, desiredDir, _desiredZoomDistance, collisionMask, QueryTriggerInteraction.Ignore);
            float closestValid = _desiredZoomDistance;
            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.transform.IsChildOf(_target) || hit.transform == _target) continue;
                if (hit.distance < closestValid)
                    closestValid = hit.distance;
            }
            if (closestValid < _desiredZoomDistance)
                targetDist = Mathf.Clamp(closestValid - 0.18f, minCollisionDistance, _desiredZoomDistance);

            float lerpSpeed = targetDist < _currentDistance ? 20f : 7f;
            _currentDistance = Mathf.Lerp(_currentDistance, targetDist, 1f - Mathf.Exp(-lerpSpeed * Time.deltaTime));
            Vector3 desiredPos = pivot + desiredDir * _currentDistance;
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-followSmooth * Time.deltaTime));
            transform.LookAt(pivot + Vector3.up * 0.32f);
        }

        private void UpdateThirdPersonImmediate()
        {
            Vector3 pivot = _target.position + Vector3.up * heightOffset;
            Quaternion orbitRot = Quaternion.Euler(CurrentPitch, CurrentYaw, 0f);
            transform.position = pivot + (orbitRot * -Vector3.forward) * _desiredZoomDistance;
            transform.LookAt(pivot + Vector3.up * 0.32f);
        }
    }
}
