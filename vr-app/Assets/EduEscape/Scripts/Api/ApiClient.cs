using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace EduEscape
{
    /// <summary>
    /// Talks to the backend over HTTPS with coroutines, so the main thread never waits.
    /// Every reply is checked; anything unexpected becomes an error, never a success.
    /// </summary>
    public class ApiClient : IEduEscapeApi
    {
        private const string Unreachable = "Cannot reach the server. Check the connection and try again.";
        private const string Unexpected = "The server sent an unexpected answer. Please try again.";

        private readonly ApiConfig _config;

        public ApiClient(ApiConfig config) => _config = config;

        public IEnumerator GetComponents(Action<ApiResult<ComponentDto[]>> done) =>
            Send(UnityWebRequest.Get(_config.BaseUrl + "/components"), JsonArray<ComponentDto>, ResponseValidator.IsValid, done);

        public IEnumerator GetQuestions(Action<ApiResult<QuestionDto[]>> done) =>
            Send(UnityWebRequest.Get(_config.BaseUrl + "/questions"), JsonArray<QuestionDto>, ResponseValidator.IsValid, done);

        public IEnumerator EvaluateQuiz(EvaluateRequest body, Action<ApiResult<EvaluateResponse>> done)
        {
            var request = new UnityWebRequest(_config.BaseUrl + "/quiz/evaluate", UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body))),
                downloadHandler = new DownloadHandlerBuffer()
            };
            request.SetRequestHeader("Content-Type", "application/json");
            return Send(request, JsonUtility.FromJson<EvaluateResponse>, r => ResponseValidator.IsValid(r, body.answers.Length), done);
        }

        private IEnumerator Send<T>(UnityWebRequest request, Func<string, T> parse, Func<T, bool> isValid, Action<ApiResult<T>> done)
        {
            using (request)
            {
                request.timeout = _config.timeoutSeconds;
                if (!string.IsNullOrEmpty(_config.certificateSha256))
                    request.certificateHandler = new PinnedCertificateHandler(_config.certificateSha256);

                yield return request.SendWebRequest();
                done(ToResult(request.result, request.responseCode, request.downloadHandler?.text, parse, isValid));
            }
        }

        public static ApiResult<T> ToResult<T>(UnityWebRequest.Result result, long status, string body,
            Func<string, T> parse, Func<T, bool> isValid)
        {
            if (result == UnityWebRequest.Result.ConnectionError || result == UnityWebRequest.Result.DataProcessingError)
                return ApiResult<T>.Fail(ApiError.Network, Unreachable);

            if (status != 200)
            {
                var message = ErrorMessage(body);
                if (status == 409) return ApiResult<T>.Fail(ApiError.ContentChanged, message ?? "The quiz content has changed. Please reload the quiz.");
                if (status >= 400 && status < 500) return ApiResult<T>.Fail(ApiError.Rejected, message ?? "The request was not accepted.");
                return ApiResult<T>.Fail(ApiError.Server, "The server has a problem. Please try again.");
            }

            try
            {
                var value = parse(body);
                if (value != null && isValid(value)) return ApiResult<T>.Success(value);
            }
            catch (ArgumentException) { /* not JSON */ }
            return ApiResult<T>.Fail(ApiError.InvalidResponse, Unexpected);
        }

        // JsonUtility cannot read a JSON array at the top level, so it is wrapped in an object first.
        public static T[] JsonArray<T>(string json) => JsonUtility.FromJson<Wrapper<T>>("{\"items\":" + json + "}")?.items;

        [Serializable] private class Wrapper<T> { public T[] items; }

        private static string ErrorMessage(string body)
        {
            try
            {
                var message = JsonUtility.FromJson<ErrorResponse>(body)?.error?.message;
                return string.IsNullOrWhiteSpace(message) ? null : message;
            }
            catch (ArgumentException) { return null; }
        }
    }
}
