using UnityEngine;
using IEEE.Noosphere.Audio;

namespace IEEE.Noosphere.Player
{
    /// <summary>
    /// Smooth third-person character controller with procedural walk/sprint/idle/interact animation,
    /// camera-relative turning, gravity, and world-bounds safety recovery.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 6.2f;
        [SerializeField] private float sprintSpeed = 10.2f;
        [SerializeField] private float acceleration = 15f;
        [SerializeField] private float deceleration = 18f;
        [SerializeField] private float turnSmoothSpeed = 13f;
        [SerializeField] private float gravity = -26f;
        // Not serialized: existing scenes would keep 0. 1.15 m clears the 0.55 m planter curbs with margin.
        private const float JumpHeight = 1.15f;
        private const float CoyoteTime = 0.12f;

        [Header("Safety Respawn")]
        [SerializeField] private float fallThresholdY = -12f;
        [SerializeField] private Vector3 safeSpawnPosition = new Vector3(0f, 0.05f, -15.8f); // fall-recovery spot, open plaza south of the pavilion
        [SerializeField] private LayerMask groundMask = ~0;

        private CharacterController _cc;
        private InputManager _input;
        private CameraManager _cameraManager;
        private AudioManager _audioManager;

        private float _currentSpeed;
        private float _verticalVelocity;
        private float _animCycle;
        private float _interactPulse;
        private float _stepTimer;
        private bool _canMove = true;
        private bool _wasGrounded;
        private float _stepSmoothOffset; // visual-only offset that eases out CharacterController step pops
        private float _avatarBaseLocalY;
        private float _lastGroundedTime;
        private bool _airborne;

        // Procedural avatar parts from ExplorerAvatar.fbx
        private Transform _avatarRoot;
        private Transform _torso;
        private Transform _head;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftForearm;
        private Transform _rightForearm;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private Transform _leftShin;
        private Transform _rightShin;
        private Renderer[] _headRenderers;

        public void Bind(InputManager input, CameraManager cameraManager, AudioManager audioManager)
        {
            _input = input;
            _cameraManager = cameraManager;
            _audioManager = audioManager;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            ConfigureCharacterController();
            CacheAvatarParts();
        }

        public void ConfigureCharacterController()
        {
            if (_cc == null) _cc = GetComponent<CharacterController>();
            if (_cc == null) return;
            _cc.skinWidth = 0.02f;
            _cc.height = 1.80f;
            _cc.radius = 0.34f;
            _cc.center = new Vector3(0f, 0.90f, 0f);
            _cc.stepOffset = 0.45f;
            _cc.slopeLimit = 50f;
            _cc.minMoveDistance = 0f;
            _avatarBaseLocalY = -_cc.skinWidth;
        }

