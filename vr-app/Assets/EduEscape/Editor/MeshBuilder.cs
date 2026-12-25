using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace EduEscape.EditorTools
{
    public enum Surface { Matte, Metal, Glow }

    /// <summary>
    /// Builds low-poly meshes from simple parts. Colours come from one small palette texture, so a whole
    /// device or the whole room needs at most three materials (important for Meta Quest performance).
    /// </summary>
    public class MeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int>[] _triangles = { new List<int>(), new List<int>(), new List<int>() };

        public Matrix4x4 Matrix = Matrix4x4.identity;
        private Surface _surface;
        private Vector2 _uv;

        public MeshBuilder Paint(Swatch colour, Surface surface = Surface.Matte)
        {
            _surface = surface;
            _uv = LabAssets.SwatchUv(colour);
            return this;
        }

        public MeshBuilder At(Vector3 position, Vector3 euler = default)
        {
            Matrix = Matrix4x4.TRS(position, Quaternion.Euler(euler), Vector3.one);
            return this;
        }

        public MeshBuilder Origin() { Matrix = Matrix4x4.identity; return this; }

        /// <summary>A flat convex polygon that faces the given outward direction.</summary>
        public void Polygon(Vector3 outward, params Vector3[] p)
        {
            var normal = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
            if (Vector3.Dot(normal, outward) < 0) { p = p.Reverse().ToArray(); normal = -normal; }
            var start = _vertices.Count;
            foreach (var v in p) Add(v, normal);
            for (var i = 2; i < p.Length; i++) Triangle(start, start + i - 1, start + i);
        }

        /// <summary>A box, with chamfered edges when bevel is above zero.</summary>
        public MeshBuilder Box(Vector3 centre, Vector3 size, float bevel = 0)
        {
            var h = size / 2;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, h.y, h.z) * 0.95f);

            // The point near corner s that lies on the face perpendicular to the given axis.
            Vector3 P(int axis, Vector3 s)
            {
                var v = Vector3.zero;
                for (var i = 0; i < 3; i++) v[i] = s[i] * (h[i] - (i == axis ? 0 : bevel));
                return centre + v;
            }

            for (var a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, c = (a + 2) % 3;
                foreach (var sign in new[] { -1f, 1f })
                {
                    Vector3 S(float sb, float sc) { var s = Vector3.zero; s[a] = sign; s[b] = sb; s[c] = sc; return s; }
                    var outward = Vector3.zero; outward[a] = sign;
                    Polygon(outward, P(a, S(-1, -1)), P(a, S(1, -1)), P(a, S(1, 1)), P(a, S(-1, 1)));
                    if (bevel <= 0) continue;
                    foreach (var sb in new[] { -1f, 1f })   // chamfer between face a and face b
                    {
                        var o = Vector3.zero; o[a] = sign; o[b] = sb;
                        Polygon(o, P(a, S(sb, -1)), P(a, S(sb, 1)), P(b, S(sb, 1)), P(b, S(sb, -1)));
                    }
                }
            }
            if (bevel > 0)
                for (var i = 0; i < 8; i++)
                {
                    var s = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
                    Polygon(s, P(0, s), P(1, s), P(2, s));
                }
            return this;
        }

        /// <summary>Turns a profile (x = radius, y = height) around the Y axis.</summary>
        public MeshBuilder Lathe(int segments, params Vector2[] profile)
        {
            for (var i = 0; i < profile.Length - 1; i++)
            {
                Vector2 a = profile[i], b = profile[i + 1];
                var slope = new Vector2(b.y - a.y, a.x - b.x).normalized;      // outward for a profile listed bottom to top
                for (var s = 0; s < segments; s++)
                {
                    Vector3 d0 = Direction(s, segments), d1 = Direction(s + 1, segments);
                    Vector3 N(Vector3 d) => (d * slope.x + Vector3.up * slope.y).normalized;
                    Vector3 V(Vector2 p, Vector3 d) => d * p.x + Vector3.up * p.y;
                    var start = _vertices.Count;
                    Add(V(a, d0), N(d0)); Add(V(b, d0), N(d0)); Add(V(b, d1), N(d1)); Add(V(a, d1), N(d1));
                    if (b.x > 0) Triangle(start, start + 1, start + 2);
                    if (a.x > 0) Triangle(start, start + 2, start + 3);
                }
            }
            return this;

            static Vector3 Direction(int s, int n)
            {
                var angle = -Mathf.PI * 2 * s / n;
                return new Vector3(Mathf.Cos(angle), 0, -Mathf.Sin(angle)) ;
            }
        }

        public MeshBuilder Cylinder(float radius, float height, int segments = 12, float topRadius = -1)
        {
            if (topRadius < 0) topRadius = radius;
            return Lathe(segments, new Vector2(0, 0), new Vector2(radius, 0), new Vector2(topRadius, height), new Vector2(0, height));
        }

        /// <summary>A round tube that follows the given points.</summary>
        public MeshBuilder Tube(IList<Vector3> path, float radius, int segments = 8)
        {
            var direction = (path[1] - path[0]).normalized;
            var side = Vector3.Cross(direction, Mathf.Abs(direction.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var previous = -1;
            for (var i = 0; i < path.Count; i++)
            {
                var next = ((i < path.Count - 1 ? path[i + 1] : path[i]) - (i > 0 ? path[i - 1] : path[i])).normalized;
                side = Vector3.ProjectOnPlane(side, next).normalized;
                var up = Vector3.Cross(next, side);
                var ring = _vertices.Count;
                for (var s = 0; s <= segments; s++)
                {
                    var angle = Mathf.PI * 2 * s / segments;
                    var normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    Add(path[i] + normal * radius, normal);
                }
                if (previous >= 0)
                    for (var s = 0; s < segments; s++)
                    {
                        Triangle(previous + s, previous + s + 1, ring + s + 1);
                        Triangle(previous + s, ring + s + 1, ring + s);
                    }
                previous = ring;
            }
            return this;
        }

        private void Add(Vector3 position, Vector3 normal)
        {
            _vertices.Add(Matrix.MultiplyPoint3x4(position));
            _normals.Add(Matrix.MultiplyVector(normal));
            _uvs.Add(_uv);
        }

        private void Triangle(int a, int b, int c)
        {
            // Keep the winding consistent with the normals, whatever order the caller used.
            var face = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
            if (Vector3.Dot(face, _normals[a] + _normals[b] + _normals[c]) < 0) (b, c) = (c, b);
            _triangles[(int)_surface].AddRange(new[] { a, b, c });
        }

        public Surface[] UsedSurfaces => Enumerable.Range(0, 3).Where(i => _triangles[i].Count > 0).Select(i => (Surface)i).ToArray();

        /// <summary>Saves the mesh as an asset. An existing asset is updated in place, so references stay valid.</summary>
        public Mesh Save(string name, bool centrePivot = false, bool lightmapUvs = false)
        {
            var path = $"{LabAssets.Root}/Meshes/{name}.asset";
            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var mesh = existing != null ? existing : new Mesh { name = name };
            mesh.Clear();   // writing into the loaded mesh also refreshes what the renderer and the light bake see
            if (_vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var vertices = _vertices;
            if (centrePivot)
            {
                var bounds = new Bounds(_vertices[0], Vector3.zero);
                foreach (var v in _vertices) bounds.Encapsulate(v);
                vertices = _vertices.Select(v => v - bounds.center).ToList();
            }
            mesh.SetVertices(vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            var used = UsedSurfaces;
            mesh.subMeshCount = used.Length;
            for (var i = 0; i < used.Length; i++) mesh.SetTriangles(_triangles[(int)used[i]], i);
            if (lightmapUvs) Unwrapping.GenerateSecondaryUVSet(mesh);
            mesh.RecalculateBounds();
            if (existing == null) UnityEditor.AssetDatabase.CreateAsset(mesh, path);
            else UnityEditor.EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public GameObject Create(string name, Transform parent, bool isStatic, bool centrePivot = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Save(name, centrePivot, isStatic);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = UsedSurfaces.Select(LabAssets.Material).ToArray();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (isStatic)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;   // for the light bake
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
            return go;
        }
    }
}
