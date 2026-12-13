using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace IEEE.Noosphere.Player
{
    /// <summary>
    /// Unified Unity Input System controller supporting Xbox/Bluetooth gamepads and Keyboard/Mouse fallback.
    /// Automatically detects active input device to update on-screen control prompts.
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public float ZoomInput { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsUsingGamepad { get; private set; }

        public event Action OnInteractPressed;
        public event Action OnCancelPressed;
        public event Action OnInfoPressed;
        public event Action OnMapPressed;
        public event Action OnPausePressed;
        public event Action OnCameraTogglePressed;
        public event Action OnAnyActivity;

        private InputAction _moveAction;
        private InputAction _lookPadAction;
        private InputAction _lookMouseAction;
        private InputAction _zoomAction;
        private InputAction _sprintAction;
        private InputAction _interactAction;
        private InputAction _cancelAction;
        private InputAction _infoAction;
        private InputAction _mapAction;
        private InputAction _pauseAction;
        private InputAction _cameraToggleAction;
        private InputAction _jumpAction;
        private float _jumpPressedTime = -10f;

        /// <summary>True once per press if Jump was pressed within the last 0.15 s (input buffer).</summary>
        public bool ConsumeJump()
        {
            if (Time.unscaledTime - _jumpPressedTime > 0.15f) return false;
            _jumpPressedTime = -10f;
            return true;
        }

        private void Awake()
        {
            SetupActions();
        }

        private void SetupActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddBinding("<Gamepad>/leftStick").WithProcessor("stickDeadzone");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            // Separate actions: one shared action lets a drifting stick win conflict resolution and mute the mouse.
            _lookPadAction = new InputAction("LookPad", InputActionType.Value);
            _lookPadAction.AddBinding("<Gamepad>/rightStick").WithProcessor("stickDeadzone");
            _lookMouseAction = new InputAction("LookMouse", InputActionType.Value);
            _lookMouseAction.AddBinding("<Mouse>/delta");

            _zoomAction = new InputAction("Zoom", InputActionType.Value);
            _zoomAction.AddBinding("<Mouse>/scroll/y");

            _sprintAction = new InputAction("Sprint", InputActionType.Button);
            _sprintAction.AddBinding("<Keyboard>/leftShift");
            _sprintAction.AddBinding("<Gamepad>/leftTrigger");
            _sprintAction.AddBinding("<Gamepad>/leftStickPress");

            _interactAction = new InputAction("Interact", InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");
            _interactAction.AddBinding("<Gamepad>/buttonSouth"); // A

            _cancelAction = new InputAction("Cancel", InputActionType.Button);
            _cancelAction.AddBinding("<Keyboard>/backspace");
            _cancelAction.AddBinding("<Gamepad>/buttonEast"); // B

            _infoAction = new InputAction("Info", InputActionType.Button);
            _infoAction.AddBinding("<Keyboard>/i");
            _infoAction.AddBinding("<Gamepad>/buttonWest"); // X

            _mapAction = new InputAction("Map", InputActionType.Button);
            _mapAction.AddBinding("<Keyboard>/tab");
            _mapAction.AddBinding("<Gamepad>/buttonNorth"); // Y

            _pauseAction = new InputAction("Pause", InputActionType.Button);
            _pauseAction.AddBinding("<Keyboard>/escape");
            _pauseAction.AddBinding("<Gamepad>/start");

            _cameraToggleAction = new InputAction("CameraToggle", InputActionType.Button);
            _cameraToggleAction.AddBinding("<Keyboard>/v");
            _cameraToggleAction.AddBinding("<Gamepad>/rightStickPress");

            // A is Interact, so the pad jumps on the right bumper
            _jumpAction = new InputAction("Jump", InputActionType.Button);
            _jumpAction.AddBinding("<Keyboard>/space");
            _jumpAction.AddBinding("<Gamepad>/rightShoulder");

            _interactAction.performed += ctx => { DetectDevice(ctx); OnInteractPressed?.Invoke(); };
            _cancelAction.performed += ctx => { DetectDevice(ctx); OnCancelPressed?.Invoke(); };
            _infoAction.performed += ctx => { DetectDevice(ctx); OnInfoPressed?.Invoke(); };
            _mapAction.performed += ctx => { DetectDevice(ctx); OnMapPressed?.Invoke(); };
            _pauseAction.performed += ctx => { DetectDevice(ctx); OnPausePressed?.Invoke(); };
            _cameraToggleAction.performed += ctx => { DetectDevice(ctx); OnCameraTogglePressed?.Invoke(); };
            _jumpAction.performed += ctx => { DetectDevice(ctx); _jumpPressedTime = Time.unscaledTime; };
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _lookPadAction?.Enable();
            _lookMouseAction?.Enable();
            _zoomAction?.Enable();
            _sprintAction?.Enable();
            _interactAction?.Enable();
            _cancelAction?.Enable();
            _infoAction?.Enable();
            _mapAction?.Enable();
            _pauseAction?.Enable();
            _cameraToggleAction?.Enable();
            _jumpAction?.Enable();
            InputSystem.onEvent += OnInputSystemEvent;
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _lookPadAction?.Disable();
            _lookMouseAction?.Disable();
            _zoomAction?.Disable();
            _sprintAction?.Disable();
            _interactAction?.Disable();
            _cancelAction?.Disable();
            _infoAction?.Disable();
            _mapAction?.Disable();
            _pauseAction?.Disable();
            _cameraToggleAction?.Disable();
            _jumpAction?.Disable();
            InputSystem.onEvent -= OnInputSystemEvent;
        }

        private void Update()
        {
            MoveInput = _moveAction.ReadValue<Vector2>();
            Vector2 padLook = _lookPadAction.ReadValue<Vector2>();
            Vector2 mouseLook = _lookMouseAction.ReadValue<Vector2>();

            Vector2 look = padLook * (135f * Time.unscaledDeltaTime);

            // Mouse look: cursor locked, or any mouse button held (fallback if lock is lost).
            var mouse = Mouse.current;
            bool allowMouseLook = Cursor.lockState == CursorLockMode.Locked ||
                                  (mouse != null && (mouse.rightButton.isPressed || mouse.leftButton.isPressed || mouse.middleButton.isPressed));
            if (allowMouseLook)
            {
                Vector2 clamped = new Vector2(Mathf.Clamp(mouseLook.x, -45f, 45f), Mathf.Clamp(mouseLook.y, -45f, 45f));
                look += clamped * 0.15f;
            }
            LookInput = look;

            float rawScroll = _zoomAction != null ? _zoomAction.ReadValue<float>() : 0f;
            ZoomInput = Mathf.Abs(rawScroll) > 0.01f ? Mathf.Sign(rawScroll) : 0f;
            IsSprinting = _sprintAction.IsPressed();

            bool padLookActivity = padLook.sqrMagnitude > 0.04f;
            bool mouseLookActivity = mouseLook.sqrMagnitude > 1.5f;
            if (MoveInput.sqrMagnitude > 0.02f || padLookActivity || mouseLookActivity)
            {
                if (_moveAction.activeControl?.device is Gamepad || padLookActivity)
                    IsUsingGamepad = true;
                else if (_moveAction.activeControl?.device is Keyboard || mouseLookActivity)
                    IsUsingGamepad = false;

                OnAnyActivity?.Invoke();
            }
        }

        private void DetectDevice(InputAction.CallbackContext ctx)
        {
            if (ctx.control?.device is Gamepad) IsUsingGamepad = true;
            else if (ctx.control?.device is Keyboard || ctx.control?.device is Mouse) IsUsingGamepad = false;
            OnAnyActivity?.Invoke();
        }

        private void OnInputSystemEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>()) return;
            if (device is Gamepad)
            {
                if (Gamepad.current != null &&
                    (Gamepad.current.aButton.wasPressedThisFrame ||
                     Gamepad.current.startButton.wasPressedThisFrame ||
                     Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.15f))
                {
                    IsUsingGamepad = true;
                    OnAnyActivity?.Invoke();
                }
            }
            else if (device is Keyboard || device is Mouse)
            {
                OnAnyActivity?.Invoke();
            }
        }

        public bool WasAnyStartInputPressedThisFrame()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                IsUsingGamepad = false;
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                IsUsingGamepad = false;
                return true;
            }
            if (Gamepad.current != null && (
                Gamepad.current.aButton.wasPressedThisFrame ||
                Gamepad.current.startButton.wasPressedThisFrame ||
                Gamepad.current.xButton.wasPressedThisFrame ||
                Gamepad.current.yButton.wasPressedThisFrame))
            {
                IsUsingGamepad = true;
                return true;
            }
            return false;
        }
    }
}
