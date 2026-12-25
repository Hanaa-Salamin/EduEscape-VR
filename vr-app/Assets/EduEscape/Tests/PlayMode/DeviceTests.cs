using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace EduEscape.Tests
{
    public class DeviceTests : LabTest
    {
        [UnityTest]
        public IEnumerator Room_HasFiveDevicesWithNamesFromTheApi()
        {
            yield return ContentLoaded();
            CollectionAssert.AreEquivalent(FakeApi.Names, Devices.Select(d => d.ComponentName));
            var labels = Object.FindObjectsByType<StationLabel>(FindObjectsSortMode.None).Select(l => l.GetComponent<TMP_Text>().text);
            CollectionAssert.AreEquivalent(FakeApi.Names, labels);
            Assert.IsFalse(Message.IsVisible);
        }

        [UnityTest]
        public IEnumerator HeldDevice_ShowsButtonBelow_AndItsOwnInformation([ValueSource(typeof(FakeApi), nameof(FakeApi.Names))] string name)
        {
            yield return ContentLoaded();
            Assert.IsFalse(Info.IsVisible);
            Assert.IsFalse(Panel.IsOpen);

            var device = Device(name);
            yield return Hold(device);
            Assert.IsTrue(device.IsHeld);
            Assert.IsTrue(Info.IsVisible);
            Assert.Less(Info.transform.position.y, device.transform.position.y, "The button must be beneath the device");
            Assert.IsFalse(Panel.IsOpen, "Information appears only after the button is selected (BR-04)");

            Info.Button.onClick.Invoke();
            yield return null;
            Assert.IsTrue(Panel.IsOpen);
            Assert.AreEqual(name, Panel.Title);
            Assert.AreEqual(name + " description first", Panel.Description);
            Assert.AreEqual(name + " function first", Panel.Function);

            yield return LetGo();
            Assert.IsFalse(device.IsHeld);
            Assert.IsFalse(Info.IsVisible);
        }

        [UnityTest]
        public IEnumerator Refresh_ShowsContentChangedByTheAdmin()
        {
            yield return ContentLoaded();
            yield return Hold(Device("Switch"));
            Info.Button.onClick.Invoke();
            Api.Edition = "second";
            Content.Load();
            yield return Until(() => Panel.Description == "Switch description second", "new content");
        }

        [UnityTest]
        public IEnumerator ApiError_ShowsRetryInsideThePanel()
        {
            yield return ContentLoaded();
            yield return Hold(Device("Router"));
            Info.Button.onClick.Invoke();
            Api.ComponentsError = ApiError.Network;
            Content.Load();
            yield return Until(() => Content.State == LoadState.Failed, "failure");
            StringAssert.Contains("Network", Panel.Status);
            Api.ComponentsError = ApiError.None;
            Content.Load();
            yield return Until(() => Panel.Title == "Router", "recovery");
        }

        [UnityTest]
        public IEnumerator DroppedDevice_FallsAndReturnsToItsStand()
        {
            var device = Device("Router");
            var home = device.transform.position;
            yield return Hold(device);
            yield return MoveHand(new Vector3(0, 1.3f, -0.8f));
            Assert.Less(Vector3.Distance(device.transform.position, new Vector3(0, 1.3f, -0.8f)), 0.15f, "The device follows the hand");
            yield return LetGo();
            yield return Until(() => device.transform.position.y < 0.3f, "fall to the floor", 4);
            Assert.Greater(device.transform.position.y, -0.05f, "It must not fall through the floor");
            yield return Until(() => Vector3.Distance(device.transform.position, home) < 0.01f, "return", 6);
        }

        [UnityTest]
        public IEnumerator DeviceOutsideTheRoom_ReturnsAtOnce()
        {
            var device = Device("Switch");
            var home = device.transform.position;
            yield return Hold(device);
            yield return LetGo();
            device.GetComponent<Rigidbody>().isKinematic = false;
            device.transform.position = new Vector3(30, 1, 0);
            yield return Until(() => Vector3.Distance(device.transform.position, home) < 0.01f, "return", 2);
        }

        [UnityTest]
        public IEnumerator Camera_NeverMovesWithoutThePlayer()
        {
            yield return ContentLoaded();
            var position = Player.Head;
            var rotation = Origin.Camera.transform.rotation;
            yield return Hold(Device("Router"));
            Info.Button.onClick.Invoke();
            yield return OpenQuiz();
            yield return Answer();
            yield return Submit();
            yield return Until(() => Door.IsOpen, "door");
            Assert.Less(Vector3.Distance(position, Player.Head), 0.01f);
            Assert.Less(Quaternion.Angle(rotation, Origin.Camera.transform.rotation), 0.1f);
        }
    }

    public class StartupErrorTests : LabTest
    {
        protected override void BeforeLoad() => Api.ComponentsError = ApiError.Network;

        [UnityTest]
        public IEnumerator NoServer_ShowsErrorAndTryAgainWorks()
        {
            yield return Until(() => Message.Title == "Connection problem", "error message");
            Assert.IsTrue(Message.Button.gameObject.activeInHierarchy);
            AssertLocked();
            Api.ComponentsError = ApiError.None;
            Message.Button.onClick.Invoke();
            yield return ContentLoaded();
            Assert.IsFalse(Message.IsVisible);
        }
    }
}
