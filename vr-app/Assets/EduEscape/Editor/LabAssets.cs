using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace EduEscape.EditorTools
{
    /// <summary>The colour palette of the lab. The order is the position in the palette texture.</summary>
    public enum Swatch
    {
        White, LightGrey, Grey, DarkGrey, Black, Navy, Blue, Cyan,
        Green, DarkGreen, LightGreen, Red, Amber, Gold, Wood, Floor,
        FloorAlt, Wall, WallLow, Ceiling, Silver, Leaf, Pot, Clear
    }

    /// <summary>Creates the shared generated assets: palette, materials and UI sprite.</summary>
    public static class LabAssets
    {
        public const string Root = "Assets/EduEscape/Generated";
        private const int Columns = 8, Cell = 8;

        private static readonly string[] Colours =
        {
            "F2F5F8", "C9D1DA", "8A95A3", "3A434F", "14181E", "14243D", "1F6FC2", "35C6F0",
            "2FD36B", "0D5A38", "3E9B62", "E5383B", "F6A821", "D9AE3C", "B98A5A", "5F6B7A",
            "687585", "DDE4EC", "33506F", "EEF2F6", "AEB8C4", "3F8F4F", "E3E6EA", "B9D6E8"
        };

        private static Material _matte, _metal, _glow;
        public static Material Locked { get; private set; }
        public static Material Unlocked { get; private set; }
        public static Sprite Rounded { get; private set; }
        public static TMP_FontAsset Font { get; private set; }

        public static Vector2 SwatchUv(Swatch s) => new Vector2(((int)s % Columns + 0.5f) / Columns, ((int)s / Columns + 0.5f) / Columns);
        public static Color SwatchColour(Swatch s) { ColorUtility.TryParseHtmlString("#" + Colours[(int)s], out var c); return c; }
        public static Material Material(Surface s) => s == Surface.Matte ? _matte : s == Surface.Metal ? _metal : _glow;

        public static void Create()
        {
            foreach (var d in new[] { "Meshes", "Materials", "Textures" }) Directory.CreateDirectory($"{Root}/{d}");
            Directory.CreateDirectory("Assets/EduEscape/Prefabs/Devices");
            AssetDatabase.Refresh();

            var palette = SaveTexture("Palette", Columns * Cell, (x, y) =>
            {
                var i = x / Cell + y / Cell * Columns;
                return i < Colours.Length ? SwatchColour((Swatch)i) : Color.magenta;
            }, false);

            _matte = SaveMaterial("Lab_Matte", "Universal Render Pipeline/Lit", palette, 0f, 0.25f);
            _metal = SaveMaterial("Lab_Metal", "Universal Render Pipeline/Lit", palette, 0.55f, 0.6f);
            _glow = SaveMaterial("Lab_Glow", "Universal Render Pipeline/Unlit", palette, 0, 0);
            Locked = SaveMaterial("Door_Locked", "Universal Render Pipeline/Unlit", null, 0, 0, SwatchColour(Swatch.Red));
            Unlocked = SaveMaterial("Door_Unlocked", "Universal Render Pipeline/Unlit", null, 0, 0, SwatchColour(Swatch.Green));

            SaveTexture("RoundedPanel", 64, (x, y) =>
            {
                const float r = 20;
                var dx = Mathf.Max(r - x - 0.5f, x + 0.5f - (64 - r), 0);
                var dy = Mathf.Max(r - y - 0.5f, y + 0.5f - (64 - r), 0);
                return new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f));
            }, true);
            Rounded = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Textures/RoundedPanel.png");
            Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset");
            if (Rounded == null || Font == null) throw new FileNotFoundException("UI sprite or font asset is missing");
        }

        public static T SaveAsset<T>(T asset, string relativePath) where T : Object
        {
            var path = $"{Root}/{relativePath}";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); return asset; }
            EditorUtility.CopySerialized(asset, existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Material SaveMaterial(string name, string shader, Texture map, float metallic, float smoothness, Color? colour = null)
        {
            var m = new Material(Shader.Find(shader)) { name = name, enableInstancing = true };
            m.SetTexture("_BaseMap", map);
            m.SetColor("_BaseColor", colour ?? Color.white);
            if (m.HasProperty("_Metallic")) { m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smoothness); }
            return SaveAsset(m, $"Materials/{name}.mat");
        }

        private static Texture2D SaveTexture(string name, int size, System.Func<int, int, Color> pixel, bool sprite)
        {
            var path = $"{Root}/Textures/{name}.png";
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (var y = 0; y < size; y++) for (var x = 0; x < size; x++) t.SetPixel(x, y, pixel(x, y));
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = sprite ? FilterMode.Bilinear : FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            if (sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = Vector4.one * 24;
                importer.alphaIsTransparency = true;
            }
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
