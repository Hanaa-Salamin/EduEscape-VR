using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EduEscape
{
    /// <summary>A short message with one optional button (loading, connection error, end of the game).</summary>
    public class MessagePanel : MonoBehaviour
    {
        [SerializeField] private GameObject visual;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text buttonLabel;
        [SerializeField] private Bounds room = new Bounds(new Vector3(0, 1.5f, 1.4f), new Vector3(8, 3, 9));

        private Action _action;

        public bool IsVisible => visual.activeSelf;
        public string Title => title.text;
        public Button Button => button;

        private void Awake() => button.onClick.AddListener(() => _action?.Invoke());

        public void Show(string titleText, string bodyText, string buttonText, Action action)
        {
            if (!visual.activeSelf && Camera.main != null) PanelPlacer.Place(transform, Camera.main.transform, 1.4f, room);
            title.text = titleText;
            body.text = bodyText;
            _action = action;
            button.gameObject.SetActive(action != null);
            buttonLabel.text = buttonText ?? "";
            visual.SetActive(true);
        }

        public void Hide() => visual.SetActive(false);
    }
}
