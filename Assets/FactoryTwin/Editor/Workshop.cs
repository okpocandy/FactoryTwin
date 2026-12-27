using System;
using System.Collections.Generic;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
using static FactoryTwin.Finish;

namespace FactoryTwin.Editor
{
    // Stage parts in world coordinates, then batch each zone by finish at import time.
    sealed partial class Workshop
    {
        readonly FactoryKit kit;
        readonly AssetImportContext context;
        readonly Dictionary<Finish, List<CombineInstance>> parts = new Dictionary<Finish, List<CombineInstance>>();

        public Workshop(FactoryKit kit, AssetImportContext context)
        {
            this.kit = kit;
            this.context = context;
        }

        public void Build()
        {
            Floor();
            Bake("01 Floor markings", false);
            Chargers();
            Bake("01 Charge points");
            Envelope();
            Storage();
            Bake("04 Logistics");
            Line();
        }

        Transform Bake(string zone, bool shadows = true)
        {
            var parent = new GameObject(zone).transform;
            parent.SetParent(kit.transform, false);
            foreach (var pair in parts)
            {
                string key = zone + " " + pair.Key;
                var obj = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
                obj.transform.SetParent(parent, false);
                var mesh = new Mesh { name = key, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray());
                context.AddObjectToAsset(key, mesh);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = obj.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = kit.finishes[(int)pair.Key];
                if ((!shadows && !(zone == "03 Truss" && pair.Key == Steel)) ||
                    pair.Key == Glass || pair.Key == Lamp || pair.Key == Sky)
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            parts.Clear();
            return parent;
        }

        void Part(Shape shape, Finish finish, Vector3 point, Vector3 scale, Quaternion rotation)
        {
            if (!parts.TryGetValue(finish, out var list))
            {
                list = new List<CombineInstance>();
                parts.Add(finish, list);
            }
            list.Add(new CombineInstance { mesh = kit.shapes[(int)shape], transform = Matrix4x4.TRS(point, rotation, scale) });
        }

        void Box(Finish paint, float x, float y, float z, float w, float h, float d,
            float yaw = 0, float roll = 0, float pitch = 0)
        {
            Part(Shape.Box, paint, new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.Euler(pitch, yaw, roll));
        }

        void Case(Finish paint, float x, float y, float z, float w, float h, float d, float yaw = 0)
        {
            Part(Shape.Case, paint, new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.Euler(0, yaw, 0));
        }

        void Post(Finish paint, float x, float y, float z, float width, float height, float roll = 0, float pitch = 0)
        {
            Part(Shape.Cylinder, paint, new Vector3(x, y, z), new Vector3(width, height, width), Quaternion.Euler(pitch, 0, roll));
        }

        void Rod(Finish paint, Vector3 a, Vector3 b, float width, bool square = false)
        {
            Part(square ? Shape.Box : Shape.Pin, paint, (a + b) * .5f,
                new Vector3(width, Vector3.Distance(a, b), width), Quaternion.FromToRotation(Vector3.up, b - a));
        }

        // Single-stroke industrial stencil. Digits 0..9 and A..E encode a 3 by 5 grid.
        static string Stroke(char c)
        {
            switch (c)
            {
                case 'A': return "C315E-68";
                case 'B': return "C014763-78BDC";
                case 'C': return "2039CE";
                case 'D': return "C015BDC";
                case 'E': return "20CE-68";
                case 'F': return "C02-68";
                case 'G': return "20CE87";
                case 'H': return "0C-2E-68";
                case 'I': return "02-1D-CE";
                case 'J': return "02-2BDC9";
                case 'K': return "0C-26E";
                case 'L': return "0CE";
                case 'M': return "C042E";
                case 'N': return "C0E2";
                case 'O': case '0': return "02EC0";
                case 'P': return "C0286";
                case 'Q': return "02EC0-7E";
                case 'R': return "C0286-7E";
                case 'S': case '5': return "2068EC";
                case 'T': return "02-1D";
                case 'U': return "0CE2";
                case 'V': return "0D2";
                case 'W': return "0C7E2";
                case 'X': return "0E-2C";
                case 'Y': return "072-7D";
                case 'Z': return "02CE";
                case '1': return "31D-CE";
                case '2': return "0286CE";
                case '3': return "02EC-68";
                case '4': return "068-2E";
                case '6': return "20CE86";
                case '7': return "02D";
                case '8': return "02EC0-68";
                case '9': return "2EC-28602";
                case '-': return "68";
                case '/': return "C2";
                default: return "";
            }
        }

        void Label(string text, Finish paint, float x, float y, float z, float height,
            bool ground = false, float yaw = 0)
        {
            Vector3 center = new Vector3(x, y, z);
            Quaternion rotation = Quaternion.Euler(ground ? 90 : 0, yaw, 0);
            float s = height * .25f;
            for (int i = 0; i < text.Length; i++)
            {
                Vector3? previous = null;
                foreach (char key in Stroke(text[i]))
                {
                    if (key == '-') { previous = null; continue; }
                    int id = key <= '9' ? key - '0' : key - 'A' + 10;
                    var pos = center + rotation * new Vector3(((i - (text.Length - 1) * .5f) * 3.3f + id % 3 - 1) * s, (2 - id / 3) * s, 0);
                    if (previous.HasValue)
                    {
                        var delta = pos - previous.Value;
                        var axis = rotation * Vector3.forward;
                        var q = Quaternion.LookRotation(axis, delta);
                        Part(Shape.Box, paint, (pos + previous.Value) / 2, new Vector3(.48f * s, delta.magnitude + .36f * s, .008f), q);
                    }
                    previous = pos;
                }
            }
        }
    }
}
