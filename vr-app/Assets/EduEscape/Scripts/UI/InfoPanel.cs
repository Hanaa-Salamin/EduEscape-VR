using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EduEscape
{
    /// <summary>Shows the name, description and function of a device (FR-05).</summary>
    public class InfoPanel : MonoBehaviour
    {
        [SerializeField] private GameObject visual;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text function;
        [SerializeField] private TMP_Text status;
        [SerializeField] private GameObject contentGroup;
        [SerializeField] private Button refreshButton;
        [SerializeField] private TMP_Text refreshLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Bounds room = new Bounds(new Vector3(0, 1.5f, 0), new Vector3(8, 3, 6));

        public bool IsOpen => visual.activeSelf;
        public string Title => title.text;
        public string Description => description.text;
        public string Function => function.text;
        public string Status => status.text;
        public Button CloseButton => closeButton;

        public event Action RefreshClicked;
        public event Action CloseClicked;

        private void Awake()
        {
            refreshButton.onClick.AddListener(() => RefreshClicked?.Invoke());
            closeButton.onClick.AddListener(() => CloseClicked?.Invoke());
            visual.SetActive(false);
        }

        public void Open()
        {
            if (Camera.main != null) PanelPlacer.Place(transform, Camera.main.transform, 1.3f, room);
            visual.SetActive(true);
        }

        public void Close() => visual.SetActive(false);

        public void ShowComponent(ComponentDto c)
        {
            title.text = c.name;
            description.text = c.description;
            function.text = c.function;
            Show(true, "", "REFRESH", true);
        }

        public void ShowLoading()
        {
            title.text = "Loading";
            Show(false, "Getting the latest information...", "REFRESH", false);
        }

        public void ShowError(string message)
        {
            title.text = "Connection problem";
            Show(false, message, "TRY AGAIN", true);
        }

        private void Show(bool hasContent, string statusText, string buttonText, bool canRefresh)
        {
            contentGroup.SetActive(hasContent);
            status.text = statusText;
            refreshLabel.text = buttonText;
            refreshButton.interactable = canRefresh;
        }
    }
}
