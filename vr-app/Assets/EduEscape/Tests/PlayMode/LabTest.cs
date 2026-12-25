using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

namespace EduEscape.Tests
{
    /// <summary>Loads the real scene, with simulated headset and controllers, and offers short helpers.</summary>
    public abstract class LabTest
    {
        protected FakeApi Api;
        protected GameManager Game;
        protected ContentService Content;
        protected QuizController Quiz;
        protected QuizPanel Screen;
        protected ExitDoor Door;
        protected InfoButton Info;
        protected InfoPanel Panel;
        protected MessagePanel Message;
        protected NetworkDevice[] Devices;
        protected XROrigin Origin;
        protected SimulatedPlayer Player;

        private XRDirectInteractor _hand;

        protected virtual IEduEscapeApi CreateApi() => Api = new FakeApi();
        protected virtual void BeforeLoad() { }

        [UnitySetUp]
        public IEnumerator LoadLab()
        {
            GameManager.ApiOverride = CreateApi();
            BeforeLoad();
            yield return SceneManager.LoadSceneAsync("EduEscapeRoom");
            Game = Find<GameManager>();
            Content = Find<ContentService>();
            Quiz = Find<QuizController>();
            Screen = Find<QuizPanel>();
            Door = Find<ExitDoor>();
            Info = Find<InfoButton>();
            Panel = Find<InfoPanel>();
            Message = Find<MessagePanel>();
            Origin = Find<XROrigin>();
            Devices = Object.FindObjectsByType<NetworkDevice>(FindObjectsSortMode.None);
            Player = new SimulatedPlayer(Origin);
            yield return Player.Settle();
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Player?.Dispose();
            GameManager.ApiOverride = null;
            yield return null;
        }

        private static T Find<T>() where T : Object
        {
            var found = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            Assert.IsNotNull(found, typeof(T).Name + " is missing from the scene");
            return found;
        }

