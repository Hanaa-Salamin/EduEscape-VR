using System.Collections.Generic;
using UnityEngine;

namespace EduEscape
{
    /// <summary>
    /// One controller for all devices: shows the information button under the held device (BR-03)
    /// and opens the information panel when the button is selected (BR-04).
    /// </summary>
    public class DeviceInfoController : MonoBehaviour
    {
        [SerializeField] private ContentService content;
        [SerializeField] private NetworkDevice[] devices;
        [SerializeField] private InfoButton button;
        [SerializeField] private InfoPanel panel;

        private readonly List<NetworkDevice> _held = new List<NetworkDevice>();
        private NetworkDevice _shown;

        private void OnEnable()
        {
            foreach (var d in devices) { d.Grabbed += OnGrabbed; d.Released += OnReleased; }
            button.Clicked += OnButtonClicked;
            panel.CloseClicked += Close;
            panel.RefreshClicked += content.Load;
            content.Changed += ShowContent;
        }

        private void OnDisable()
        {
            foreach (var d in devices) { d.Grabbed -= OnGrabbed; d.Released -= OnReleased; }
            button.Clicked -= OnButtonClicked;
            panel.CloseClicked -= Close;
            panel.RefreshClicked -= content.Load;
            content.Changed -= ShowContent;
        }

        private void OnGrabbed(NetworkDevice device)
        {
            _held.Remove(device);
            _held.Add(device);
            button.Follow(device.transform);
        }

        private void OnReleased(NetworkDevice device)
        {
            _held.Remove(device);
            button.Follow(_held.Count > 0 ? _held[_held.Count - 1].transform : null);
        }

        private void OnButtonClicked()
        {
            if (_held.Count == 0) return;
            _shown = _held[_held.Count - 1];
            panel.Open();
            if (content.State == LoadState.NotLoaded || content.State == LoadState.Failed) content.Load();
            ShowContent();
        }

        private void Close()
        {
            _shown = null;
            panel.Close();
        }

        private void ShowContent()
        {
            if (_shown == null) return;
            switch (content.State)
            {
                case LoadState.Ready:
                    var c = content.Find(_shown.ComponentName);
                    if (c != null) panel.ShowComponent(c);
                    else panel.ShowError("No information was found for this device.");
                    break;
                case LoadState.Failed: panel.ShowError(content.ErrorMessage); break;
                default: panel.ShowLoading(); break;
            }
        }
    }
}
