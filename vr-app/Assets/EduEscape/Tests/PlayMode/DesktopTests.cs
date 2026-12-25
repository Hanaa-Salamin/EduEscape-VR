#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace EduEscape.Tests
{
    /// <summary>Plays the laptop version with a simulated keyboard and mouse.</summary>
    public class DesktopTests
    {
        private Keyboard _keys;
        private Mouse _mouse;
        private readonly HashSet<Key> _down = new HashSet<Key>();
        private DesktopPlayer _player;
        private QuizController _quiz;
        private ExitDoor _door;
        private InfoPanel _panel;
        private GameManager _game;

        private static Transform Eye => Camera.main.transform;
        private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();

        [UnitySetUp]
        public IEnumerator Load()
        {
            GameManager.ApiOverride = new FakeApi();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keys = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync("EduEscapeRoom");
            _player = new GameObject("DesktopPlayer").AddComponent<DesktopPlayer>();
            _quiz = Find<QuizController>();
            _door = Find<ExitDoor>();
            _panel = Find<InfoPanel>();
            _game = Find<GameManager>();
            yield return Wait(1);
            Assert.IsFalse(_player.IsPlaying, "starts with the help page");
            yield return Click();
            Assert.IsTrue(_player.IsPlaying, "a click starts");
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Object.Destroy(_player.gameObject);
            InputSystem.RemoveDevice(_keys);
            InputSystem.RemoveDevice(_mouse);
            GameManager.ApiOverride = null;
            yield return null;
        }

        private void Send(bool click = false, Vector2 delta = default)
        {
            InputSystem.QueueStateEvent(_keys, new KeyboardState(_down.ToArray()));
            InputSystem.QueueStateEvent(_mouse, new MouseState { delta = delta }.WithButton(MouseButton.Left, click));
        }

        private IEnumerator Wait(float seconds) { for (var end = Time.time + seconds; Time.time < end;) { Send(); yield return null; } }
        private IEnumerator Press(Key key, float seconds = 0.05f) { _down.Add(key); yield return Wait(seconds); _down.Remove(key); yield return Wait(0.1f); }
        private IEnumerator Click() { Send(true); yield return null; yield return null; yield return Wait(0.1f); }

        /// <summary>Moves the mouse until the picture is centred on the point.</summary>
        private IEnumerator LookAt(Vector3 point)
        {
            for (var i = 0; i < 300; i++)
            {
                var want = Quaternion.LookRotation(point - Eye.position).eulerAngles;
                var yaw = Mathf.DeltaAngle(Eye.eulerAngles.y, want.y);
                var pitch = Mathf.DeltaAngle(Eye.eulerAngles.x, want.x);
                if (Mathf.Abs(yaw) < 0.2f && Mathf.Abs(pitch) < 0.2f) break;
                Send(false, new Vector2(yaw, -pitch) * 3);
                yield return null;
            }
            yield return Wait(0.1f);
        }

        private IEnumerator WalkTo(Vector3 point, float distance)
        {
            for (var end = Time.time + 12; Time.time < end;)
            {
                var way = Vector3.ProjectOnPlane(point - Eye.position, Vector3.up);
                if (way.magnitude < distance) break;
                yield return LookAt(Eye.position + way);
                yield return Press(Key.W, Mathf.Min(0.2f, way.magnitude / 2));
            }
            Assert.Less(Vector3.ProjectOnPlane(point - Eye.position, Vector3.up).magnitude, distance + 0.1f, "walked to " + point);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EveryDeviceCanBeHeldAndShowsItsInformation()
        {
            foreach (var device in Object.FindObjectsByType<NetworkDevice>(FindObjectsSortMode.None))
            {
                var home = device.transform.position;
                yield return WalkTo(Vector3.back * 1.9f, 0.3f);
                yield return WalkTo(home - device.transform.parent.forward * 1.1f, 0.3f);
                yield return LookAt(home);
                Assert.AreEqual("[E]  Pick up: " + device.ComponentName, _player.Prompt);
                yield return Press(Key.E);
                yield return Wait(1);
                Assert.IsTrue(device.IsHeld, "E holds " + device.name);
                var place = Eye.InverseTransformPoint(device.transform.position);
                Assert.Less(place.magnitude, 1.1f, device.name + " comes to the player: " + place);
                yield return Press(Key.I);
                yield return Wait(0.8f);
                Assert.IsTrue(_panel.IsOpen);
                Assert.AreEqual(device.ComponentName, _panel.Title);
                Assert.Less(Vector3.Angle(Eye.forward, _panel.transform.position - Eye.position), 5, "looks at the information");
                yield return Press(Key.E);
                yield return Wait(0.3f);
                Assert.IsFalse(device.IsHeld, "E puts it back");
                Assert.IsFalse(_panel.IsOpen);
                Assert.Less(Vector3.Distance(home, device.transform.position), 0.01f, "back on its stand");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DeviceAndPanelButtonsWorkWithTheMouse()
        {
            var router = Object.FindObjectsByType<NetworkDevice>(FindObjectsSortMode.None).Single(d => d.ComponentName == "Router");
            yield return WalkTo(router.transform.position, 1.5f);
            yield return LookAt(router.transform.position);
            yield return Click();
            yield return Wait(1);
            Assert.IsTrue(router.IsHeld, "click holds the router");
            Assert.IsTrue(Find<InfoButton>().IsVisible, "INFO is offered");
            yield return Press(Key.I);
            yield return Wait(1);
            yield return LookAt(_panel.CloseButton.transform.position);
            yield return Click();
            Assert.IsFalse(_panel.IsOpen, "CLOSE by click");
            Assert.IsTrue(router.IsHeld, "still held");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DoorOpensOnlyAfterFiveCorrectAnswers()
        {
            yield return WalkTo(new Vector3(1.2f, 0, -0.5f), 0.3f);
            yield return WalkTo(new Vector3(0.6f, 0, 1.6f), 0.3f);
            yield return LookAt(_door.transform.position + Vector3.up * 1.2f);
            Assert.AreEqual("[E]  Start the exit quiz", _player.Prompt);
            yield return Press(Key.E);
            yield return Wait(2.6f);
            Assert.AreEqual(QuizState.Answering, _quiz.State);
            var screen = Find<QuizPanel>();
            Assert.Less(Vector3.Angle(Eye.forward, screen.transform.position - Eye.position), 6, "looks at the questions");

            foreach (var key in new[] { Key.Digit1, Key.Digit2, Key.Digit1, Key.Digit1, Key.Digit1 }) { yield return Press(key); yield return Press(Key.Enter); }
            yield return Wait(0.3f);
            Assert.AreEqual(QuizState.Failed, _quiz.State);
            Assert.IsFalse(_door.IsUnlocked, "4 of 5 keeps the door locked");
            yield return Press(Key.Enter);
            Assert.AreEqual(QuizState.Answering, _quiz.State, "Enter tries again");

            for (var i = 0; i < 5; i++)
            {
                yield return LookAt(screen.OptionButtons[0].transform.position);
                yield return Click();
                Assert.AreEqual(i + 1, _quiz.Session.AnsweredCount, "answer by click");
                yield return LookAt((i < 4 ? screen.NextButton : screen.SubmitButton).transform.position);
                yield return Click();
            }
            yield return Wait(3.5f);
            Assert.IsTrue(_door.IsOpen, "5 of 5 opens the door");
            yield return Press(Key.W, 2.5f);
            Assert.IsTrue(_game.IsCompleted, "walked out");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LockedDoorStopsThePlayerAndEscPauses()
        {
            yield return WalkTo(new Vector3(1.2f, 0, -0.5f), 0.3f);
            yield return WalkTo(new Vector3(0, 0, 2.4f), 0.4f);
            yield return LookAt(_door.transform.position + Vector3.up * 1.6f);
            yield return Press(Key.W, 2);
            Assert.Less(Eye.position.z, _door.transform.position.z, "cannot walk through");
            Assert.IsFalse(_game.IsCompleted);
            yield return Press(Key.Escape);
            Assert.IsFalse(_player.IsPlaying);
            var before = Eye.position;
            yield return Press(Key.S, 0.5f);
            Assert.Less(Vector3.Distance(before, Eye.position), 0.01f, "no movement while paused");
        }
    }
}
#endif
