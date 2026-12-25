using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EduEscape
{
    /// <summary>
    /// Shared by all five devices. Reports when the device is held, and brings it back to its
    /// stand if it is dropped on the floor or leaves the room, so it can never be lost.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class NetworkDevice : MonoBehaviour
    {
        [Tooltip("Must be the component name used by the backend. Names cannot be changed in the admin panel.")]
        [SerializeField] private string componentName;
        [SerializeField] private Bounds roomBounds = new Bounds(new Vector3(0, 1.5f, 0), new Vector3(9, 3, 7));
        [SerializeField] private float floorHeight = 0.3f;
        [SerializeField] private float returnDelay = 3f;
        [SerializeField] private float snapDistance = 0.25f;

        private XRGrabInteractable _grab;
        private Rigidbody _body;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private float _lostTime;

        public string ComponentName => componentName;
        public bool IsHeld => _grab != null && _grab.isSelected;

        public event Action<NetworkDevice> Grabbed;
        public event Action<NetworkDevice> Released;

        private void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            _body = GetComponent<Rigidbody>();
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            _body.isKinematic = true;      // rests on its stand until it is grabbed
            _grab.selectEntered.AddListener(OnGrabbed);
            _grab.selectExited.AddListener(OnReleased);
        }

        private void OnGrabbed(SelectEnterEventArgs _)
        {
            _lostTime = 0;
            Grabbed?.Invoke(this);
        }

        private void OnReleased(SelectExitEventArgs _)
        {
            if (_grab.isSelected) return;                    // still in the other hand
            if (Vector3.Distance(transform.position, _homePosition) < snapDistance) ReturnHome();
            else _body.isKinematic = false;                  // falls normally
            Released?.Invoke(this);
        }

        private void Update()
        {
            if (IsHeld || _body.isKinematic) return;
            if (!roomBounds.Contains(transform.position)) { ReturnHome(); return; }
            _lostTime = transform.position.y < floorHeight ? _lostTime + Time.deltaTime : 0;
            if (_lostTime >= returnDelay) ReturnHome();
        }

        public void ReturnHome()
        {
            _lostTime = 0;
            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
                _body.isKinematic = true;
            }
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
        }
    }
}
