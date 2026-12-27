using System.Collections.Generic;
using UnityEngine;

namespace FactoryTwin.Editor
{
    // Unit parts have a one-metre bounding box. Face order is chosen for outward winding.
    sealed class Fabrication
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();

        void Add(Vector3 point, Vector3 normal, float u, float v)
        {
            vertices.Add(point);
            normals.Add(normal);
            uv.Add(new Vector2(u, v));
        }

        void Quad(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(c); indices.Add(d); indices.Add(a);
        }

        Mesh Finish()
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateTangents();
            return mesh;
        }

        public static Mesh Block(float bevel)
        {
            var builder = new Fabrication();
            float core = .5f - bevel;
            float[] axis = bevel == 0 ? new[] { -.5f, .5f } : new[] { -.5f, -core, core, .5f };
            int n = axis.Length;
            foreach (var face in new[] { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                Vector3 right = face.y == 0 ? Vector3.Cross(Vector3.up, face) : Vector3.right;
                Vector3 up = Vector3.Cross(face, right);
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Vector3 point = .5f * face + right * axis[x] + up * axis[y];
                    var inner = new Vector3(Mathf.Clamp(point.x, -core, core), Mathf.Clamp(point.y, -core, core),
                        Mathf.Clamp(point.z, -core, core));
                    var normal = bevel == 0 ? face : (point - inner).normalized;
                    int k = builder.vertices.Count;
                    builder.Add(inner + normal * bevel, normal, axis[x] + .5f, axis[y] + .5f);
                    if (x > 0 && y > 0) builder.Quad(k - n - 1, k - n, k, k - 1);
                }
            }
            return builder.Finish();
        }

        public static Mesh Turn(int segments)
        {
            var builder = new Fabrication();
            builder.Add(Vector3.down * .5f, Vector3.down, .5f, .5f);
            builder.Add(Vector3.up * .5f, Vector3.up, .5f, .5f);
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                var normal = new Vector3(Mathf.Cos(u * Mathf.PI * 2), 0, Mathf.Sin(u * Mathf.PI * 2));
                var lo = (normal + Vector3.down) * .5f;
                var hi = (normal + Vector3.up) * .5f;
                int k = builder.vertices.Count;
                builder.Add(lo, normal, u, 0);
                builder.Add(hi, normal, u, 1);
                builder.Add(lo, Vector3.down, lo.x + .5f, lo.z + .5f);
                builder.Add(hi, Vector3.up, hi.x + .5f, hi.z + .5f);
                if (i == 0) continue;
                builder.Quad(k - 4, k - 3, k + 1, k);
                builder.indices.Add(0); builder.indices.Add(k - 2); builder.indices.Add(k + 2);
                builder.indices.Add(1); builder.indices.Add(k + 3); builder.indices.Add(k - 1);
            }
            return builder.Finish();
        }

        public static Mesh Ball()
        {
            var builder = new Fabrication();
            for (int j = 0; j <= 12; j++)
            for (int i = 0; i <= 20; i++)
            {
                float t = i * Mathf.PI / 10, h = (j - 6) * Mathf.PI / 12;
                var dir = new Vector3(Mathf.Cos(t) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Sin(t) * Mathf.Cos(h));
                int k = builder.vertices.Count;
                builder.Add(dir * .5f, dir, i / 20f, j / 12f);
                if (i > 0 && j > 0) builder.Quad(k - 22, k - 1, k, k - 21);
            }
            return builder.Finish();
        }

        public static Texture2D ConcreteTexture()
        {
            const int size = 512;
            var result = new Texture2D(size, size, TextureFormat.RGBA32, true) { anisoLevel = 8 };
            var rng = new System.Random(12);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = i % size, y = i / size;
                float grain = .68f + .175f * Mathf.PerlinNoise(x / 84, y / 84) +
                              .06f * Mathf.PerlinNoise(x / 8, y / 8) + (float)rng.NextDouble() * .12f;
                if (rng.NextDouble() < .013) grain *= .69f;
                // Dust in the expansion joints. Use the actual tile UVs so the edges line up.
                float edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                grain *= 1 - .145f * Mathf.Exp(-edge * .31f);
                pixels[i] = new Color(grain, grain, grain, 1);
            }
            result.SetPixels32(pixels);
            result.Apply(true, true);
            return result;
        }

        public static Texture2D Kraft()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, true) { anisoLevel = 6 };
            var pixels = new Color32[size * size];
            var rng = new System.Random(174);
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % size, y = i / size;
                int edge = Mathf.Min(Mathf.Min(x, 255 - x), Mathf.Min(y, 255 - y));
                float tone = .86f + (float)rng.NextDouble() * .115f + .022f * Mathf.Sin(x * 1.047f);
                if (edge < 7) tone *= .76f + edge * .036f;
                if (edge == 8) tone = 1;
                pixels[i] = new Color(tone, tone, tone, 1);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        // A stylised handling label. Product identity and timestamps live in Traceability.
        public static Texture2D Slip()
        {
            const int w = 256, h = 144;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, true) { anisoLevel = 8, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            Color32 paper = new Color32(239, 238, 225, 255);
            Color32 ink = new Color32(34, 43, 48, 255);
            Color32 blue = new Color32(8, 98, 113, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = paper;
            void Block(int x, int y, int width, int height, Color32 color)
            {
                for (int row = y; row < y + height; row++)
                    for (int col = x; col < x + width; col++) pixels[row * w + col] = color;
            }
            Block(12, 110, 232, 22, blue);
            for (int i = 0; i < 3; i++) Block(214 + 10 * i, 114, 6, 14, paper);
            var rng = new System.Random(218);
            for (int x = 12; x < 163; x += rng.Next(2, 5)) Block(x, 56, rng.Next(1, 6), 44, ink);
            Block(12, 45, 232, 3, ink);
            for (int i = 0; i < 3; i++) Block(14, 13 + i * 10, 90 + i * 25, 4, ink);
            for (int i = 0; i < 2; i++)
            {
                int x = 194 + i * 30;
                Block(x, 59, 7, 30, ink);
                for (int j = 0; j < 13; j++) Block(x - j + 3, 101 - j, 1 + j * 2, 1, ink);
            }
            Block(178, 13, 65, 22, blue);
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D RibTexture()
        {
            var tex = new Texture2D(4, 256, TextureFormat.RGBA32, true) { anisoLevel = 6 };
            for (int row = 0; row < tex.height; row++)
            for (int x = 0; x < tex.width; x++)
            {
                float g = row % 16 == 0 ? .51f : row % 16 == 1 ? .68f : row % 16 < 4 ? .98f : .91f;
                tex.SetPixel(x, row, new Color(g, g, g));
            }
            tex.Apply(true, true);
            return tex;
        }

        // A prefiltered approximation of the windows and strip lights for glossy machine parts.
        public static Cubemap Softbox()
        {
            const int size = 128;
            var sky = new Cubemap(size, TextureFormat.RGBAHalf, true);
            for (int face = 0; face < 6; face++)
            {
                var pixels = new Color[size * size];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float x = (i % size + .5f) / size;
                    float y = (i / size + .5f) / size;
                    float intensity = face == 2 ? .49f : face == 3 ? .12f : Mathf.Lerp(.13f, .42f, y);
                    if (face == 2 && x * 6 % 1 < .09f && y * 3 % 1 < .8f) intensity = 5f;
                    if (face != 2 && face != 3 && y > .48f && y < .72f && x * 9 % 1 > .07f) intensity = 1.7f;
                    pixels[i] = new Color(.85f, .93f, 1, 1) * intensity;
                }
                sky.SetPixels(pixels, (CubemapFace)face);
            }
            sky.Apply(true, true);
            return sky;
        }
    }
}