        public void CacheAvatarParts()
        {
            _avatarRoot = transform.Find("ExplorerAvatar");
            if (_avatarRoot == null && transform.childCount > 0) _avatarRoot = transform.GetChild(0);
            if (_avatarRoot == null) return;

            _torso = FindDeep(_avatarRoot, "Torso");
            _head = FindDeep(_avatarRoot, "Head");
            _leftArm = FindDeep(_avatarRoot, "LeftArm_Pivot");
            _rightArm = FindDeep(_avatarRoot, "RightArm_Pivot");
            _leftForearm = FindDeep(_avatarRoot, "LeftForearm_Pivot");
            _rightForearm = FindDeep(_avatarRoot, "RightForearm_Pivot");
            _leftLeg = FindDeep(_avatarRoot, "LeftLeg_Pivot");
            _rightLeg = FindDeep(_avatarRoot, "RightLeg_Pivot");
            _leftShin = FindDeep(_avatarRoot, "LeftShin_Pivot");
            _rightShin = FindDeep(_avatarRoot, "RightShin_Pivot");
            if (_head != null) _headRenderers = _head.GetComponentsInChildren<Renderer>(true);
            _avatarRoot.localPosition = new Vector3(0f, _avatarBaseLocalY, 0f);
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent == null) return null;
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }
            return null;
        }

        public void SetControlEnabled(bool enabled)
        {
            _canMove = enabled;
            if (!enabled) _currentSpeed = 0f;
        }

        public void SetFirstPersonVisuals(bool isFirstPerson)
        {
            if (_headRenderers == null) return;
            foreach (var r in _headRenderers)
            {
                if (r != null) r.enabled = !isFirstPerson;
            }
        }

        public void TriggerInteractAnimation()
        {
            _interactPulse = 0.45f;
        }

        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            ConfigureCharacterController();
            if (_cc != null) _cc.enabled = false;
            Vector3 groundedPos = SnapPositionToGround(position);
            transform.SetPositionAndRotation(groundedPos, rotation);
            _verticalVelocity = -2f;
            _currentSpeed = 0f;
            _stepSmoothOffset = 0f;
            _wasGrounded = true;
            if (_cc != null) _cc.enabled = true;
        }

        private Vector3 SnapPositionToGround(Vector3 pos)
        {
            Vector3 origin = pos + Vector3.up * 2.0f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 6.0f, groundMask, QueryTriggerInteraction.Ignore))
            {
                float skin = _cc != null ? _cc.skinWidth : 0.02f;
                return new Vector3(pos.x, hit.point.y + skin, pos.z);
            }
            return pos;
        }

        private void Update()
        {
            HandleMovement();
            AnimateAvatar();
            CheckSafetyBounds();
        }

        private void HandleMovement()
        {
            if (_cc == null || !_cc.enabled) return;

            Vector2 move = _canMove && _input != null ? _input.MoveInput : Vector2.zero;
            bool sprint = _canMove && _input != null && _input.IsSprinting;

            float mag = Mathf.Clamp01(move.magnitude);
            float targetSpeed = mag > 0.02f ? (sprint ? sprintSpeed : walkSpeed) * mag : 0f;
            float rate = targetSpeed > _currentSpeed ? acceleration : deceleration;
            _currentSpeed = Mathf.Lerp(_currentSpeed, targetSpeed, 1f - Mathf.Exp(-rate * Time.deltaTime));

            Vector3 moveDir = Vector3.zero;
            if (mag > 0.02f)
            {
                float camYaw = _cameraManager != null ? _cameraManager.CurrentYaw : transform.eulerAngles.y;
                Vector3 inputDir = new Vector3(move.x, 0f, move.y).normalized;
                float targetAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + camYaw;
                Quaternion targetRot = Quaternion.Euler(0f, targetAngle, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSmoothSpeed * Time.deltaTime));
                moveDir = targetRot * Vector3.forward;
            }
            else if (_currentSpeed > 0.05f)
            {
                moveDir = transform.forward;
            }

            // Ground stickiness for slopes and staircases
            bool nearGround = _cc.isGrounded || (_wasGrounded && _verticalVelocity <= 0f && CheckGroundWithin(_cc.stepOffset + 0.12f));
            if (nearGround) _lastGroundedTime = Time.time;

            bool jumpPressed = _canMove && _input != null && _input.ConsumeJump();
            if (jumpPressed && Time.time - _lastGroundedTime <= CoyoteTime && _verticalVelocity <= 0.01f)
            {
                // v = sqrt(2 g h) reaches exactly JumpHeight
                _verticalVelocity = Mathf.Sqrt(2f * JumpHeight * -gravity);
                _lastGroundedTime = -10f;
                _wasGrounded = false;
            }
            else if (nearGround && _verticalVelocity < 0f)
                _verticalVelocity = -4.0f;
            else
                _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDir * _currentSpeed + Vector3.up * _verticalVelocity;
            float yBefore = transform.position.y;
            bool groundedBefore = _wasGrounded;
            var flags = _cc.Move(velocity * Time.deltaTime);
            _wasGrounded = _cc.isGrounded;
            // Head bump: stop rising instead of sliding along the ceiling
            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f) _verticalVelocity = 0f;
            _airborne = !_wasGrounded && !CheckGroundWithin(0.15f);

            // Grounded height jumps (curbs, dais steps) snap the capsule instantly; ease the avatar instead.
            float dy = transform.position.y - yBefore;
            if (groundedBefore && _wasGrounded && Mathf.Abs(dy) > 0.04f && Mathf.Abs(dy) <= _cc.stepOffset + 0.05f)
                _stepSmoothOffset = Mathf.Clamp(_stepSmoothOffset - dy, -0.6f, 0.6f);
            _stepSmoothOffset = Mathf.Lerp(_stepSmoothOffset, 0f, 1f - Mathf.Exp(-14f * Time.deltaTime));

            // Subtle footsteps
            if (_cc.isGrounded && _currentSpeed > 1.2f)
            {
                _stepTimer -= Time.deltaTime * (_currentSpeed / walkSpeed);
                if (_stepTimer <= 0f)
                {
                    _stepTimer = 0.42f;
                    _audioManager?.PlayFootstep();
                }
            }
        }

        private bool CheckGroundWithin(float distance)
        {
            Vector3 origin = transform.position + Vector3.up * 0.25f;
            return Physics.SphereCast(origin, _cc.radius * 0.8f, Vector3.down, out _, distance + 0.25f, groundMask, QueryTriggerInteraction.Ignore);
        }

        private void AnimateAvatar()
        {
            if (_avatarRoot == null) return;

            float normSpeed = Mathf.Clamp01(_currentSpeed / walkSpeed);
            if (normSpeed > 0.06f)
            {
                _animCycle += Time.deltaTime * (7.8f + normSpeed * 4.2f);
                float swing = Mathf.Sin(_animCycle) * 34f * normSpeed;
                float kneeBend = Mathf.Max(0f, -Mathf.Sin(_animCycle)) * 28f * normSpeed;
                float oppKneeBend = Mathf.Max(0f, Mathf.Sin(_animCycle)) * 28f * normSpeed;
                float bob = Mathf.Abs(Mathf.Sin(_animCycle)) * 0.032f * normSpeed;

                if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
                if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                if (_leftShin != null) _leftShin.localRotation = Quaternion.Euler(kneeBend, 0f, 0f);
                if (_rightShin != null) _rightShin.localRotation = Quaternion.Euler(oppKneeBend, 0f, 0f);
                if (_leftArm != null) _leftArm.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 4f);
                if (_rightArm != null) _rightArm.localRotation = Quaternion.Euler(swing * 0.7f, 0f, -4f);
                if (_leftForearm != null) _leftForearm.localRotation = Quaternion.Euler(-16f * normSpeed, 0f, 0f);
                if (_rightForearm != null) _rightForearm.localRotation = Quaternion.Euler(-16f * normSpeed, 0f, 0f);
                if (_torso != null) _torso.localRotation = Quaternion.Euler(6f * normSpeed, Mathf.Sin(_animCycle) * 4f * normSpeed, 0f);
                _avatarRoot.localPosition = new Vector3(0f, _avatarBaseLocalY + bob + _stepSmoothOffset, 0f);
            }
            else
            {
                float idleBreath = (Mathf.Sin(Time.time * 2.1f) * 0.5f + 0.5f) * 0.008f;
                float dt = Time.deltaTime * 10f;
                if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Slerp(_leftLeg.localRotation, Quaternion.identity, dt);
                if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Slerp(_rightLeg.localRotation, Quaternion.identity, dt);
                if (_leftShin != null) _leftShin.localRotation = Quaternion.Slerp(_leftShin.localRotation, Quaternion.identity, dt);
                if (_rightShin != null) _rightShin.localRotation = Quaternion.Slerp(_rightShin.localRotation, Quaternion.identity, dt);
                if (_leftArm != null) _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, Quaternion.Euler(0f, 0f, 5f), dt);
                if (_rightArm != null) _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, Quaternion.Euler(0f, 0f, -5f), dt);
                if (_leftForearm != null) _leftForearm.localRotation = Quaternion.Slerp(_leftForearm.localRotation, Quaternion.Euler(-8f, 0f, 0f), dt);
                if (_rightForearm != null) _rightForearm.localRotation = Quaternion.Slerp(_rightForearm.localRotation, Quaternion.Euler(-8f, 0f, 0f), dt);
                if (_torso != null) _torso.localRotation = Quaternion.Slerp(_torso.localRotation, Quaternion.identity, dt);
                _avatarRoot.localPosition = new Vector3(0f, _avatarBaseLocalY + idleBreath + _stepSmoothOffset, 0f);
            }

            if (_airborne)
            {
                // Mid-air tuck: knees up, arms raised for balance
                float k = 1f - Mathf.Exp(-16f * Time.deltaTime);
                if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Slerp(_leftLeg.localRotation, Quaternion.Euler(-38f, 0f, 0f), k);
                if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Slerp(_rightLeg.localRotation, Quaternion.Euler(-22f, 0f, 0f), k);
                if (_leftShin != null) _leftShin.localRotation = Quaternion.Slerp(_leftShin.localRotation, Quaternion.Euler(52f, 0f, 0f), k);
                if (_rightShin != null) _rightShin.localRotation = Quaternion.Slerp(_rightShin.localRotation, Quaternion.Euler(40f, 0f, 0f), k);
                if (_leftArm != null) _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, Quaternion.Euler(-30f, 0f, 28f), k);
                if (_rightArm != null) _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, Quaternion.Euler(-30f, 0f, -28f), k);
            }

            if (_interactPulse > 0f)
            {
                _interactPulse -= Time.deltaTime;
                if (_rightArm != null)
                {
                    float lift = Mathf.Sin((_interactPulse / 0.45f) * Mathf.PI) * -75f;
                    _rightArm.localRotation = Quaternion.Euler(lift, 0f, -10f);
                }
            }
        }

        private void CheckSafetyBounds()
        {
            if (transform.position.y < fallThresholdY)
            {
                TeleportTo(safeSpawnPosition, Quaternion.identity);
            }
        }
    }
}
