using UnityEngine;

namespace FactoryTwin
{
    public enum Finish
    {
        Concrete, Enamel, Alloy, Steel, Graphite, Rubber, Yellow, Orange, Petrol,
        White, Stripe, Crate, Blue, Pine, Teal, Red, Green, Amber, Screen, Lamp,
        Sky, Glass, Panel, Tread, DarkGlass, Charcoal, Waybill
    }

    public enum Shape { Box, Case, Cylinder, Pin, Sphere }

    // Packaged as part of the imported workshop. Moving assemblies reuse the same materials.
    public sealed class FactoryKit : MonoBehaviour
    {
        public Material[] finishes;
        public Mesh[] shapes;
        public Transform roof, front, back, left, right;
        public Cubemap environment;

        public Transform Part(Transform parent, string label, Shape shape, Finish material,
            Vector3 position, Vector3 size, Quaternion rotation = default)
        {
            var part = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            var t = part.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            if (rotation != default) t.localRotation = rotation;
            t.localScale = size;
            part.GetComponent<MeshFilter>().sharedMesh = shapes[(int)shape];
            part.GetComponent<MeshRenderer>().sharedMaterial = finishes[(int)material];
            return t;
        }
    }
}
