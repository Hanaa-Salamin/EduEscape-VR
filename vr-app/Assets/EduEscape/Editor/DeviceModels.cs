using System.Collections.Generic;
using UnityEngine;

namespace EduEscape.EditorTools
{
    /// <summary>
    /// The five networking devices, in metres. The front of a device faces -Z.
    /// Small devices are drawn slightly larger than life so they can be examined in the headset.
    /// </summary>
    public static class DeviceModels
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>An RJ45 socket on a face that looks to -Z, centred at p.</summary>
        private static void Port(MeshBuilder m, Vector3 p, Swatch rim, float s = 1)
        {
            m.Paint(rim, Surface.Metal).Box(p, V(0.0165f, 0.0145f, 0.002f) * s);
            m.Paint(Swatch.Black).Box(p + V(0, 0.0008f, -0.0006f) * s, V(0.0125f, 0.0085f, 0.002f) * s);
            m.Box(p + V(0, -0.0046f, -0.0006f) * s, V(0.0065f, 0.003f, 0.002f) * s);            // clip notch
            m.Paint(Swatch.Gold, Surface.Metal);
            for (var i = 0; i < 4; i++) m.Box(p + V(-0.0042f + i * 0.0028f, 0.0036f, -0.0012f) * s, V(0.0011f, 0.003f, 0.0014f) * s);
        }

