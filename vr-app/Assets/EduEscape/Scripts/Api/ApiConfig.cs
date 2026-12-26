using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace EduEscape
{
    /// <summary>
    /// Connection settings, read from StreamingAssets/api-config.json (created by scripts/configure-unity-api.ps1).
    /// A copy placed in Application.persistentDataPath wins, so a headset can be pointed at another
    /// computer without rebuilding the app.
    /// </summary>
    [Serializable]
    public class ApiConfig
    {
        public const string FileName = "api-config.json";

        public string editorBaseUrl;       // Unity Editor and Windows program, on the computer that runs the server
        public string deviceBaseUrl;       // Meta Quest: "localhost" there is the headset itself, so use the computer's LAN address
        public string certificateSha256;   // the only self-signed certificate that is trusted; empty = normal certificate rules
        public int timeoutSeconds = 10;

        public string BaseUrl => (Application.isMobilePlatform ? deviceBaseUrl : editorBaseUrl)?.TrimEnd('/');

        /// <summary>Returns null when the text is not a usable configuration. Only HTTPS is accepted (NFR-08).</summary>
        public static ApiConfig Parse(string json)
        {
            ApiConfig config;
            try { config = JsonUtility.FromJson<ApiConfig>(json); }
            catch (ArgumentException) { return null; }
            if (config == null || !IsHttps(config.BaseUrl)) return null;
            config.timeoutSeconds = Mathf.Clamp(config.timeoutSeconds, 2, 60);
            return config;
        }

        private static bool IsHttps(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

        public static IEnumerator Load(Action<ApiConfig> done)
        {
            var overridePath = Path.Combine(Application.persistentDataPath, FileName);
            if (File.Exists(overridePath))
            {
                done(Parse(File.ReadAllText(overridePath)));
                yield break;
            }

            var path = Path.Combine(Application.streamingAssetsPath, FileName);
            if (!path.Contains("://"))
            {
                done(File.Exists(path) ? Parse(File.ReadAllText(path)) : null);
                yield break;
            }

            // On Android the file is inside the APK and can only be read with UnityWebRequest.
            using var request = UnityWebRequest.Get(path);
            yield return request.SendWebRequest();
            done(request.result == UnityWebRequest.Result.Success ? Parse(request.downloadHandler.text) : null);
        }
    }
}
