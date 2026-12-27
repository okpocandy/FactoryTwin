using UnityEngine;
using static FactoryTwin.Finish;
using static FactoryTwin.Shape;

namespace FactoryTwin
{
    // Geometry dimensions are metres. All transform pivots stay unscaled.
    public class AssemblyParts
    {
        protected readonly FactoryKit Kit;
        protected AssemblyParts(FactoryKit kit) { Kit = kit; }

        protected static Transform Pivot(Transform parent, string name, float x = 0, float y = 0, float z = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, z);
            return t;
        }

        protected Transform Solid(Transform parent, Finish paint, float x, float y, float z,
            float w, float h, float d, Shape form = Case, float pitch = 0, float yaw = 0, float roll = 0)
        {
            return Kit.Part(parent, paint.ToString(), form, paint, new Vector3(x, y, z),
                new Vector3(w, h, d), Quaternion.Euler(pitch, yaw, roll));
        }

        protected Transform Drum(Transform parent, Finish paint, float x, float y, float z,
            float diameter, float length, float pitch = 0, float roll = 0) =>
            Solid(parent, paint, x, y, z, diameter, length, diameter, Cylinder, pitch, 0, roll);

        protected Transform Filter(Transform parent)
        {
            var filter = Pivot(parent, "HEPA cartridge");
            Drum(filter, White, 0, 0, 0, .306f, .193f);
            Drum(filter, Petrol, 0, -.095f, 0, .323f, .021f);
            Drum(filter, Petrol, 0, .095f, 0, .323f, .021f);
            Drum(filter, Graphite, 0, .106f, 0, .242f, .009f);
            for (int k = 0; k < 20; k++)
            {
                float phi = k * 18;
                Solid(filter, Alloy, Mathf.Sin(phi * Mathf.Deg2Rad) * .152f, 0, Mathf.Cos(phi * Mathf.Deg2Rad) * .152f,
                    .012f, .173f, .01f, Box, 0, phi);
            }
            return filter;
        }
    }
}
