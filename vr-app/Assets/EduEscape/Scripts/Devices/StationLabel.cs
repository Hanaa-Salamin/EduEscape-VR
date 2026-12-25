using TMPro;
using UnityEngine;

namespace EduEscape
{
    /// <summary>Shows the device name from the backend on the sign of its station.</summary>
    public class StationLabel : MonoBehaviour
    {
        [SerializeField] private ContentService content;
        [SerializeField] private NetworkDevice device;
        [SerializeField] private TMP_Text label;

        private void OnEnable() { content.Changed += Refresh; Refresh(); }
        private void OnDisable() => content.Changed -= Refresh;

        private void Refresh() => label.text = content.Find(device.ComponentName)?.name ?? "...";
    }
}
