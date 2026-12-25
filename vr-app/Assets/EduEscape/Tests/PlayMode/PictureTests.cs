using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace EduEscape.Tests
{
    /// <summary>Saves pictures of the running game to docs/images. Runs only when it is asked for by name.</summary>
    [Explicit, Category("Pictures")]
    public class PictureTests : LabTest
    {
        [UnityTest]
        public IEnumerator SaveGamePictures()
        {
            yield return ContentLoaded();
            var device = Device("Router");
            yield return Hold(device);
            yield return MoveHand(new Vector3(-0.25f, 1.5f, -1.15f));
            Info.Button.onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            Shot("game-info", new Vector3(0, 1.6f, -1.9f), Panel.transform.position, 75);
            yield return LetGo();

            var eye = new Vector3(2.05f, 1.6f, 2f);
            var screen = Screen.transform.position;
            yield return OpenQuiz();
            Screen.OptionButtons[1].onClick.Invoke();
            yield return null;
            Shot("game-question", eye, screen, 65);
            yield return Answer(wrong: 1);
            yield return Submit();
            Shot("game-fail", eye, screen, 65);
            Screen.ActionButton.onClick.Invoke();
            yield return Answer();
            yield return Submit();
            Shot("game-pass", eye, screen, 65);
            yield return Until(() => Door.IsOpen, "door");
            Shot("game-door-open", new Vector3(0.6f, 1.6f, 0.8f), new Vector3(0.3f, 1.4f, 3.5f), 80);
        }

        private static void Shot(string name, Vector3 position, Vector3 target, float fov)
        {
            var camera = new GameObject("PictureCamera").AddComponent<Camera>();
            camera.nearClipPlane = 0.02f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.fieldOfView = fov;
            camera.transform.position = position;
            camera.transform.LookAt(target);
            var rt = new RenderTexture(1440, 900, 24) { antiAliasing = 4 };
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });
            RenderTexture.active = rt;
            var picture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Application.dataPath, "../../docs/images", name + ".png"), picture.EncodeToPNG());
            Object.DestroyImmediate(camera.gameObject);
        }
    }
}