        public static MeshBuilder Router()
        {
            var m = new MeshBuilder();
            const float w = 0.30f, h = 0.042f, d = 0.19f;
            m.Paint(Swatch.DarkGrey).Box(V(0, 0, 0), V(w, h, d), 0.010f);
            m.Paint(Swatch.Black).Box(V(0, h / 2, 0.005f), V(w * 0.86f, 0.004f, d * 0.74f), 0.0015f);
            m.Paint(Swatch.Grey);                                                              // ventilation slats
            for (var i = 0; i < 9; i++) m.Box(V(-0.088f + i * 0.022f, h / 2 + 0.0025f, 0.028f), V(0.012f, 0.002f, 0.07f));
            m.Paint(Swatch.Cyan, Surface.Glow).Box(V(0, h / 2 + 0.0026f, -0.045f), V(0.05f, 0.002f, 0.004f));

            m.Paint(Swatch.Navy).Box(V(0, 0, -d / 2), V(w * 0.8f, h * 0.45f, 0.003f), 0.001f);   // front strip with lights
            for (var i = 0; i < 7; i++)
                m.Paint(i == 6 ? Swatch.Amber : Swatch.Green, Surface.Glow).Box(V(-0.078f + i * 0.026f, 0, -d / 2 - 0.002f), V(0.008f, 0.004f, 0.002f));

            m.Matrix = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0));                           // back: ports
            for (var i = 0; i < 4; i++) Port(m, V(-0.062f + i * 0.021f, -0.001f, -d / 2 - 0.001f), Swatch.Amber, 1.15f);
            Port(m, V(0.036f, -0.001f, -d / 2 - 0.001f), Swatch.Blue, 1.15f);
            m.Paint(Swatch.Black).Box(V(0.066f, -0.002f, -d / 2 - 0.002f), V(0.012f, 0.012f, 0.005f), 0.001f);
            m.Paint(Swatch.Red).Box(V(0.084f, -0.002f, -d / 2 - 0.002f), V(0.006f, 0.006f, 0.005f), 0.001f);
            m.Origin();

            foreach (var (x, lean) in new[] { (-0.125f, 10f), (0f, 0f), (0.125f, -10f) })        // antennas
            {
                m.At(V(x, 0.004f, d / 2 + 0.008f), V(0, 0, 0)).Paint(Swatch.Black).Box(Vector3.zero, V(0.018f, 0.018f, 0.022f), 0.003f);
                m.At(V(x, 0.004f, d / 2 + 0.013f), V(0, 0, lean)).Paint(Swatch.Black).Cylinder(0.0075f, 0.035f);
                m.At(V(x, 0.004f, d / 2 + 0.013f), V(0, 0, lean)).Paint(Swatch.DarkGrey).Box(V(0, 0.105f, 0), V(0.017f, 0.15f, 0.009f), 0.003f);
            }
            m.Origin().Paint(Swatch.Black);
            foreach (var x in new[] { -0.12f, 0.12f }) foreach (var z in new[] { -0.07f, 0.07f }) m.Box(V(x, -h / 2 - 0.002f, z), V(0.02f, 0.005f, 0.02f), 0.001f);
            return m;
        }

        public static MeshBuilder Switch()
        {
            var m = new MeshBuilder();
            const float w = 0.42f, h = 0.052f, d = 0.18f, front = -d / 2;
            m.Paint(Swatch.Silver, Surface.Metal).Box(Vector3.zero, V(w, h, d), 0.003f);
            m.Paint(Swatch.Navy).Box(V(0, 0, front), V(w, h * 0.98f, 0.004f), 0.001f);
            m.Paint(Swatch.Silver, Surface.Metal);                                              // rack ears with holes
            foreach (var x in new[] { -1f, 1f })
            {
                m.Paint(Swatch.Silver, Surface.Metal).Box(V(x * (w / 2 + 0.014f), 0, front + 0.002f), V(0.03f, h, 0.003f), 0.001f);
                foreach (var y in new[] { -0.015f, 0.015f }) m.Paint(Swatch.Black).Box(V(x * (w / 2 + 0.017f), y, front), V(0.010f, 0.006f, 0.002f));
            }
            for (var i = 0; i < 12; i++)                                                        // 24 Ethernet ports
                for (var row = 0; row < 2; row++)
                {
                    var p = V(-0.150f + i * 0.0222f + i / 6 * 0.008f, row == 0 ? 0.0095f : -0.0115f, front - 0.003f);
                    Port(m, p, Swatch.Silver, 1.2f);
                    m.Paint((i * 5 + row * 3) % 7 == 0 ? Swatch.Amber : (i + row) % 5 == 0 ? Swatch.Grey : Swatch.Green, Surface.Glow)
                        .Box(p + V(0, row == 0 ? 0.0115f : -0.0105f, 0), V(0.006f, 0.0022f, 0.002f));
                }
            for (var i = 0; i < 2; i++)                                                         // two uplink slots
            {
                m.Paint(Swatch.Silver, Surface.Metal).Box(V(0.158f + i * 0.024f, -0.004f, front - 0.003f), V(0.019f, 0.016f, 0.002f));
                m.Paint(Swatch.Black).Box(V(0.158f + i * 0.024f, -0.004f, front - 0.0036f), V(0.015f, 0.011f, 0.002f));
            }
            m.Paint(Swatch.Cyan, Surface.Glow).Box(V(-0.187f, 0.012f, front - 0.003f), V(0.012f, 0.004f, 0.002f));
            m.Paint(Swatch.Green, Surface.Glow).Box(V(-0.187f, -0.002f, front - 0.003f), V(0.005f, 0.005f, 0.002f));
            m.Paint(Swatch.DarkGrey);                                                           // side ventilation
            foreach (var x in new[] { -1f, 1f }) for (var i = 0; i < 8; i++) m.Box(V(x * w / 2, 0, -0.045f + i * 0.014f), V(0.002f, 0.03f, 0.006f));
            return m;
        }

        public static MeshBuilder AccessPoint()
        {
            var m = new MeshBuilder();
            m.Paint(Swatch.LightGrey).Lathe(64, new Vector2(0, -0.018f), new Vector2(0.095f, -0.018f), new Vector2(0.118f, -0.006f));
            m.Paint(Swatch.White).Lathe(64, new Vector2(0.118f, -0.006f), new Vector2(0.120f, 0.002f), new Vector2(0.114f, 0.011f),
                new Vector2(0.098f, 0.018f), new Vector2(0.060f, 0.0235f), new Vector2(0.050f, 0.024f));
            m.Paint(Swatch.Cyan, Surface.Glow).Lathe(64, new Vector2(0.050f, 0.024f), new Vector2(0.044f, 0.0245f));
            m.Paint(Swatch.White).Lathe(64, new Vector2(0.044f, 0.0245f), new Vector2(0, 0.026f));

            m.Matrix = Matrix4x4.Translate(V(0, 0.0262f, -0.010f));                              // Wi-Fi symbol
            m.Paint(Swatch.Blue).Box(V(0, 0, -0.010f), V(0.006f, 0.0014f, 0.006f), 0.0006f);
            for (var ring = 1; ring <= 3; ring++)
            {
                var arc = new List<Vector3>();
                for (var a = -45; a <= 45; a += 9)
                    arc.Add(V(Mathf.Sin(a * Mathf.Deg2Rad) * ring * 0.010f, -0.0002f * ring, -0.010f + Mathf.Cos(a * Mathf.Deg2Rad) * ring * 0.010f));
                m.Tube(arc, 0.0016f, 6);
            }
            m.Origin().Paint(Swatch.Grey).Box(V(0, -0.020f, 0), V(0.10f, 0.006f, 0.10f), 0.002f);   // ceiling mount
            m.Matrix = Matrix4x4.TRS(V(0, -0.012f, -0.108f), Quaternion.identity, Vector3.one);
            m.Paint(Swatch.LightGrey).Box(V(0, 0, 0.006f), V(0.028f, 0.020f, 0.020f), 0.002f);
            Port(m, V(0, 0, -0.005f), Swatch.Silver, 1.1f);
            return m;
        }

        public static MeshBuilder NetworkCard()
        {
            var m = new MeshBuilder();
            const float t = 0.0025f;                                                            // board lies in XZ, parts on top
            m.Paint(Swatch.DarkGreen).Box(Vector3.zero, V(0.20f, t, 0.105f));
            m.Paint(Swatch.LightGreen);                                                         // copper tracks
            for (var i = 0; i < 9; i++)
            {
                m.Box(V(-0.045f, t / 2 + 0.0002f, -0.030f + i * 0.0045f), V(0.045f, 0.0004f, 0.0012f));
                m.Box(V(0.000f + i * 0.005f, t / 2 + 0.0002f, -0.037f), V(0.0014f, 0.0004f, 0.026f));
            }
            m.Paint(Swatch.DarkGreen).Box(V(0.018f, 0, -0.057f), V(0.115f, t, 0.012f));          // PCI Express edge connector
            m.Paint(Swatch.Gold, Surface.Metal);
            for (var i = 0; i < 26; i++)
                if (i != 6) { m.Box(V(-0.036f + i * 0.0043f, 0, -0.0575f), V(0.0027f, t + 0.0008f, 0.010f)); }
            m.Paint(Swatch.Black).Box(V(-0.0102f, 0, -0.0585f), V(0.0035f, t + 0.001f, 0.0105f));

            m.Paint(Swatch.Black).Box(V(0.010f, 0.004f, 0.004f), V(0.040f, 0.005f, 0.040f), 0.0008f);   // controller + heat sink
            m.Paint(Swatch.Silver, Surface.Metal).Box(V(0.010f, 0.0085f, 0.004f), V(0.036f, 0.004f, 0.036f));
            for (var i = 0; i < 7; i++) m.Box(V(-0.0055f + i * 0.0052f, 0.0155f, 0.004f), V(0.0018f, 0.012f, 0.036f));
            m.Paint(Swatch.Black);
            foreach (var p in new[] { V(0.062f, 0.0032f, 0.030f), V(0.062f, 0.0032f, 0.004f), V(-0.036f, 0.0032f, 0.036f) })
                m.Box(p, V(0.022f, 0.004f, 0.014f), 0.0006f);
            m.Paint(Swatch.Silver, Surface.Metal).Box(V(0.050f, 0.004f, -0.022f), V(0.014f, 0.005f, 0.006f), 0.001f);
            foreach (var p in new[] { V(0.088f, t / 2, 0.036f), V(0.088f, t / 2, 0.020f), V(0.088f, t / 2, -0.020f), V(-0.012f, t / 2, 0.040f) })
            {
                m.Matrix = Matrix4x4.Translate(p);
                m.Paint(Swatch.Navy).Cylinder(0.0048f, 0.011f, 12);
                m.Paint(Swatch.Silver, Surface.Metal).Lathe(12, new Vector2(0.0048f, 0.011f), new Vector2(0, 0.0113f));
            }
            m.Origin().Paint(Swatch.Amber);
            for (var i = 0; i < 6; i++) m.Box(V(0.036f + i * 0.007f, 0.0022f, -0.034f), V(0.004f, 0.002f, 0.002f));

            // Metal bracket on the left with the RJ45 socket and its status lights
            m.Paint(Swatch.Silver, Surface.Metal).Box(V(-0.104f, 0.004f, 0), V(0.0022f, 0.030f, 0.135f), 0.0006f);
            m.Box(V(-0.110f, 0.0185f, 0.064f), V(0.014f, 0.002f, 0.018f), 0.0005f);
            m.Box(V(-0.084f, 0.0095f, 0.004f), V(0.040f, 0.017f, 0.021f), 0.001f);
            m.Matrix = Matrix4x4.TRS(V(-0.1062f, 0.0095f, 0.004f), Quaternion.Euler(0, 90, 0), Vector3.one);
            Port(m, Vector3.zero, Swatch.Silver, 1.15f);
            m.Paint(Swatch.Green, Surface.Glow).Box(V(-0.014f, 0.004f, 0), V(0.004f, 0.004f, 0.002f));
            m.Paint(Swatch.Amber, Surface.Glow).Box(V(-0.014f, -0.004f, 0), V(0.004f, 0.004f, 0.002f));
            return m;
        }

        public static MeshBuilder EthernetCable()
        {
            var m = new MeshBuilder();
            const float radius = 0.0045f, coil = 0.085f;
            var path = new List<Vector3>();
            Vector3 startEnd = V(-0.05f, 0.004f, -0.175f), finishEnd = V(0.05f, 0.004f, -0.175f);
            const int turns = 4, steps = 40;
            // Coil of four turns. It begins and ends at the side that faces the player.
            var coilPoints = new List<Vector3>();
            for (var i = 0; i <= turns * steps; i++)
            {
                var a = (-90 - 25 + i * (360f * turns + 50) / (turns * steps)) * Mathf.Deg2Rad;
                var turn = (float)i / steps;
                var r = coil + Mathf.Sin(turn * 2.1f) * 0.0055f;
                coilPoints.Add(V(Mathf.Cos(a) * r, 0.002f + turn * 0.0075f, Mathf.Sin(a) * r));
            }
            path.AddRange(Curve(startEnd, startEnd + V(0, 0, 0.055f), coilPoints[0] - (coilPoints[1] - coilPoints[0]).normalized * 0.045f, coilPoints[0]));
            path.AddRange(coilPoints.GetRange(1, coilPoints.Count - 2));
            var last = coilPoints[coilPoints.Count - 1];
            path.AddRange(Curve(last, last + (last - coilPoints[coilPoints.Count - 2]).normalized * 0.045f, finishEnd + V(0, 0, 0.055f), finishEnd));
            m.Paint(Swatch.Blue).Tube(path, radius, 8);

            foreach (var angle in new[] { 40f, 140f })                                          // straps that hold the coil
            {
                m.Matrix = Matrix4x4.TRS(Quaternion.Euler(0, -angle, 0) * V(coil, 0.017f, 0), Quaternion.Euler(0, -angle, 0), Vector3.one);
                m.Paint(Swatch.Black).Box(Vector3.zero, V(0.030f, 0.043f, 0.014f), 0.004f);
            }
            foreach (var end in new[] { startEnd, finishEnd })
            {
                m.Matrix = Matrix4x4.TRS(end, Quaternion.identity, Vector3.one * 1.7f);            // RJ45 plug, opening to -Z
                m.Paint(Swatch.Blue).Box(V(0, 0, 0.001f), V(0.010f, 0.0075f, 0.014f), 0.002f);
                m.Paint(Swatch.Clear, Surface.Metal).Box(V(0, 0, -0.016f), V(0.0117f, 0.0082f, 0.0215f), 0.0008f);
                m.Paint(Swatch.Gold, Surface.Metal);
                for (var i = 0; i < 8; i++) m.Box(V(-0.0039f + i * 0.00112f, -0.0036f, -0.0232f), V(0.0006f, 0.0016f, 0.0075f));
                var wires = new[] { Swatch.Amber, Swatch.White, Swatch.Green, Swatch.Blue, Swatch.White, Swatch.LightGreen, Swatch.White, Swatch.Wood };
                for (var i = 0; i < 8; i++) m.Paint(wires[i]).Box(V(-0.0039f + i * 0.00112f, 0.0040f, -0.016f), V(0.0009f, 0.0006f, 0.015f));
                m.Matrix = Matrix4x4.TRS(end, Quaternion.Euler(-14, 0, 0), Vector3.one * 1.7f);
                m.Paint(Swatch.Clear, Surface.Metal).Box(V(0, 0.0085f, -0.012f), V(0.0052f, 0.0011f, 0.0165f), 0.0004f);   // locking clip
            }
            return m;
        }

        private static IEnumerable<Vector3> Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            for (var i = 0; i <= 12; i++)
            {
                float t = i / 12f, u = 1 - t;
                var p = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
                yield return p;
            }
        }
    }
}
