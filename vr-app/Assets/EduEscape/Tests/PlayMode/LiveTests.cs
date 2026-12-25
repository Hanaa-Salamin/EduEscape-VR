using System;
using System.Collections;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TestTools;

namespace EduEscape.Tests
{
    /// <summary>
    /// End to end: real scene, real HTTPS, real backend and database.
    /// Runs only with scripts/run-unity-tests.ps1 -Live, which passes the administrator login in environment variables.
    /// </summary>
    [Category("Live")]
    public class LiveTests : LabTest
    {
        [Serializable] private class Login { public string username, password; }
        [Serializable] private class Token { public string accessToken; }
        [Serializable] private class ComponentUpdate { public string description, function; }
        [Serializable] private class AdminOption { public int optionId; public string text; public bool isCorrect; }
        [Serializable] private class AdminQuestion { public int questionId; public string questionText; public AdminOption[] options; }

        private ApiConfig _config;
        private string _token, _body;
        private ComponentDto _toRestore;

        protected override IEduEscapeApi CreateApi() => null;   // the game reads api-config.json itself

        protected override void BeforeLoad()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EDUESCAPE_ADMIN_PASSWORD")))
                Assert.Ignore("Live tests need the running backend: scripts/run-unity-tests.ps1 -Live");
        }

        private IEnumerator Admin(string method, string path, object body)
        {
            if (_config == null) yield return ApiConfig.Load(c => _config = c);
            using var request = new UnityWebRequest(_config.BaseUrl + path, method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 10 };
            request.certificateHandler = new PinnedCertificateHandler(_config.certificateSha256);
            if (body != null) request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
            request.SetRequestHeader("Content-Type", "application/json");
            if (_token != null) request.SetRequestHeader("Authorization", "Bearer " + _token);
            yield return request.SendWebRequest();
            Assert.AreEqual(200, request.responseCode, method + " " + path);
            _body = request.downloadHandler.text;
        }

        private IEnumerator SignIn()
        {
            yield return Admin("POST", "/admin/login", new Login
            {
                username = Environment.GetEnvironmentVariable("EDUESCAPE_ADMIN_USERNAME"),
                password = Environment.GetEnvironmentVariable("EDUESCAPE_ADMIN_PASSWORD")
            });
            _token = JsonUtility.FromJson<Token>(_body).accessToken;
        }

        private IEnumerator SaveComponent(ComponentDto c, string description) =>
            Admin("PUT", "/components/" + c.componentId, new ComponentUpdate { description = description, function = c.function });

        /// <summary>Answers with the correct options known to the administrator, except one question.</summary>
        private IEnumerator AnswerFrom(AdminQuestion[] key, int wrong = -1)
        {
            for (var i = 0; i < 5; i++)
            {
                var question = Quiz.Session.Questions[i];
                var correct = key.Single(k => k.questionId == question.questionId).options.Single(o => o.isCorrect).optionId;
                var index = Array.FindIndex(question.options, o => (o.optionId == correct) == (i != wrong));
                Screen.OptionButtons[index].onClick.Invoke();
                if (i < 4) Screen.NextButton.onClick.Invoke();
                yield return null;
            }
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            if (_toRestore != null) yield return SaveComponent(_toRestore, _toRestore.description);
            _toRestore = null;
        }

        [UnityTest]
        public IEnumerator AdminUpdate_AppearsInTheLab_ThenFailRetryPassOpensTheDoor()
        {
            yield return ContentLoaded();
            yield return SignIn();
            var original = Content.Find("Router");
            var changed = original.description + " (updated " + Guid.NewGuid().ToString("N").Substring(0, 6) + ")";
            _toRestore = original;
            yield return SaveComponent(original, changed);

            yield return Hold(Device("Router"));
            Info.Button.onClick.Invoke();
            Assert.AreEqual(original.description, Panel.Description);
            Content.Load();
            yield return Until(() => Panel.Description == changed, "updated text in VR");

            yield return SaveComponent(original, original.description);
            _toRestore = null;
            Content.Load();
            yield return Until(() => Panel.Description == original.description, "restored text in VR");
            yield return LetGo();

            yield return Admin("GET", "/admin/questions", null);
            var key = ApiClient.JsonArray<AdminQuestion>(_body);
            yield return OpenQuiz();
            yield return AnswerFrom(key, wrong: 2);
            yield return Submit();
            Assert.AreEqual(QuizState.Failed, Quiz.State);
            Assert.AreEqual("4/5", Screen.ScoreText);
            AssertLocked();

            Screen.ActionButton.onClick.Invoke();
            yield return AnswerFrom(key);
            yield return Submit();
            Assert.AreEqual("PASS", Screen.TitleText);
            yield return Until(() => Door.IsOpen, "door");
        }

        [UnityTest]
        public IEnumerator QuestionSavedDuringTheQuiz_IsReportedAndReloaded()
        {
            yield return ContentLoaded();
            yield return SignIn();
            yield return Admin("GET", "/admin/questions", null);
            var key = ApiClient.JsonArray<AdminQuestion>(_body);
            yield return OpenQuiz();
            var before = Quiz.Session.Questions[0].contentVersion;
            yield return AnswerFrom(key);
            // Saving the same text raises only the version, so nothing has to be restored.
            var first = key.Single(k => k.questionId == Quiz.Session.Questions[0].questionId);
            yield return Admin("PUT", "/questions/" + first.questionId, first);
            yield return Submit();
            Assert.AreEqual(QuizState.ContentChanged, Quiz.State);
            AssertLocked();

            Screen.ActionButton.onClick.Invoke();
            yield return Until(() => Quiz.State == QuizState.Answering, "reload");
            Assert.Greater(Quiz.Session.Questions[0].contentVersion, before);
            yield return AnswerFrom(key);
            yield return Submit();
            Assert.AreEqual(QuizState.Passed, Quiz.State);
        }

        [UnityTest]
        public IEnumerator WrongCertificateOrNoServer_IsANetworkError()
        {
            yield return ApiConfig.Load(c => _config = c);
            var wrongPin = new ApiConfig { editorBaseUrl = _config.editorBaseUrl, certificateSha256 = new string('A', 64), timeoutSeconds = 5 };
            var noServer = new ApiConfig { editorBaseUrl = "https://localhost:9/api/v1", certificateSha256 = _config.certificateSha256, timeoutSeconds = 5 };
            foreach (var config in new[] { wrongPin, noServer })
            {
                ApiResult<ComponentDto[]> result = null;
                yield return new ApiClient(config).GetComponents(r => result = r);
                Assert.AreEqual(ApiError.Network, result.Error);
            }
        }
    }
}
