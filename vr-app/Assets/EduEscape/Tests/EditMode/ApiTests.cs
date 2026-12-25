using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static UnityEngine.Networking.UnityWebRequest.Result;

namespace EduEscape.Tests
{
    public class ApiTests
    {
        private const string Good = "{\"score\":5,\"totalQuestions\":5,\"passed\":true}";

        private static ApiResult<EvaluateResponse> Reply(UnityEngine.Networking.UnityWebRequest.Result result, long status, string body) =>
            ApiClient.ToResult(result, status, body, JsonUtility.FromJson<EvaluateResponse>, r => ResponseValidator.IsValid(r, 5));

        [Test]
        public void ValidReply_IsAccepted()
        {
            var r = Reply(Success, 200, Good);
            Assert.IsTrue(r.Ok);
            Assert.IsTrue(r.Value.passed);
        }

        [TestCase(ConnectionError, 0, null, ApiError.Network)]
        [TestCase(ConnectionError, 200, Good, ApiError.Network)]
        [TestCase(DataProcessingError, 200, Good, ApiError.Network)]
        [TestCase(ProtocolError, 400, "{\"error\":{\"code\":\"X\",\"message\":\"m\"}}", ApiError.Rejected)]
        [TestCase(ProtocolError, 409, "{\"error\":{\"code\":\"X\",\"message\":\"m\"}}", ApiError.ContentChanged)]
        [TestCase(ProtocolError, 500, Good, ApiError.Server)]
        [TestCase(ProtocolError, 502, "<html>", ApiError.Server)]
        [TestCase(Success, 204, "", ApiError.Server)]
        [TestCase(Success, 200, "", ApiError.InvalidResponse)]
        [TestCase(Success, 200, "not json", ApiError.InvalidResponse)]
        [TestCase(Success, 200, "{}", ApiError.InvalidResponse)]
        [TestCase(Success, 200, "{\"passed\":true}", ApiError.InvalidResponse)]
        [TestCase(Success, 200, "{\"score\":4,\"totalQuestions\":5,\"passed\":true}", ApiError.InvalidResponse)]
        [TestCase(Success, 200, "{\"score\":1,\"totalQuestions\":1,\"passed\":true}", ApiError.InvalidResponse)]
        public void AnythingElse_IsAnErrorAndNeverAPass(UnityEngine.Networking.UnityWebRequest.Result result, long status, string body, ApiError expected)
        {
            var r = Reply(result, status, body);
            Assert.AreEqual(expected, r.Error);
            Assert.IsNull(r.Value);
            Assert.IsNotEmpty(r.Message);
        }

        [Test]
        public void ServerMessage_IsShownForConflict() =>
            Assert.AreEqual("Reload please", Reply(ProtocolError, 409, "{\"error\":{\"code\":\"C\",\"message\":\"Reload please\"}}").Message);

        [Test]
        public void JsonArray_ReadsTheBackendFormat()
        {
            var q = ApiClient.JsonArray<QuestionDto>("[{\"questionId\":3,\"componentId\":1,\"contentVersion\":7,\"questionText\":\"Q?\",\"options\":[{\"optionId\":9,\"text\":\"A\"}]}]");
            Assert.AreEqual(1, q.Length);
            Assert.AreEqual(7, q[0].contentVersion);
            Assert.AreEqual(9, q[0].options[0].optionId);
        }

        [Test]
        public void Components_MustBeExactlyFiveAndComplete()
        {
            var five = Enumerable.Range(1, 5).Select(i => new ComponentDto { componentId = i, name = "N" + i, description = "d", function = "f" }).ToArray();
            Assert.IsTrue(ResponseValidator.IsValid(five));
            Assert.IsFalse(ResponseValidator.IsValid(five.Take(4).ToArray()));
            Assert.IsFalse(ResponseValidator.IsValid((ComponentDto[])null));
            five[2].function = " ";
            Assert.IsFalse(ResponseValidator.IsValid(five));
        }

        [Test]
        public void Questions_MustBeFiveWithFourOptions()
        {
            Assert.IsTrue(ResponseValidator.IsValid(QuizSessionTests.Questions()));
            Assert.IsFalse(ResponseValidator.IsValid(QuizSessionTests.Questions().Take(4).ToArray()));
            var three = QuizSessionTests.Questions();
            three[1].options = three[1].options.Take(3).ToArray();
            Assert.IsFalse(ResponseValidator.IsValid(three));
            var twice = QuizSessionTests.Questions();
            twice[1].questionId = twice[0].questionId;
            Assert.IsFalse(ResponseValidator.IsValid(twice));
        }

        [Test]
        public void Certificate_OnlyThePinnedOneIsTrusted()
        {
            var data = System.Text.Encoding.ASCII.GetBytes("abc");
            const string sha = "ba7816bf 8f01cfea 414140de 5dae2223 b00361a3 96177a9c b410ff61 f20015ad";
            var fingerprint = sha.Replace(" ", "");
            Assert.IsTrue(PinnedCertificateHandler.Matches(data, fingerprint));
            Assert.IsFalse(PinnedCertificateHandler.Matches(new byte[] { 1 }, fingerprint));
            Assert.IsFalse(PinnedCertificateHandler.Matches(data, ""));
            Assert.IsFalse(PinnedCertificateHandler.Matches(null, fingerprint));
        }

        [TestCase("{\"editorBaseUrl\":\"http://localhost:8080/api/v1\"}")]   // not encrypted
        [TestCase("{\"editorBaseUrl\":\"\"}")]
        [TestCase("{}")]
        [TestCase("broken")]
        public void Config_WithoutHttpsAddress_IsRefused(string json) => Assert.IsNull(ApiConfig.Parse(json));

        [Test]
        public void Config_IsReadAndLimited()
        {
            var c = ApiConfig.Parse("{\"editorBaseUrl\":\"https://localhost:8443/api/v1/\",\"timeoutSeconds\":999}");
            Assert.AreEqual("https://localhost:8443/api/v1", c.BaseUrl);
            Assert.AreEqual(60, c.timeoutSeconds);
        }
    }
}
