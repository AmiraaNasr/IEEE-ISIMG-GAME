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
        private InputAction _lookAction;
        private InputAction _zoomAction;
        private InputAction _sprintAction;
        private InputAction _interactAction;
        private InputAction _cancelAction;
        private InputAction _infoAction;
        private InputAction _mapAction;
        private InputAction _pauseAction;
        private InputAction _cameraToggleAction;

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

            _lookAction = new InputAction("Look", InputActionType.Value);
            _lookAction.AddBinding("<Gamepad>/rightStick").WithProcessor("stickDeadzone");
            _lookAction.AddBinding("<Mouse>/delta");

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

            _interactAction.performed += ctx => { DetectDevice(ctx); OnInteractPressed?.Invoke(); };
            _cancelAction.performed += ctx => { DetectDevice(ctx); OnCancelPressed?.Invoke(); };
            _infoAction.performed += ctx => { DetectDevice(ctx); OnInfoPressed?.Invoke(); };
            _mapAction.performed += ctx => { DetectDevice(ctx); OnMapPressed?.Invoke(); };
            _pauseAction.performed += ctx => { DetectDevice(ctx); OnPausePressed?.Invoke(); };
            _cameraToggleAction.performed += ctx => { DetectDevice(ctx); OnCameraTogglePressed?.Invoke(); };
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _lookAction?.Enable();
            _zoomAction?.Enable();
            _sprintAction?.Enable();
            _interactAction?.Enable();
            _cancelAction?.Enable();
            _infoAction?.Enable();
            _mapAction?.Enable();
            _pauseAction?.Enable();
            _cameraToggleAction?.Enable();
            InputSystem.onEvent += OnInputSystemEvent;
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _lookAction?.Disable();
            _zoomAction?.Disable();
            _sprintAction?.Disable();
            _interactAction?.Disable();
            _cancelAction?.Disable();
            _infoAction?.Disable();
            _mapAction?.Disable();
            _pauseAction?.Disable();
            _cameraToggleAction?.Disable();
            InputSystem.onEvent -= OnInputSystemEvent;
        }

        private void Update()
        {
            MoveInput = _moveAction.ReadValue<Vector2>();
            Vector2 rawLook = _lookAction.ReadValue<Vector2>();
            bool lookFromGamepad = _lookAction.activeControl?.device is Gamepad;

            if (lookFromGamepad)
            {
                LookInput = rawLook * (135f * Time.unscaledDeltaTime);
            }
            else
            {
                bool allowMouseLook = Cursor.lockState == CursorLockMode.Locked ||
                                      (Mouse.current != null && Mouse.current.rightButton.isPressed);
                if (allowMouseLook)
                {
                    Vector2 clamped = new Vector2(Mathf.Clamp(rawLook.x, -45f, 45f), Mathf.Clamp(rawLook.y, -45f, 45f));
                    LookInput = clamped * 0.15f;
                }
                else
                {
                    LookInput = Vector2.zero;
                }
            }

            float rawScroll = _zoomAction != null ? _zoomAction.ReadValue<float>() : 0f;
            ZoomInput = Mathf.Abs(rawScroll) > 0.01f ? Mathf.Sign(rawScroll) : 0f;
            IsSprinting = _sprintAction.IsPressed();

            if (MoveInput.sqrMagnitude > 0.02f || (lookFromGamepad ? rawLook.sqrMagnitude > 0.04f : rawLook.sqrMagnitude > 1.5f))
            {
                if (_moveAction.activeControl?.device is Gamepad || lookFromGamepad)
                    IsUsingGamepad = true;
                else if (_moveAction.activeControl?.device is Keyboard || _lookAction.activeControl?.device is Mouse)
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
