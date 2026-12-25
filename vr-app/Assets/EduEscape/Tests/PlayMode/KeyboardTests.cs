#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace EduEscape.Tests
{
    /// <summary>Plays the instructions of the demo guide with keyboard and mouse, through Unity's own simulator.</summary>
    public class KeyboardTests
    {
        private Keyboard _keyboard;
        private Mouse _mouse;
        private readonly HashSet<Key> _down = new HashSet<Key>();
        private Vector2 _pointer;
        private bool _left, _right;
        private Vector2 _delta;

        private static Camera Eye => Object.FindFirstObjectByType<XROrigin>().Camera;

        private void Send()
        {
            var keys = new Key[_down.Count];
            _down.CopyTo(keys);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
            var state = new MouseState { position = _pointer, delta = _delta };
            state = state.WithButton(MouseButton.Left, _left).WithButton(MouseButton.Right, _right);
            InputSystem.QueueStateEvent(_mouse, state);
        }

        private IEnumerator Run(float seconds)
        {
            for (var end = Time.time + seconds; Time.time < end;) { Send(); yield return null; }
        }

        private IEnumerator Hold(Key key, float seconds) { _down.Add(key); yield return Run(seconds); _down.Remove(key); yield return Run(0.15f); }

        private IEnumerator Point(Vector3 world, float seconds = 0.4f)
        {
            for (var end = Time.time + seconds; Time.time < end;) { _pointer = Eye.WorldToScreenPoint(world); Send(); yield return null; }
        }

        private IEnumerator Click(Vector3 world)
        {
            yield return Point(world);
            _left = true; yield return Run(0.2f);
            _left = false; yield return Run(0.2f);
        }

        [UnityTest]
        public IEnumerator DemoWithKeyboardAndMouse()
        {
            GameManager.ApiOverride = new FakeApi();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync("EduEscapeRoom");
            Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.5.1/XR Interaction Simulator/XR Interaction Simulator.prefab"));
            yield return Run(1.8f);
            var router = System.Array.Find(Object.FindObjectsByType<NetworkDevice>(FindObjectsSortMode.None), d => d.ComponentName == "Router");
            var info = Object.FindFirstObjectByType<InfoButton>();
            var panel = Object.FindFirstObjectByType<InfoPanel>();
            var quiz = Object.FindFirstObjectByType<QuizController>();
            var screen = Object.FindFirstObjectByType<QuizPanel>();
            var door = Object.FindFirstObjectByType<ExitDoor>();

            var z = Eye.transform.position.z;
            yield return Hold(Key.W, 0.5f);
            Assert.Greater(Eye.transform.position.z, z + 0.05f, "W walks");

            yield return Point(router.transform.position);
            _down.Add(Key.G); yield return Run(0.5f);
            Assert.IsTrue(router.IsHeld, "G picks up the router");
            yield return Hold(Key.LeftBracket, 0.1f);
            Assert.IsTrue(router.IsHeld, "still held after [");
            yield return Point(info.Button.transform.position);
            _left = true; yield return Run(0.1f); yield return Run(0.1f);
            _left = false; yield return Run(0.2f);
            Assert.IsTrue(router.IsHeld, "still held after click");
            Assert.IsTrue(panel.IsOpen, "INFO opens the panel");
            Assert.AreEqual("Router", panel.Title);
            _down.Remove(Key.G); yield return Run(0.3f);
            Assert.IsFalse(router.IsHeld, "releasing G drops it");
            var close = System.Array.Find(panel.GetComponentsInChildren<UnityEngine.UI.Button>(), b => b.name.Contains("Close"));
            yield return Click(close.transform.position);
            Assert.IsFalse(panel.IsOpen, "CLOSE");

            // Back to the right hand with walking
            yield return Hold(Key.RightBracket, 0.1f);
            yield return Hold(Key.Tab, 0.1f);
            var x = Eye.transform.position.x;
            yield return Hold(Key.D, 0.8f);
            Assert.Greater(Eye.transform.position.x, x + 0.05f, "walking again after ] and Tab");
            for (var i = 0; i < 40 && Eye.transform.position.x < 1.1f; i++) yield return Hold(Key.D, 0.1f);
            for (var i = 0; i < 80 && Eye.transform.position.z < 1.6f; i++) yield return Hold(Key.W, 0.1f);

            yield return Click(door.transform.position + new Vector3(0.2f, 1.3f, 0));
            yield return Run(0.5f);
            Assert.AreEqual(QuizState.Answering, quiz.State, "click on the door starts the quiz");
            for (var i = 0; i < 40 && Eye.transform.position.x < 1.9f; i++) yield return Hold(Key.D, 0.1f);
            for (var i = 0; i < 5; i++)
            {
                yield return Click(screen.OptionButtons[0].transform.position);
                Assert.AreEqual(i + 1, quiz.Session.AnsweredCount, "answer by click");
                if (i < 4) yield return Click(screen.NextButton.transform.position);
            }
            yield return Click(screen.SubmitButton.transform.position);
            yield return Run(2.5f);
            Assert.IsTrue(door.IsOpen, "door");
            for (var i = 0; i < 60 && Eye.transform.position.x > 0.02f; i++) yield return Hold(Key.A, 0.05f);
            var game = Object.FindFirstObjectByType<GameManager>();
            for (var i = 0; i < 80 && !game.IsCompleted; i++) yield return Hold(Key.W, 0.1f);
            Assert.IsTrue(game.IsCompleted, "walk out");
            GameManager.ApiOverride = null;
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.RemoveDevice(_mouse);
        }
    }
}
#endif
