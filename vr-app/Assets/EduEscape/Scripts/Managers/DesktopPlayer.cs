#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace EduEscape
{
    /// <summary>
    /// Mouse and keyboard player for a computer without a headset (Windows program and Play in the Editor).
    /// It replaces only the controls: devices, information, quiz and door are the same as in VR.
    /// It does not start when a headset or Unity's XR simulator is active, and is not part of the Quest app.
    /// </summary>
    public class DesktopPlayer : MonoBehaviour
    {
        private const float EyeHeight = 1.6f, WalkSpeed = 2f, Reach = 3f, AimAngle = 16f, MouseSpeed = 0.1f, KeyTurnSpeed = 80f;

        private Transform _camera;
        private CharacterController _body;
        private XRDirectInteractor _hand;
        private NetworkDevice[] _devices;
        private NetworkDevice _held, _target;
        private ExitDoor _door;
        private QuizController _quiz;
        private QuizPanel _screen;
        private InfoButton _info;
        private InfoPanel _panel;
        private MessagePanel _message;
        private GameManager _game;

        private float _yaw, _pitch, _spin, _glideEnd;
        private Vector3? _glideTo;
        private Vector3 _lookAt;
        private bool _doorTarget, _skipMouse;
        private GameObject _hovered;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private PointerEventData _pointer;
        private GUIStyle _text, _title;

        /// <summary>False while the start or pause page is shown.</summary>
        public bool IsPlaying { get; private set; }
        public string Prompt { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            if (displays.Exists(d => d.running) || FindFirstObjectByType<GameManager>() == null) return;
            new GameObject("DesktopPlayer").AddComponent<DesktopPlayer>();
        }

        private void Start()
        {
            if (XRInteractionSimulator.instance != null) { Destroy(gameObject); return; }

            var origin = FindFirstObjectByType<XROrigin>();
            _camera = origin.Camera.transform;
            _body = origin.GetComponentInChildren<CharacterController>(true);
            _yaw = _body.transform.eulerAngles.y;
            _body.height = EyeHeight;
            _body.radius = 0.2f;
            _body.center = Vector3.up * (EyeHeight / 2 + _body.skinWidth);
            foreach (var driver in origin.GetComponentsInChildren<TrackedPoseDriver>(true)) driver.enabled = false;
            foreach (var provider in origin.GetComponentsInChildren<LocomotionProvider>(true)) provider.enabled = false;
            foreach (var mover in origin.GetComponentsInChildren<XRBodyTransformer>(true)) mover.enabled = false;
            var hands = origin.GetComponentInChildren<XRInputModalityManager>(true);
            if (hands != null)
            {
                hands.enabled = false;
                foreach (var hand in new[] { hands.leftController, hands.rightController, hands.leftHand, hands.rightHand })
                    if (hand != null) hand.SetActive(false);
            }
            if (EventSystem.current.currentInputModule != null) EventSystem.current.currentInputModule.enabled = false;   // clicks go through Click()
            _pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };

            _devices = FindObjectsByType<NetworkDevice>(FindObjectsSortMode.None);
            _door = FindFirstObjectByType<ExitDoor>();
            _quiz = FindFirstObjectByType<QuizController>();
            _screen = FindFirstObjectByType<QuizPanel>();
            _info = FindFirstObjectByType<InfoButton>();
            _panel = FindFirstObjectByType<InfoPanel>();
            _message = FindFirstObjectByType<MessagePanel>();
            _game = FindFirstObjectByType<GameManager>();
            foreach (var device in _devices) Physics.IgnoreCollision(_body, device.GetComponent<Collider>());

            var go = new GameObject("DesktopHand");
            var sphere = go.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.01f;
            _hand = go.AddComponent<XRDirectInteractor>();
            _quiz.Passed += OnPassed;
        }

        private void OnDestroy()
        {
            if (_quiz != null) _quiz.Passed -= OnPassed;
            if (_hand != null) Destroy(_hand.gameObject);
            Pause();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !Application.isBatchMode) Pause();
        }

        private void Pause()
        {
            IsPlaying = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (_hand == null || keys == null) return;
            _camera.position = _body.transform.position + Vector3.up * EyeHeight;

            if (!IsPlaying)
            {
                if ((mouse != null && mouse.leftButton.wasPressedThisFrame) || EnterPressed(keys))
                {
                    IsPlaying = _skipMouse = true;
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                else if (keys.qKey.wasPressedThisFrame && !Application.isEditor) Application.Quit();
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame) { Pause(); return; }

            Look(keys, mouse);
            Move(keys);
            MoveHand(keys);
            FindTarget();
            Hover();
            if (keys.eKey.wasPressedThisFrame) Use();
            if (keys.iKey.wasPressedThisFrame) ToggleInformation();
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) Click();
            AnswerWithKeys(keys);
            Prompt = CurrentPrompt();
        }

        private static bool EnterPressed(Keyboard keys) => keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;

        private void Look(Keyboard keys, Mouse mouse)
        {
            var turn = new Vector2(Axis(keys.rightArrowKey.isPressed, keys.leftArrowKey.isPressed),
                Axis(keys.upArrowKey.isPressed, keys.downArrowKey.isPressed)) * (KeyTurnSpeed * Time.deltaTime);
            if (mouse != null && !_skipMouse) turn += mouse.delta.ReadValue() * MouseSpeed;
            _skipMouse = false;                                   // locking the pointer can cause one big jump

            if (Time.time < _glideEnd)
            {
                var direction = Quaternion.LookRotation(_lookAt - _camera.position).eulerAngles;
                _yaw = Mathf.MoveTowardsAngle(_yaw, direction.y, 150 * Time.deltaTime);
                _pitch = Mathf.MoveTowardsAngle(_pitch, direction.x, 150 * Time.deltaTime);
            }
            _yaw += turn.x;
            _pitch = Mathf.Clamp(Mathf.DeltaAngle(0, _pitch) - turn.y, -80, 80);
            _camera.rotation = Quaternion.Euler(_pitch, _yaw, 0);
        }

        private static float Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        private void Move(Keyboard keys)
        {
            var input = new Vector3(Axis(keys.dKey.isPressed, keys.aKey.isPressed), 0, Axis(keys.wKey.isPressed, keys.sKey.isPressed));
            var velocity = Quaternion.Euler(0, _yaw, 0) * Vector3.ClampMagnitude(input, 1) * WalkSpeed;
            if (input != Vector3.zero) _glideEnd = 0;             // the player always has the last word
            else if (Time.time < _glideEnd && _glideTo.HasValue)
            {
                var way = Vector3.ProjectOnPlane(_glideTo.Value - _body.transform.position, Vector3.up);
                velocity = Vector3.ClampMagnitude(way / Mathf.Max(Time.deltaTime, 0.001f), WalkSpeed * 1.3f);
            }
            _body.Move((velocity + Vector3.down * 2) * Time.deltaTime);
            _camera.position = _body.transform.position + Vector3.up * EyeHeight;
        }

        /// <summary>Turns to a point and, if given, walks to a place. Any walking key stops it.</summary>
        private void Glide(Vector3 lookAt, Vector3? to, float seconds)
        {
            _lookAt = lookAt;
            _glideTo = to;
            _glideEnd = Time.time + seconds;
        }

        private void MoveHand(Keyboard keys)
        {
            if (_held == null) return;
            if (keys.rKey.isPressed) _spin += 100 * Time.deltaTime;
            var offset = _panel.IsOpen ? new Vector3(-0.62f, -0.12f, 0.95f) : new Vector3(0, -0.04f, 0.7f);   // beside the open panel
            var t = 1 - Mathf.Exp(-9 * Time.deltaTime);
            var hand = _hand.transform;
            hand.position = Vector3.Lerp(hand.position, _camera.position + _camera.rotation * offset, t);
            hand.rotation = Quaternion.Slerp(hand.rotation, _camera.rotation * Quaternion.Euler(0, _spin, 0), t);
        }

        /// <summary>The nearest thing to the middle of the picture. It does not have to be hit exactly.</summary>
        private void FindTarget()
        {
            _target = null;
            _doorTarget = false;
            if (_held != null || _game.IsCompleted) return;
            var best = AimAngle;
            foreach (var device in _devices)
            {
                var way = device.GetComponent<Collider>().bounds.center - _camera.position;
                var angle = Vector3.Angle(_camera.forward, way);
                if (way.magnitude > Reach || angle >= best) continue;
                best = angle;
                _target = device;
            }
            if (_target != null || (_quiz.State != QuizState.Closed && _quiz.State != QuizState.LoadFailed)) return;
            var door = _door.transform.position + Vector3.up * 1.2f - _camera.position;
            _doorTarget = door.magnitude < Reach + 0.5f && Vector3.Angle(_camera.forward, door) < 35;
        }

        private void Use()
        {
            if (_held != null) PutBack();
            else if (_target != null) PickUp(_target);
            else if (_doorTarget) StartQuiz();
        }

        private void PickUp(NetworkDevice device)
        {
            _held = device;
            _target = null;
            _spin = 0;
            var place = device.transform;
            _hand.transform.SetPositionAndRotation(place.position, place.parent != null ? place.parent.rotation : place.rotation);
            _hand.StartManualInteraction((IXRSelectInteractable)device.GetComponent<XRGrabInteractable>());
        }

        private void PutBack()
        {
            var device = _held;
            _held = null;
            _hand.EndManualInteraction();
            if (_panel.IsOpen) _panel.CloseButton.onClick.Invoke();
            StartCoroutine(ReturnHome(device));
        }

        private static IEnumerator ReturnHome(NetworkDevice device)
        {
            yield return new WaitForFixedUpdate();                // the toolkit finishes the release first
            yield return null;
            if (!device.IsHeld) device.ReturnHome();
        }

        private void ToggleInformation()
        {
            if (_panel.IsOpen && (_held == null || _panel.Title == _held.ComponentName)) { _panel.CloseButton.onClick.Invoke(); return; }
            if (_held != null) ShowInformation();
        }

        private void ShowInformation()
        {
            _info.Button.onClick.Invoke();
            Glide(_panel.transform.position, null, 0.6f);
        }

        private void StartQuiz()
        {
            _hand.transform.position = _door.transform.position;
            _hand.StartManualInteraction((IXRSelectInteractable)_door.GetComponent<XRSimpleInteractable>());
            _hand.EndManualInteraction();
            var screen = _screen.transform;
            Glide(screen.position, screen.position - screen.forward * 1.5f, 2.5f);
        }

        private void OnPassed() => Glide(_door.transform.position + Vector3.up * EyeHeight, _door.transform.position - Vector3.forward * 2, 3f);

        private void Hover()
        {
            _pointer.position = _camera.GetComponent<Camera>().ViewportToScreenPoint(new Vector3(0.5f, 0.5f, 1));
            _hits.Clear();
            EventSystem.current.RaycastAll(_pointer, _hits);
            var button = _hits.Count > 0 ? _hits[0].gameObject.GetComponentInParent<Button>() : null;
            var now = button != null && button.interactable ? button.gameObject : null;
            if (now == _hovered) return;
            if (_hovered != null) ExecuteEvents.Execute(_hovered, _pointer, ExecuteEvents.pointerExitHandler);
            if (now != null) ExecuteEvents.Execute(now, _pointer, ExecuteEvents.pointerEnterHandler);
            _hovered = now;
        }

        private void Click()
        {
            if (_hovered == null) { if (_held == null) Use(); }
            else if (_hovered == _info.Button.gameObject) ShowInformation();
            else _hovered.GetComponent<Button>().onClick.Invoke();
        }

        private void AnswerWithKeys(Keyboard keys)
        {
            if (_quiz.State == QuizState.Answering && !_message.IsVisible)
                for (var i = 0; i < _screen.OptionButtons.Length; i++)
                    if (keys[Key.Digit1 + i].wasPressedThisFrame || keys[Key.Numpad1 + i].wasPressedThisFrame)
                        _screen.OptionButtons[i].onClick.Invoke();

            if (!EnterPressed(keys)) return;
            var button = _message.IsVisible ? _message.Button
                : _quiz.State != QuizState.Answering ? _screen.ActionButton
                : _screen.NextButton.interactable ? _screen.NextButton : _screen.SubmitButton;
            if (button.isActiveAndEnabled && button.interactable) button.onClick.Invoke();
        }

        private string CurrentPrompt()
        {
            if (_message.IsVisible) return _message.Button.isActiveAndEnabled ? "[Enter]  Continue" : "";
            if (_held != null)
                return (_panel.IsOpen ? "[I]  Close information" : "[I]  Show information") + "      [E]  Put it back      [R]  Turn it";
            if (_quiz.State == QuizState.Answering) return "[1] [2] [3] [4]  Choose an answer      [Enter]  Next / Submit";
            if (_target != null) return "[E]  Pick up: " + _target.ComponentName;
            if (_doorTarget) return "[E]  Start the exit quiz";
            if (_door.IsUnlocked) return "The door is open. Walk out with [W]";
            if (_quiz.State == QuizState.Failed || _quiz.State == QuizState.SubmitFailed || _quiz.State == QuizState.ContentChanged) return "[Enter]  Try again";
            if (_quiz.State != QuizState.Closed) return "";
            return "Walk to a device, or to the EXIT door for the quiz";
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var scale = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var width = Screen.width / scale;
            _text ??= new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _title ??= new GUIStyle(_text) { fontSize = 44, fontStyle = FontStyle.Bold };

            if (!IsPlaying)
            {
                Fill(new Rect(0, 0, width, 900), new Color(0.03f, 0.06f, 0.12f, 0.8f));
                GUI.Label(new Rect(0, 140, width, 70), "EduEscape VR", _title);
                GUI.Label(new Rect(0, 230, width, 420),
                    "W A S D   walk\nMouse or arrow keys   look around\nE   pick up a device / put it back / start the quiz at the EXIT door\n" +
                    "I   information about the device in your hand\nR   turn the device\n1 2 3 4   choose an answer\nEnter   next question / submit\n" +
                    "Left click   press what is in the middle of the picture\nEsc   pause", _text);
                GUI.Label(new Rect(0, 680, width, 60), "Click to play", _title);
                if (!Application.isEditor) GUI.Label(new Rect(0, 750, width, 40), "Q   quit", _text);
                return;
            }
            Fill(new Rect(width / 2 - 3, 447, 6, 6), _hovered != null || _target != null || _doorTarget ? Color.cyan : Color.white);
            if (Prompt == "") return;
            var size = _text.CalcSize(new GUIContent(Prompt)).x + 60;
            var box = new Rect((width - size) / 2, 815, size, 50);
            Fill(box, new Color(0.03f, 0.06f, 0.12f, 0.8f));
            GUI.Label(box, Prompt, _text);
        }

        private static void Fill(Rect area, Color color)
        {
            var before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = before;
        }
    }
}
#endif
