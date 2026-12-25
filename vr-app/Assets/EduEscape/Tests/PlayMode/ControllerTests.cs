using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EduEscape.Tests
{
    /// <summary>
    /// The same actions as a player with two controllers: input goes through the Input System,
    /// the XRI input actions, the rig's own interactors and the UI raycaster.
    /// </summary>
    public class ControllerTests : LabTest
    {
        private IEnumerator Place(Vector3 feet)
        {
            var body = Origin.GetComponentInChildren<CharacterController>();
            body.enabled = false;
            Origin.transform.position = feet;
            body.enabled = true;
            Physics.SyncTransforms();
            yield return Player.Settle();
        }

        private IEnumerator Click(SimulatedPlayer.Hand hand, Button button)
        {
            var target = button.transform.position;
            yield return Player.Aim(hand, Player.Head + new Vector3(0, -0.25f, 0.1f), target);
            yield return Player.Trigger(hand);
        }

        [UnityTest]
        public IEnumerator Grip_PicksUpTheDevice_AndTheOtherHandSelectsInfo()
        {
            yield return ContentLoaded();
            var device = Device("Router");
            yield return Place(new Vector3(0, 0, -0.75f));
            yield return Player.Aim(Player.Right, Player.Head + new Vector3(0.2f, -0.35f, 0.2f), device.transform.position);
            yield return Player.Grip(Player.Right, true);
            Assert.IsTrue(device.IsHeld, "Grip must pick up the device");
            Assert.IsTrue(Info.IsVisible);

            yield return Player.Aim(Player.Right, new Vector3(0.1f, 1.5f, -0.35f), new Vector3(0.1f, 1.5f, 1), 1f);
            Assert.IsTrue(device.IsHeld);
            yield return Player.Aim(Player.Left, Player.Head + new Vector3(-0.25f, -0.4f, 0.05f), Info.Button.transform.position);
            yield return Player.Trigger(Player.Left);
            Assert.IsTrue(Panel.IsOpen, "The information button must react to the other hand");
            Assert.AreEqual("Router", Panel.Title);

            yield return Player.Grip(Player.Right, false);
            Assert.IsFalse(device.IsHeld);
            Assert.IsFalse(Info.IsVisible);
        }

        [UnityTest]
        public IEnumerator WholeGame_WithControllers()
        {
            yield return ContentLoaded();
            yield return Place(new Vector3(0.9f, 0, 1.7f));
            yield return Player.Aim(Player.Right, Player.Head + new Vector3(0, -0.25f, 0.1f), new Vector3(0, 1.2f, 3.5f));
            yield return Player.Grip(Player.Right, true);
            yield return Player.Grip(Player.Right, false);
            yield return Until(() => Quiz.State == QuizState.Answering, "quiz opened by the door", 3);

            for (var i = 0; i < 5; i++)
            {
                yield return Click(Player.Right, Screen.OptionButtons[0]);
                Assert.AreEqual(i + 1, Quiz.Session.AnsweredCount, "Option must react to the trigger");
                if (i < 4) yield return Click(Player.Right, Screen.NextButton);
            }
            yield return Click(Player.Right, Screen.SubmitButton);
            yield return Until(() => Door.IsOpen, "door", 5);

            yield return Place(new Vector3(0, 0, 2.2f));
            yield return Player.Stick(Player.Left, Vector2.up, 2.5f);
            Assert.IsTrue(Game.IsCompleted, "Walking out must end the game, head at " + Player.Head);
        }

        [UnityTest]
        public IEnumerator WalkingAgainstTheLockedDoor_StaysInside()
        {
            yield return Place(new Vector3(0, 0, 2.2f));
            var start = Player.Head.z;
            yield return Player.Stick(Player.Left, Vector2.up, 2.5f);
            Assert.Greater(Player.Head.z, start + 0.2f, "Walking must work");
            Assert.Less(Player.Head.z, 3.6f);
            Assert.Greater(Player.Head.y, 1.4f, "The player must stay on the floor");
            AssertLocked();
        }

        [UnityTest]
        public IEnumerator Teleport_WorksInTheRoom_ButNotThroughTheLockedDoor()
        {
            yield return Place(new Vector3(0, 0, -1.5f));
            var start = Player.Head;
            yield return Player.Aim(Player.Right, Player.Head + new Vector3(0.2f, -0.3f, 0.2f), new Vector3(1.8f, 0.2f, 1.2f));
            yield return Player.Stick(Player.Right, Vector2.up, 0.6f);
            yield return Player.Settle(0.5f);
            Assert.Greater(Vector3.Distance(start, Player.Head), 0.5f, "Teleport must work inside the room");

            yield return Place(new Vector3(0, 0, 2.4f));
            for (var y = 0.2f; y < 2.2f; y += 0.6f)
            {
                yield return Player.Aim(Player.Right, Player.Head + new Vector3(0, -0.3f, 0.3f), new Vector3(0, y, 4.6f));
                yield return Player.Stick(Player.Right, Vector2.up, 0.5f);
                Assert.Less(Player.Head.z, 3.5f, "Teleport must not pass the locked door");
            }
        }

        [UnityTest]
        public IEnumerator Teleport_ThroughTheOpenDoor_EndsTheGame()
        {
            yield return OpenQuiz();
            yield return Answer();
            yield return Submit();
            yield return Until(() => Door.IsOpen, "door", 5);
            yield return Place(new Vector3(0, 0, 2.4f));
            yield return Player.Aim(Player.Right, Player.Head + new Vector3(0, -0.3f, 0.3f), new Vector3(0, 0.6f, 4.6f));
            yield return Player.Stick(Player.Right, Vector2.up, 0.5f);
            yield return Player.Settle(0.5f);
            Assert.IsTrue(Game.IsCompleted, "head at " + Player.Head);
        }
    }
}