        protected static IEnumerator Until(Func<bool> condition, string what, float seconds = 8)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("Timed out: " + what);
                yield return null;
            }
        }

        protected IEnumerator ContentLoaded() => Until(() => Content.State == LoadState.Ready, "content");

        protected NetworkDevice Device(string name) => Devices.Single(d => d.ComponentName == name);

        /// <summary>Holds a device with a test hand placed at the device.</summary>
        protected IEnumerator Hold(NetworkDevice device)
        {
            if (_hand == null)
            {
                var go = new GameObject("TestHand");
                go.AddComponent<SphereCollider>().isTrigger = true;
                go.GetComponent<SphereCollider>().radius = 0.05f;
                _hand = go.AddComponent<XRDirectInteractor>();
            }
            _hand.transform.position = device.transform.position;
            yield return null;
            _hand.StartManualInteraction((IXRSelectInteractable)device.GetComponent<XRGrabInteractable>());
            yield return null;
        }

        protected IEnumerator MoveHand(Vector3 position)
        {
            _hand.transform.position = position;
            yield return new WaitForSeconds(0.5f);
        }

        protected IEnumerator LetGo()
        {
            _hand.EndManualInteraction();
            yield return null;
        }

        /// <summary>Selects the exit door as the player does, through its interactable.</summary>
        protected IEnumerator OpenQuiz()
        {
            var interactable = Door.GetComponent<XRSimpleInteractable>();
            interactable.selectEntered.Invoke(new UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs());
            yield return Until(() => Quiz.State != QuizState.Loading, "questions");
        }

        /// <summary>Answers on the quiz screen; the question at <paramref name="wrong"/> gets a wrong option.</summary>
        protected IEnumerator Answer(int wrong = -1)
        {
            for (var i = 0; i < 5; i++)
            {
                Screen.OptionButtons[i == wrong ? 2 : 0].onClick.Invoke();
                if (i < 4) Screen.NextButton.onClick.Invoke();
                yield return null;
            }
        }

        protected IEnumerator Submit()
        {
            Screen.SubmitButton.onClick.Invoke();
            yield return Until(() => Quiz.State != QuizState.Submitting, "evaluation");
        }

        protected void AssertLocked()
        {
            Assert.IsFalse(Door.IsUnlocked);
            Assert.IsFalse(Door.IsOpen);
            Assert.IsTrue(Door.GetComponent<BoxCollider>().enabled, "The doorway must be closed");
            Assert.IsFalse(Door.transform.Find("ExitFloor").gameObject.activeSelf, "No teleport target behind a locked door");
        }
    }

    /// <summary>Headset and two controllers in the Input System, so the real XR rig and its input actions are used.</summary>
    public sealed class SimulatedPlayer : IDisposable
    {
        public class Hand
        {
            public XRSimulatedController Device;
            public XRSimulatedControllerState State;
            public Vector3 World;
        }

        private readonly XROrigin _origin;
        private readonly XRSimulatedHMD _headset;
        private XRSimulatedHMDState _head;
        public readonly Hand Left, Right;

        public SimulatedPlayer(XROrigin origin)
        {
            _origin = origin;
            foreach (var s in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.GetType().Name is "XRInteractionSimulator" or "XRDeviceSimulator"))
                Object.DestroyImmediate(s.gameObject);   // the keyboard simulator would compete with this one
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _headset = InputSystem.AddDevice<XRSimulatedHMD>();
            _head.Reset();
            _head.isTracked = true;
            _head.trackingState = 3;
            Left = AddHand(UnityEngine.InputSystem.CommonUsages.LeftHand, new Vector3(-0.25f, 1.1f, 0.25f));
            Right = AddHand(UnityEngine.InputSystem.CommonUsages.RightHand, new Vector3(0.25f, 1.1f, 0.25f));
        }

        private Hand AddHand(UnityEngine.InputSystem.Utilities.InternedString usage, Vector3 local)
        {
            var hand = new Hand { Device = InputSystem.AddDevice<XRSimulatedController>() };
            InputSystem.SetDeviceUsage(hand.Device, usage);
            hand.State.Reset();
            hand.State.isTracked = true;
            hand.State.trackingState = 3;
            hand.State.devicePosition = local;
            hand.State.deviceRotation = Quaternion.identity;
            return hand;
        }

        private Transform Space => _origin.CameraFloorOffsetObject.transform;

        public void Send()
        {
            var eye = Space.InverseTransformPoint(_origin.transform.position + _origin.transform.up * 1.6f);
            var rotation = Quaternion.identity;
            _head.devicePosition = _head.centerEyePosition = _head.leftEyePosition = _head.rightEyePosition = eye;
            _head.deviceRotation = _head.centerEyeRotation = _head.leftEyeRotation = _head.rightEyeRotation = rotation;
            InputSystem.QueueStateEvent(_headset, _head);
            InputSystem.QueueStateEvent(Left.Device, Left.State);
            InputSystem.QueueStateEvent(Right.Device, Right.State);
        }

        public IEnumerator Settle(float seconds = 0.3f)
        {
            for (var end = Time.time + seconds; Time.time < end;) { Send(); yield return null; }
        }

        /// <summary>Puts a controller at a world position and points it at a target.</summary>
        public IEnumerator Aim(Hand hand, Vector3 from, Vector3 target, float seconds = 0.35f)
        {
            hand.State.devicePosition = Space.InverseTransformPoint(from);
            hand.State.deviceRotation = Quaternion.Inverse(Space.rotation) * Quaternion.LookRotation(target - from);
            yield return Settle(seconds);
        }

        public IEnumerator Grip(Hand hand, bool pressed)
        {
            hand.State.grip = pressed ? 1 : 0;
            hand.State = hand.State.WithButton(ControllerButton.GripButton, pressed);
            yield return Settle(0.2f);
        }

        public IEnumerator Trigger(Hand hand)
        {
            foreach (var pressed in new[] { true, false })
            {
                hand.State.trigger = pressed ? 1 : 0;
                hand.State = hand.State.WithButton(ControllerButton.TriggerButton, pressed);
                yield return Settle(0.12f);
            }
        }

        public IEnumerator Stick(Hand hand, Vector2 value, float seconds)
        {
            hand.State.primary2DAxis = value;
            yield return Settle(seconds);
            hand.State.primary2DAxis = Vector2.zero;
            yield return Settle(0.2f);
        }

        public Vector3 Head => _origin.Camera.transform.position;

        public void Dispose()
        {
            InputSystem.RemoveDevice(_headset);
            InputSystem.RemoveDevice(Left.Device);
            InputSystem.RemoveDevice(Right.Device);
        }
    }
}
