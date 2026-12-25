using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.XR.Management;

namespace EduEscape.EditorTools
{
    /// <summary>Checks, preview pictures and the Android build. All can run from the menu or in batch mode.</summary>
    public static class LabTools
    {
        [MenuItem("EduEscape/3. Validate Scene")]
        public static void Validate()
        {
            var scene = EditorSceneManager.OpenScene(LabSceneBuilder.ScenePath, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToArray();
            var problems = all.Where(g => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g) > 0).Select(g => "Missing script: " + g.name).ToList();

            foreach (var behaviour in all.SelectMany(g => g.GetComponents<MonoBehaviour>()).Where(b => b != null && b.GetType().Namespace == "EduEscape"))
            {
                var p = new SerializedObject(behaviour).GetIterator();
                while (p.NextVisible(true))
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null)
                        problems.Add($"Unassigned: {behaviour.name} / {behaviour.GetType().Name}.{p.propertyPath}");
            }
            foreach (var r in all.Select(g => g.GetComponent<MeshRenderer>()).Where(r => r != null && r.enabled && r.sharedMaterials.Any(m => m == null)))
                if (r.GetComponent<TMPro.TMP_Text>() == null) problems.Add("Missing material: " + r.name);
            if (Object.FindObjectsByType<NetworkDevice>(FindObjectsSortMode.None).Length != 5) problems.Add("There must be exactly five devices");
            if (!EditorBuildSettings.scenes.Any(s => s.enabled && s.path == LabSceneBuilder.ScenePath)) problems.Add("Scene is not in the build settings");

            var lab = GameObject.Find("EduEscapeLab");
            var filters = lab.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null).ToArray();
            Debug.Log($"EduEscape: {filters.Sum(f => (long)f.sharedMesh.triangles.Length / 3)} triangles, {filters.Sum(f => f.sharedMesh.subMeshCount)} submeshes");
            foreach (var problem in problems) Debug.LogError("EduEscape: " + problem);
            Debug.Log($"EduEscape: validation finished with {problems.Count} problem(s)");
            if (problems.Count > 0 && Application.isBatchMode) EditorApplication.Exit(3);
        }

        [MenuItem("EduEscape/4. Save Preview Pictures")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(LabSceneBuilder.ScenePath, OpenSceneMode.Single);
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/images"));
            Directory.CreateDirectory(folder);
            var camera = new GameObject("PreviewCamera").AddComponent<Camera>();
            camera.nearClipPlane = 0.02f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            Object.FindFirstObjectByType<XROrigin>().gameObject.SetActive(false);   // hides controllers and vignette; the scene is not saved

            void Shot(string name, Vector3 position, Vector3 target, float fov = 70)
            {
                camera.transform.position = position;
                camera.transform.LookAt(target);
                camera.fieldOfView = fov;
                var rt = new RenderTexture(1440, 900, 24) { antiAliasing = 4 };
                var request = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = rt;
                var picture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            }

            Shot("room-start", new Vector3(0, 1.6f, -3.1f), new Vector3(0, 1.3f, 2), 82);
            Shot("room-back", new Vector3(0.9f, 1.7f, 2.9f), new Vector3(-0.6f, 1.1f, -2.5f), 82);
            Shot("exit-door", new Vector3(0.4f, 1.6f, 0.9f), new Vector3(0.4f, 1.45f, 3.5f), 80);
            foreach (var d in Object.FindObjectsByType<NetworkDevice>(FindObjectsSortMode.None))
            {
                var t = d.transform;
                Shot("device-" + d.name, t.position + t.parent.rotation * new Vector3(0.12f, 0.27f, -0.42f), t.position, 48);
            }
            Object.DestroyImmediate(camera.gameObject);
            Debug.Log("EduEscape: pictures saved to " + folder);
        }

        [MenuItem("EduEscape/5. Apply Player Settings")]
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "EduEscape Team";
            PlayerSettings.productName = "EduEscape VR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.eduescape.vr");
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed;   // NFR-08
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;       // lowest version that Meta accepts for Quest apps
            AssetDatabase.SaveAssets();
        }

        [MenuItem("EduEscape/6. Build Android APK")]
        public static void BuildAndroid()
        {
            // Google's sdkmanager crashes ("UnknownFormatConversionException") when Windows uses Arabic number formats.
            // This affects only sdkmanager. JAVA_TOOL_OPTIONS cannot be used: Unity removes it, and Gradle fails on the notice Java prints.
            System.Environment.SetEnvironmentVariable("SDKMANAGER_OPTS", "-Duser.language.format=en -Duser.country.format=US");
            if (!File.Exists(Path.Combine(Application.streamingAssetsPath, ApiConfig.FileName)))
                throw new BuildFailedException("api-config.json is missing. Run scripts/configure-unity-api.ps1 first.");

            ApplyPlayerSettings();
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/EduEscapeVR.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { LabSceneBuilder.ScenePath }, locationPathName = output,
                target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.None
            });
            Debug.Log($"EduEscape: build {report.summary.result}, {report.summary.totalErrors} error(s), {report.summary.totalSize / 1048576} MB, {output}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 4);
        }

        [MenuItem("EduEscape/7. Build Windows Program (no headset)")]
        public static void BuildWindows()
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Windows/EduEscapeVR.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);   // needs no extra Unity module
            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            var before = xr.InitManagerOnStart;
            BuildReport report;
            try
            {
                xr.InitManagerOnStart = false;                            // this program does not look for a headset
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { LabSceneBuilder.ScenePath }, locationPathName = output,
                    target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None
                });
            }
            finally { xr.InitManagerOnStart = before; }
            Debug.Log($"EduEscape: build {report.summary.result}, {report.summary.totalErrors} error(s), {report.summary.totalSize / 1048576} MB, {output}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 4);
        }

        /// <summary>Everything except the build, for batch mode.</summary>
        public static void BuildAll()
        {
            ApplyPlayerSettings();
            LabSceneBuilder.Build();
            LabSceneBuilder.Bake();
            Validate();
            Capture();
        }
    }
}
