using System.Collections;
using UnityEngine;

namespace EduEscape
{
    /// <summary>Starts the game, connects the parts to the API, and ends the game when the player escapes.</summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private ContentService content;
        [SerializeField] private QuizController quiz;
        [SerializeField] private ExitZone exitZone;
        [SerializeField] private MessagePanel message;

        /// <summary>Set by automated tests before the scene loads, to run without a server.</summary>
        public static IEduEscapeApi ApiOverride { get; set; }

        public bool IsCompleted { get; private set; }

        private bool _connected;

#if UNITY_EDITOR || UNITY_STANDALONE
        // Lets a mouse press panel buttons (DesktopPlayer, XR simulator). Controllers do not need it.
        private void Awake()
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.WorldSpace && canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
                    canvas.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }
#endif

        private void OnEnable()
        {
            content.Changed += OnContentChanged;
            exitZone.PlayerEscaped += OnPlayerEscaped;
        }

        private void OnDisable()
        {
            content.Changed -= OnContentChanged;
            exitZone.PlayerEscaped -= OnPlayerEscaped;
        }

        private void Start() => StartCoroutine(Connect());

        private IEnumerator Connect()
        {
            message.Show("Connecting", "Loading the lab content...", null, null);
            var api = ApiOverride;
            if (api == null)
            {
                ApiConfig config = null;
                yield return ApiConfig.Load(c => config = c);
                if (config == null)
                {
                    message.Show("Setup needed", "The server address is missing or is not HTTPS (" + ApiConfig.FileName + ").",
                        "TRY AGAIN", () => StartCoroutine(Connect()));
                    yield break;
                }
                api = new ApiClient(config);
            }
            content.Initialize(api);
            quiz.Initialize(api);
            content.Load();
        }

        private void OnContentChanged()
        {
            if (_connected || IsCompleted) return;   // later refreshes are shown by the information panel
            if (content.State == LoadState.Ready)
            {
                _connected = true;
                message.Hide();
            }
            else if (content.State == LoadState.Failed)
                message.Show("Connection problem", content.ErrorMessage, "TRY AGAIN", content.Load);
            else
                message.Show("Connecting", "Loading the lab content...", null, null);
        }

        private void OnPlayerEscaped()
        {
            IsCompleted = true;   // nothing is stored (BR-16)
            message.Show("You escaped!", "Well done. You know your networking devices.", "END GAME", EndGame);
        }

        private static void EndGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
