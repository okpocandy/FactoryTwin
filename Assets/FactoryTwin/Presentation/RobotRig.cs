using FactoryTwin.Simulation;
using UnityEngine;
using static FactoryTwin.Finish;
using static FactoryTwin.Shape;
using static FactoryTwin.Simulation.ArmKinematics;

namespace FactoryTwin
{
    public sealed class RobotRig : AssemblyParts
    {
        readonly Transform[] axes = new Transform[6];
        readonly Transform[] fingers = new Transform[2];
        readonly Transform[] hose = new Transform[16];
        readonly Transform cartridge;
        public Transform Tip { get; }
        public Joints Angles { get; private set; }
        public bool Reachable { get; private set; }
        public float ErrorMm { get; private set; }
        public float Phase { get; private set; }

        public RobotRig(FactoryKit kit, Transform parent) : base(kit)
        {
            var root = Pivot(parent, "R-02 • Six axis arm", BaseX, 0, BaseZ);
            Drum(root, Graphite, 0, .702f, 0, .77f, .14f);
            Drum(root, Yellow, 0, .82f, 0, .72f, .174f);
            Drum(root, Rubber, 0, .924f, 0, .731f, .053f);

            var baseAxis = axes[0] = Pivot(root, "J1 · waist", 0, Shoulder);
            Drum(baseAxis, Yellow, 0, -.167f, 0, .692f, .2f);
            Solid(baseAxis, Yellow, .087f, -.102f, .012f, .623f, .325f, .592f);
            Solid(baseAxis, Graphite, -.284f, -.094f, .032f, .195f, .245f, .335f);
            Solid(baseAxis, Alloy, -.385f, -.084f, .032f, .027f, .167f, .272f);
            var upper = axes[1] = Pivot(baseAxis, "J2 · shoulder", Offset, 0);
            Bearing(upper, .525f, .525f);
            Solid(upper, Yellow, .445f, .013f, 0, .888f, .32f, .313f);
            Solid(upper, Yellow, .345f, .019f, 0, .574f, .395f, .377f);
            Solid(upper, Charcoal, .545f, 0, -.196f, .32f, .123f, .026f);
            Solid(upper, White, .543f, 0, -.211f, .22f, .045f, .008f, Box);
            Solid(upper, Yellow, .827f, .055f, 0, .365f, .247f, .298f);
            Drum(upper, Graphite, .482f, .251f, .072f, .105f, .457f, 0, 90);
            Drum(upper, Alloy, .835f, .251f, .072f, .062f, .32f, 0, 90);
            Solid(upper, Yellow, .972f, .18f, .072f, .121f, .18f, .147f);

            var elbow = axes[2] = Pivot(upper, "J3 · elbow", Upper);
            Bearing(elbow, .43f, .503f);
            Solid(elbow, Yellow, .18f, .021f, 0, .402f, .354f, .353f);
            Solid(elbow, Graphite, -.17f, -.07f, 0, .24f, .254f, .258f);
            Drum(elbow, Graphite, .395f, 0, 0, .296f, .093f, 0, 90);

            var roll = axes[3] = Pivot(elbow, "J4 · forearm", .398f);
            Drum(roll, Yellow, .202f, 0, 0, .282f, .353f, 0, 90);
            Drum(roll, Yellow, .441f, 0, 0, .216f, .16f, 0, 90);
            Drum(roll, Rubber, .341f, 0, 0, .292f, .036f, 0, 90);
            Drum(roll, Alloy, .39f, 0, 0, .256f, .052f, 0, 90);
            Solid(roll, Yellow, .522f, 0, 0, .199f, .231f, .224f);

            var wrist = axes[4] = Pivot(roll, "J5 · wrist", Fore - .398f);
            Bearing(wrist, .223f, .275f);
            Drum(wrist, Yellow, .105f, 0, 0, .186f, .153f, 0, 90);
            var flange = axes[5] = Pivot(wrist, "J6 · flange");
            Drum(flange, Rubber, .175f, 0, 0, .222f, .066f, 0, 90);
            Drum(flange, Alloy, .212f, 0, 0, .192f, .043f, 0, 90);
            Solid(flange, Charcoal, .269f, 0, 0, .092f, .23f, .435f);
            Solid(flange, Graphite, .335f, 0, 0, .056f, .135f, .344f);
            Tip = Pivot(flange, "TCP", Tool);
            for (int i = 0; i < 2; i++)
            {
                var jaw = fingers[i] = Pivot(flange, "Finger " + (i + 1));
                Solid(jaw, Alloy, .403f, 0, 0, .186f, .087f, .031f);
                Solid(jaw, Rubber, .465f, 0, i == 0 ? .018f : -.018f, .095f, .092f, .017f);
            }
            cartridge = Filter(parent);
            for (int i = 0; i < hose.Length; i++)
                hose[i] = Solid(parent, Rubber, 0, 0, 0, .05f, 1, .05f, Pin);
            Evaluate(0, true);
        }

