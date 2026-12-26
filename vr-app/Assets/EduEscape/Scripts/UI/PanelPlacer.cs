using UnityEngine;

namespace EduEscape
{
    /// <summary>
    /// Places a panel once at a comfortable reading distance. It does not follow the head afterwards,
    /// and it is kept inside the room so it never ends up in a wall.
    /// </summary>
    public static class PanelPlacer
    {
        public static void Place(Transform panel, Transform head, float distance, Bounds room)
        {
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward == Vector3.zero) forward = Vector3.forward;

            var position = Clamp(head.position + forward * distance, room);
            if (FlatDistance(position, head.position) < distance * 0.6f)   // facing a wall: use the open side
            {
                var toCentre = Vector3.ProjectOnPlane(room.center - head.position, Vector3.up);
                if (toCentre != Vector3.zero) position = Clamp(head.position + toCentre.normalized * distance, room);
            }
            position.y = Mathf.Clamp(head.position.y - 0.1f, 1.0f, 1.8f);

            panel.position = position;
            FaceHead(panel, head);
        }

        public static void FaceHead(Transform panel, Transform head)
        {
            var away = panel.position - head.position;
            if (away.sqrMagnitude > 0.0001f) panel.rotation = Quaternion.LookRotation(away, Vector3.up);
        }

        private static Vector3 Clamp(Vector3 p, Bounds b) =>
            new Vector3(Mathf.Clamp(p.x, b.min.x, b.max.x), p.y, Mathf.Clamp(p.z, b.min.z, b.max.z));

        private static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
