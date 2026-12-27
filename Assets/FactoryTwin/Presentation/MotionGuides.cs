using FactoryTwin.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace FactoryTwin
{
    // Planned paths are visual aids. AGVs still reserve a single segment in the simulation.
    public sealed class MotionGuides : AssemblyParts
    {
        readonly LineRenderer[] routes = new LineRenderer[2];
        readonly Transform[] stops = new Transform[2];
        readonly LineRenderer tool;
        readonly Transform root;

        public MotionGuides(FactoryKit kit, Transform parent) : base(kit)
        {
            root = Pivot(parent, "Planned motion");
            tool = Path("Tool centre path", Finish.Green, .015f);
            // Only the outbound waypoints are needed. The return traverses the same segments.
            float[] phases = { .16f, .34f, .46f, .58f, .70f };
            tool.positionCount = phases.Length;
            for (int i = 0; i < phases.Length; i++)
            {
                var p = ArmKinematics.Path(phases[i]).Tip;
                tool.SetPosition(i, new Vector3(p.X, p.Y, p.Z));
            }
            for (int i = 0; i < 2; i++)
            {
                var paint = i == 0 ? Finish.Green : Finish.Amber;
                routes[i] = Path("AGV 0" + (i + 1) + " route", paint, .121f);
                stops[i] = Drum(root, paint, 0, 0, 0, .46f, .019f);
                stops[i].gameObject.SetActive(false);
            }
        }

        LineRenderer Path(string label, Finish paint, float width)
        {
            var line = Pivot(root, label).gameObject.AddComponent<LineRenderer>();
            line.enabled = false;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.generateLightingData = true;
            line.sharedMaterial = Kit.finishes[(int)paint];
            line.widthMultiplier = width;
            line.numCornerVertices = 4;
            line.numCapVertices = 4;
            line.useWorldSpace = true;
            return line;
        }

        static Vector3 Node(int index) => new Vector3(PlantLayout.X[index], .052f, PlantLayout.Z[index]);

        public void Show(Plant state, LineView view, int selected, bool both)
        {
            tool.enabled = selected == Plant.Robot;
            for (int i = 0; i < 2; i++)
            {
                var route = routes[i];
                var car = state.Carts[i];
                int end = car.Destination;
                bool show = (both || selected == Plant.CartA + i) && (car.Next != car.At || car.At != end);
                route.enabled = show;
                stops[i].gameObject.SetActive(show);
                if (!show) continue;
                int next = car.Next, length = 1;
                for (int n = next; n != end; n = PlantLayout.Next(n, end)) length++;
                if (car.At != next) length++;
                route.positionCount = length;
                var position = view.Location(Plant.CartA + i);
                position.y = .052f;
                route.SetPosition(0, position);
                int index = 1;
                if (car.At != next) route.SetPosition(index++, Node(next));
                while (next != end)
                {
                    next = PlantLayout.Next(next, end);
                    route.SetPosition(index++, Node(next));
                }
                stops[i].position = Node(end);
            }
        }
    }
}
