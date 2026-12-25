using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace EduEscape.EditorTools
{
    /// <summary>Creates the world-space panels. One canvas unit is one millimetre.</summary>
    public static class UiBuilder
    {
        private static readonly Color Dark = new Color32(0x10, 0x1B, 0x2D, 0xFF);
        private static readonly Color Card = new Color32(0x1B, 0x2A, 0x41, 0xFF);
        private static readonly Color Accent = new Color32(0x0E, 0x7C, 0xC4, 0xFF);
        private static readonly Color Muted = new Color32(0xB4, 0xC3, 0xD6, 0xFF);
        private static readonly Color Cyan = new Color32(0x5F, 0xD4, 0xF5, 0xFF);

        /// <summary>Assigns private serialized fields and fails loudly if a name is wrong or a value is missing.</summary>
        public static void Assign(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field) ?? throw new System.ArgumentException($"{target.GetType().Name}.{field} does not exist");
                switch (value)
                {
                    case null: throw new System.ArgumentNullException($"{target.GetType().Name}.{field}");
                    case string s: p.stringValue = s; break;
                    case float f: p.floatValue = f; break;
                    case Bounds b: p.boundsValue = b; break;
                    case Object[] list:
                        p.arraySize = list.Length;
                        for (var i = 0; i < list.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                        break;
                    case Object o: p.objectReferenceValue = o; break;
                    default: throw new System.NotSupportedException(value.GetType().Name);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject Canvas(string name, Transform parent, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(width, height);
            rect.localScale = Vector3.one * 0.001f;
            return go;
        }

        /// <summary>Position is measured from the centre of the parent.</summary>
        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        private static Image Box(string name, Transform parent, float x, float y, float w, float h, Color colour, bool raycast = false)
        {
            var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = LabAssets.Rounded;
            image.type = Image.Type.Sliced;
            image.color = colour;
            image.raycastTarget = raycast;
            return image;
        }

        private static TMP_Text Text(string name, Transform parent, float x, float y, float w, float h, float size, Color colour,
            string text = "", TextAlignmentOptions align = TextAlignmentOptions.Left, FontStyles style = FontStyles.Normal)
        {
            var t = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = LabAssets.Font;
            t.fontSizeMax = size;
            t.fontSizeMin = size * 0.6f;
            t.enableAutoSizing = true;      // longer text from the admin panel still fits
            t.color = colour;
            t.text = text;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        private static (Button button, TMP_Text label) Button(string name, Transform parent, float x, float y, float w, float h,
            string text, Color colour, float size = 40, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var image = Box(name, parent, x, y, w, h, colour, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var c = button.colors;
            c.highlightedColor = new Color(0.72f, 0.86f, 1f);
            c.pressedColor = new Color(0.5f, 0.6f, 0.75f);
            c.selectedColor = Color.white;
            c.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.45f);
            button.colors = c;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = Text("Label", image.transform, 0, 0, w - 50, h - 14, size, Color.white, text, align, FontStyles.Bold);
            return (button, label);
        }

        private static GameObject Visual(Transform canvas) 
        {
            var r = Rect("Visual", canvas, 0, 0, 0, 0);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero;
            return r.gameObject;
        }

        public static QuizPanel Quiz(Transform parent, QuizController quiz)
        {
            var canvas = Canvas("QuizPanel", parent, 1500, 1000);
            var root = canvas.transform;
            Box("Frame", root, 0, 0, 1500, 1000, new Color32(0x2B, 0x3D, 0x57, 0xFF));

            var message = Box("MessagePage", root, 0, 0, 1470, 970, Dark);
            var title = Text("Title", message.transform, 0, 320, 1300, 120, 88, Color.white, "EXIT QUIZ", TextAlignmentOptions.Center, FontStyles.Bold);
            var score = Text("Score", message.transform, 0, 130, 1000, 230, 210, Color.white, "", TextAlignmentOptions.Center, FontStyles.Bold);
            var body = Text("Body", message.transform, 0, -90, 1240, 190, 54, Color.white, "Select the exit door to start.", TextAlignmentOptions.Center);
            var (action, actionLabel) = Button("ActionButton", message.transform, 0, -320, 560, 130, "TRY AGAIN", Accent, 54);
            action.gameObject.SetActive(false);

            var page = Box("QuestionPage", root, 0, 0, 1470, 970, Dark);
            var progress = Text("Progress", page.transform, -330, 420, 720, 60, 40, Cyan, "QUESTION 1 OF 5", TextAlignmentOptions.Left, FontStyles.Bold);
            var dots = new Object[ResponseValidator.DeviceCount];
            for (var i = 0; i < dots.Length; i++) dots[i] = Box($"Dot{i + 1}", page.transform, 420 + i * 60, 420, 30, 30, Card);
            var question = Text("Question", page.transform, 0, 295, 1370, 160, 58, Color.white, "", TextAlignmentOptions.Left, FontStyles.Bold);
            var options = new Object[ResponseValidator.OptionCount];
            var labels = new Object[ResponseValidator.OptionCount];
            for (var i = 0; i < options.Length; i++)
                (options[i], labels[i]) = Button($"Option{(char)('A' + i)}", page.transform, 0, 140 - i * 122, 1370, 108, "", Card, 48, TextAlignmentOptions.Left);
            var (previous, _) = Button("PreviousButton", page.transform, -540, -400, 290, 110, "PREVIOUS", Accent);
            var (next, _) = Button("NextButton", page.transform, -220, -400, 290, 110, "NEXT", Accent);
            var (submit, _) = Button("SubmitButton", page.transform, 460, -400, 450, 110, "SUBMIT ANSWERS", new Color32(0x12, 0x7A, 0x3E, 0xFF));
            page.gameObject.SetActive(false);

            var panel = canvas.AddComponent<QuizPanel>();
            Assign(panel, ("quiz", quiz), ("messagePage", message.gameObject), ("messageBackground", message), ("messageTitle", title),
                ("scoreText", score), ("messageBody", body), ("actionButton", action), ("actionLabel", actionLabel),
                ("questionPage", page.gameObject), ("progressText", progress), ("questionText", question), ("optionButtons", options),
                ("optionLabels", labels), ("progressDots", dots), ("previousButton", previous), ("nextButton", next), ("submitButton", submit));
            return panel;
        }

        public static InfoPanel Info(Transform parent)
        {
            var canvas = Canvas("InfoPanel", parent, 900, 760);
            var visual = Visual(canvas.transform);
            Box("Background", visual.transform, 0, 0, 900, 760, Dark);
            Box("Accent", visual.transform, 0, 262, 820, 6, Cyan);
            var title = Text("Title", visual.transform, 0, 315, 820, 90, 62, Color.white, "Device", TextAlignmentOptions.Left, FontStyles.Bold);

            var content = Rect("Content", visual.transform, 0, 0, 900, 520).gameObject;
            Text("DescriptionHeading", content.transform, 0, 215, 820, 45, 32, Cyan, "DESCRIPTION", TextAlignmentOptions.Left, FontStyles.Bold);
            var description = Text("Description", content.transform, 0, 105, 820, 165, 42, Color.white, "", TextAlignmentOptions.TopLeft);
            Text("FunctionHeading", content.transform, 0, -15, 820, 45, 32, Cyan, "FUNCTION", TextAlignmentOptions.Left, FontStyles.Bold);
            var function = Text("Function", content.transform, 0, -125, 820, 165, 42, Color.white, "", TextAlignmentOptions.TopLeft);

            var status = Text("Status", visual.transform, 0, 40, 800, 260, 44, Muted, "", TextAlignmentOptions.Center);
            var (refresh, refreshLabel) = Button("RefreshButton", visual.transform, -215, -300, 390, 100, "REFRESH", Card);
            var (close, _) = Button("CloseButton", visual.transform, 215, -300, 390, 100, "CLOSE", Accent);

            var panel = canvas.AddComponent<InfoPanel>();
            Assign(panel, ("visual", visual), ("title", title), ("description", description), ("function", function), ("status", status),
                ("contentGroup", content), ("refreshButton", refresh), ("refreshLabel", refreshLabel), ("closeButton", close));
            visual.SetActive(false);
            return panel;
        }

        public static InfoButton InfoButton(Transform parent)
        {
            var canvas = Canvas("InfoButton", parent, 240, 84);
            var visual = Visual(canvas.transform);
            Box("Border", visual.transform, 0, 0, 240, 84, Color.white);
            var (button, _) = Button("Button", visual.transform, 0, 0, 232, 76, "INFO", Accent, 44);
            var view = canvas.AddComponent<InfoButton>();
            Assign(view, ("visual", visual), ("button", button));
            visual.SetActive(false);
            return view;
        }

        public static MessagePanel Message(Transform parent)
        {
            var canvas = Canvas("MessagePanel", parent, 900, 520);
            canvas.transform.localPosition = new Vector3(0, 1.4f, -1f);
            var visual = Visual(canvas.transform);
            Box("Background", visual.transform, 0, 0, 900, 520, Dark);
            var title = Text("Title", visual.transform, 0, 165, 800, 100, 68, Color.white, "", TextAlignmentOptions.Center, FontStyles.Bold);
            var body = Text("Body", visual.transform, 0, 25, 800, 170, 44, Muted, "", TextAlignmentOptions.Center);
            var (button, label) = Button("Button", visual.transform, 0, -160, 420, 110, "", Accent, 46);
            var panel = canvas.AddComponent<MessagePanel>();
            Assign(panel, ("visual", visual), ("title", title), ("body", body), ("button", button), ("buttonLabel", label));
            visual.SetActive(false);
            return panel;
        }

        public static void WelcomeBoard(Transform parent)
        {
            var canvas = Canvas("WelcomeBoard", parent, 1500, 1000);
            Object.DestroyImmediate(canvas.GetComponent<TrackedDeviceGraphicRaycaster>());
            var root = canvas.transform;
            Box("Frame", root, 0, 0, 1500, 1000, new Color32(0x2B, 0x3D, 0x57, 0xFF));
            Box("Background", root, 0, 0, 1470, 970, Dark);
            Text("Title", root, 0, 365, 1330, 120, 92, Color.white, "EduEscape VR", TextAlignmentOptions.Left, FontStyles.Bold);
            Text("Subtitle", root, 0, 275, 1330, 60, 44, Cyan, "Networking lab escape room", TextAlignmentOptions.Left);
            var steps = new[]
            {
                "Pick up each of the five devices and look at it closely.",
                "While you hold a device, select INFO below it with your other hand.",
                "Select the exit door to start the quiz.",
                "Answer all five questions correctly to unlock the door."
            };
            for (var i = 0; i < steps.Length; i++)
            {
                var y = 150 - i * 150;
                Box($"Badge{i + 1}", root, -625, y, 84, 84, Accent);
                Text($"Number{i + 1}", root, -625, y, 84, 84, 50, Color.white, (i + 1).ToString(), TextAlignmentOptions.Center, FontStyles.Bold);
                Text($"Step{i + 1}", root, 60, y, 1220, 125, 50, Color.white, steps[i]);
            }
        }

        /// <summary>Plain text on a surface (signs), without a canvas.</summary>
        public static TextMeshPro Sign(string name, Transform parent, Vector3 position, Vector3 euler, Vector2 size, float fontSize, Color colour, string text)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localEulerAngles = euler;
            var t = go.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = size;
            t.font = LabAssets.Font;
            t.enableAutoSizing = true;
            t.fontSizeMax = fontSize;
            t.fontSizeMin = fontSize * 0.4f;
            t.color = colour;
            t.text = text;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            return t;
        }
    }
}
