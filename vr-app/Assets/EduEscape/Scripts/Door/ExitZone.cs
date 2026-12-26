using System;
using UnityEngine;

namespace EduEscape
{
    /// <summary>The space behind the exit door. Reaching it through the open door ends the game (BR-15).</summary>
    public class ExitZone : MonoBehaviour
    {
        [SerializeField] private ExitDoor door;
        [SerializeField] private BoxCollider zone;

        private bool _done;

        public event Action PlayerEscaped;

        private void Update()
        {
            var head = Camera.main;
            if (_done || !door.IsOpen || head == null || !zone.bounds.Contains(head.transform.position)) return;
            _done = true;
            PlayerEscaped?.Invoke();
        }
    }
}
