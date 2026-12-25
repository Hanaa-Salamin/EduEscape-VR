using System;
using UnityEngine;
using UnityEngine.UI;

namespace EduEscape
{
    /// <summary>The information button that floats beneath the held device (FR-04).</summary>
    public class InfoButton : MonoBehaviour
    {
        [SerializeField] private GameObject visual;
        [SerializeField] private Button button;
        [SerializeField] private float offset = 0.2f;

        private const float Clearance = 0.15f;
        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private Transform _target;

        public bool IsVisible => visual.activeSelf;
        public Button Button => button;
        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
            visual.SetActive(false);
        }

        /// <summary>Shows the button under the target, or hides it when the target is null.</summary>
        public void Follow(Transform target)
        {
            _target = target;
            visual.SetActive(target != null);
            LateUpdate();
        }

        private void LateUpdate()
        {
            var head = Camera.main;
            if (_target == null || head == null) return;
            transform.position = InFrontOfObstacles(head.transform.position, _target.position + Vector3.down * offset);
            PanelPlacer.FaceHead(transform, head.transform);
        }

        /// <summary>A device held just above its desk would put the button inside the desk, so it is moved towards the player.</summary>
        private Vector3 InFrontOfObstacles(Vector3 eye, Vector3 position)
        {
            var direction = position - eye;
            var count = Physics.RaycastNonAlloc(eye, direction.normalized, _hits, direction.magnitude + Clearance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var distance = direction.magnitude;
            for (var i = 0; i < count; i++)
                if (_hits[i].rigidbody == null && !(_hits[i].collider is CharacterController))   // devices do not hide it
                    distance = Mathf.Min(distance, Mathf.Max(_hits[i].distance - Clearance, 0.3f));
            return eye + direction.normalized * distance;
        }
    }
}
