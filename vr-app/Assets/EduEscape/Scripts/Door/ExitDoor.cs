using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EduEscape
{
    /// <summary>
    /// Sliding exit door. It starts locked and has exactly one way to unlock: the quiz "Passed" event.
    /// Any error leaves it locked (NFR-07).
    /// </summary>
    public class ExitDoor : MonoBehaviour
    {
        [SerializeField] private QuizController quiz;
        [SerializeField] private XRSimpleInteractable interactable;
        [SerializeField] private Transform leftLeaf;
        [SerializeField] private Transform rightLeaf;
        [SerializeField] private Collider blocker;           // closes the whole doorway while locked
        [SerializeField] private GameObject exitFloor;       // teleport target behind the door, off while locked
        [SerializeField] private Renderer[] indicators;
        [SerializeField] private Material lockedMaterial;
        [SerializeField] private Material unlockedMaterial;
        [SerializeField] private TMPro.TMP_Text statusText;
        [SerializeField] private float slideDistance = 0.62f;
        [SerializeField] private float openSeconds = 1.6f;

        public bool IsUnlocked { get; private set; }
        public bool IsOpen { get; private set; }

        private void Awake() => ShowState();

        private void OnEnable()
        {
            interactable.selectEntered.AddListener(OnSelected);
            quiz.Passed += Unlock;
        }

        private void OnDisable()
        {
            interactable.selectEntered.RemoveListener(OnSelected);
            quiz.Passed -= Unlock;
        }

        private void OnSelected(SelectEnterEventArgs _)
        {
            if (!IsUnlocked) quiz.Open();
        }

        private void Unlock()
        {
            if (IsUnlocked) return;
            IsUnlocked = true;
            ShowState();
            StartCoroutine(Slide());
        }

        private IEnumerator Slide()
        {
            Vector3 left = leftLeaf.localPosition, right = rightLeaf.localPosition;
            for (var t = 0f; t < 1f; t += Time.deltaTime / openSeconds)
            {
                var offset = Vector3.right * (slideDistance * Mathf.SmoothStep(0, 1, t));
                leftLeaf.localPosition = left - offset;
                rightLeaf.localPosition = right + offset;
                yield return null;
            }
            leftLeaf.localPosition = left - Vector3.right * slideDistance;
            rightLeaf.localPosition = right + Vector3.right * slideDistance;
            blocker.enabled = false;
            exitFloor.SetActive(true);
            IsOpen = true;
        }

        private void ShowState()
        {
            blocker.enabled = !IsUnlocked || !IsOpen;
            exitFloor.SetActive(IsOpen);
            foreach (var r in indicators) r.sharedMaterial = IsUnlocked ? unlockedMaterial : lockedMaterial;
            statusText.text = IsUnlocked ? "UNLOCKED" : "LOCKED";
        }
    }
}