        void Bearing(Transform parent, float diameter, float width)
        {
            Drum(parent, Yellow, 0, 0, 0, diameter, width, 90);
            for (int s = -1; s <= 1; s += 2)
            {
                Drum(parent, Graphite, 0, 0, s * width * .5f, diameter * .827f, .062f, 90);
                Drum(parent, Alloy, 0, 0, s * (width * .5f + .037f), diameter * .535f, .042f, 90);
                Drum(parent, Charcoal, 0, 0, s * (width * .5f + .058f), diameter * .331f, .016f, 90);
                for (int i = 0; i < 6; i++)
                {
                    float r = i * Mathf.PI / 3;
                    Solid(parent, Alloy, Mathf.Cos(r) * diameter * .335f, Mathf.Sin(r) * diameter * .335f,
                        (width * .5f + .031f) * s, .024f, .019f, .024f, Pin, 90);
                }
            }
        }

        public void Evaluate(float phase, bool supply)
        {
            Phase = phase;
            var target = Path(phase);
            Reachable = TrySolve(target, out var j);
            if (!Reachable) return;
            Angles = j;
            axes[0].localRotation = Quaternion.AngleAxis(j.J1, Vector3.up);
            axes[1].localRotation = Quaternion.AngleAxis(j.J2, Vector3.forward);
            axes[2].localRotation = Quaternion.AngleAxis(j.J3, Vector3.forward);
            axes[3].localRotation = Quaternion.AngleAxis(j.J4, Vector3.right);
            axes[4].localRotation = Quaternion.AngleAxis(j.J5, Vector3.forward);
            axes[5].localRotation = Quaternion.AngleAxis(j.J6, Vector3.right);
            ErrorMm = 1000 * Vector3.Distance(Tip.position, new Vector3(target.Tip.X, target.Tip.Y, target.Tip.Z));
            float tighten = Mathf.Clamp01(Mathf.Min((phase - .16f) / .04f, (.745f - phase) / .033f));
            float gap = Mathf.Lerp(.233f, .183f, tighten);
            fingers[0].localPosition = Vector3.back * gap;
            fingers[1].localPosition = Vector3.forward * gap;
            bool carrying = phase >= .2f && phase < .72f;
            cartridge.gameObject.SetActive(carrying || (supply && phase < .2f));
            if (carrying)
                cartridge.SetPositionAndRotation(Tip.position + Tip.right * .107f, Tip.rotation * Quaternion.Euler(0, 0, 90));
            else cartridge.SetPositionAndRotation(new Vector3(BaseX + 1.14f, 1.132f, 1.41f), Quaternion.identity);

            // Flexible conduit bows over the elbow; the segments follow the joint pivots.
            Vector3 a = axes[0].TransformPoint(new Vector3(-.305f, -.05f, .19f));
            Vector3 b = axes[2].position + Vector3.up * .78f - axes[0].right * .7f;
            Vector3 c = axes[3].position + Vector3.up * .45f;
            Vector3 d = axes[3].TransformPoint(new Vector3(.21f, .13f, 0));
            Vector3 last = a;
            for (int i = 0; i < hose.Length; i++)
            {
                float t = (i + 1f) / hose.Length, s = 1 - t;
                var end = a * (s*s*s) + b * (3*s*s*t) + c * (3*s*t*t) + d * (t*t*t);
                var delta = end - last;
                hose[i].SetPositionAndRotation((last + end) * .5f, Quaternion.FromToRotation(Vector3.up, delta));
                hose[i].localScale = new Vector3(.052f, delta.magnitude + .013f, .052f);
                last = end;
            }
        }
    }
}
