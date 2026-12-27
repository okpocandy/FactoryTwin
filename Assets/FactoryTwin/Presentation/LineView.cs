using FactoryTwin.Simulation;
using UnityEngine;
using static FactoryTwin.Finish;
using static FactoryTwin.Shape;

namespace FactoryTwin
{
    public sealed class LineView : AssemblyParts
    {
        sealed class Product
        {
            public Transform Root, Shell, Carton, Insert, Lid;
        }

        readonly Product[] flow = new Product[6];
        readonly Transform[] kits = new Transform[Plant.KitCapacity], packed = new Transform[Plant.OutputCapacity];
        readonly Transform[] carriers = new Transform[2], pallets = new Transform[2];
        readonly Transform[,] cargo = new Transform[2, 5];
        readonly int[] cargoShown = { -1, -1 };
        readonly MeshRenderer[] indicators = new MeshRenderer[8];
        readonly Transform spindle, laser, seal;
        public RobotRig Robot { get; }
        public Transform Movables { get; }
        public Vector3 Location(int id) => id < Plant.CartA
            ? new Vector3(PlantLayout.StationX(id), 1.18f, id == Plant.Robot ? .75f : 0)
            : carriers[id - Plant.CartA].position + Vector3.up * .43f;

        public LineView(FactoryKit kit, Transform parent) : base(kit)
        {
            Movables = Pivot(parent, "Line A • playback");
            Robot = new RobotRig(kit, Movables);
            for (int i = 0; i < flow.Length; i++)
            {
                float x = PlantLayout.StationX(i);
                flow[i] = NewProduct(Movables);
                indicators[i] = Drum(Movables, Green, x + .9f, 2.7f, -1.04f, .108f, .161f).GetComponent<MeshRenderer>();
                PostCap(x + .9f);
            }

            spindle = Pivot(Movables, "Driver slide", PlantLayout.StationX(2), 1.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                Drum(spindle, Alloy, s * .25f, 0, 0, .083f, .45f);
                Drum(spindle, Rubber, s * .25f, -.19f, 0, .113f, .116f);
                Drum(spindle, Steel, s * .25f, -.27f, 0, .041f, .078f);
            }
            laser = Solid(Movables, Green, PlantLayout.StationX(3), 1.43f, 0, .018f, .014f, .67f, Box);
            seal = Solid(Movables, Graphite, PlantLayout.StationX(4), 1.74f, 0, .86f, .135f, .72f);
            for (int i = 0; i < kits.Length; i++)
            {
                var t = kits[i] = Pivot(Movables, "Kit " + (i + 1), -9.68f + i % 3 * .68f, 1.071f + i / 3 * .26f, 1.11f);
                Solid(t, Blue, 0, 0, 0, .614f, .249f, .645f);
                Solid(t, Petrol, 0, .09f, 0, .644f, .044f, .676f);
                Solid(t, White, .1f, -.023f, -.327f, .224f, .091f, .02f, Box);
            }
            for (int i = 0; i < packed.Length; i++)
            {
                packed[i] = Parcel(Movables);
                packed[i].localPosition = new Vector3(8.29f + i % 3 * .715f, .942f + i / 3 * .537f, 1.21f);
            }
            for (int i = 0; i < carriers.Length; i++) MakeVehicle(i);
        }

        void PostCap(float x)
        {
            Drum(Movables, Graphite, x, 2.798f, -1.04f, .122f, .048f);
            Drum(Movables, Alloy, x, 2.696f, -1.04f, .113f, .011f);
        }

        Transform Parcel(Transform parent)
        {
            var box = Pivot(parent, "Box");
            Solid(box, Crate, 0, .261f, 0, .632f, .522f, .586f);
            Solid(box, Pine, .068f, .265f, 0, .091f, .526f, .592f, Box);
            Solid(box, White, -.142f, .265f, -.298f, .2f, .144f, .011f, Box);
            Solid(box, Graphite, -.143f, .291f, -.306f, .14f, .047f, .012f, Box);
            return box;
        }

        Product NewProduct(Transform parent)
        {
            var p = new Product { Root = Pivot(parent, "Aero • unit") };
            p.Carton = Parcel(p.Root);
            p.Shell = Pivot(p.Root, "Housing");
            Solid(p.Shell, Charcoal, 0, .037f, 0, .638f, .074f, .604f);
            Drum(p.Shell, Graphite, 0, .102f, 0, .452f, .056f);
            Drum(p.Shell, Enamel, 0, .177f, 0, .468f, .111f);
            Drum(p.Shell, DarkGlass, 0, .23f, 0, .412f, .04f);
            p.Insert = Pivot(p.Shell, "Fitted filter", 0, .249f, 0);
            Drum(p.Insert, Petrol, 0, .038f, 0, .33f, .082f);
            p.Lid = Pivot(p.Shell, "Vent cap");
            Drum(p.Lid, White, 0, .331f, 0, .462f, .224f);
            Drum(p.Lid, Graphite, 0, .447f, 0, .37f, .018f);
            Drum(p.Lid, Alloy, 0, .457f, 0, .165f, .012f);
            for (int j = 0; j < 10; j++)
                Solid(p.Lid, Alloy, 0, .456f, 0, .378f, .012f, .012f, Box, 0, j * 18);
            Solid(p.Lid, Teal, 0, .332f, -.234f, .096f, .027f, .012f, Box);
            return p;
        }

        void MakeVehicle(int i)
        {
            var t = carriers[i] = Pivot(Movables, "AGV 0" + (i + 1));
            Solid(t, Rubber, 0, .191f, 0, 1.044f, .254f, 1.475f);
            Solid(t, Yellow, 0, .319f, 0, 1.107f, .283f, 1.551f);
            Solid(t, Graphite, 0, .455f, 0, 1.068f, .106f, 1.482f);
            Solid(t, Steel, 0, .525f, -.036f, .97f, .062f, 1.187f);
            for (int side = -1; side <= 1; side += 2)
            {
                Solid(t, Graphite, side * .547f, .296f, 0, .051f, .14f, .847f);
                Solid(t, White, side * .579f, .293f, -.207f, .017f, .083f, .216f);
                for (int axle = -1; axle <= 1; axle += 2)
                {
                    Drum(t, Rubber, side * .464f, .139f, axle * .485f, .273f, .136f, 0, 90);
                    Drum(t, Alloy, side * .533f, .14f, axle * .485f, .162f, .033f, 0, 90);
                    Solid(t, axle > 0 ? Lamp : Red, side * .33f, .313f, axle * .773f, .25f, .068f, .031f);
                }
            }
            Solid(t, Rubber, 0, .273f, .773f, .293f, .174f, .067f);
            Drum(t, Graphite, 0, .572f, .623f, .203f, .197f);
            indicators[Plant.CartA + i] = Drum(t, Green, 0, .653f, .623f, .189f, .064f).GetComponent<MeshRenderer>();
            var stack = pallets[i] = Pivot(t, "Load", 0, .57f, -.096f);
            for (int j = 0; j < 5; j++)
            {
                var tote = cargo[i, j] = Pivot(stack, "Tote", j == 4 ? 0 : j % 2 * .441f - .22f, .169f + j / 4 * .345f, j == 4 ? 0 : j / 2 * .482f - .241f);
                Solid(tote, Blue, 0, 0, 0, .421f, .331f, .46f);
                Solid(tote, White, .04f, .034f, -.233f, .19f, .108f, .018f, Box);
                Solid(tote, Pine, 0, .16f, 0, .089f, .027f, .472f, Box);
            }
        }

        static float Work(Cell cell, float fraction)
        {
            if (cell.Transit > 0 || cell.Part == 0) return 0;
            return Mathf.Clamp01((cell.Work + fraction) / cell.Required);
        }

        public static Finish Indicator(Condition status)
        {
            switch (status)
            {
                case Condition.Fault: case Condition.Offline: return Red;
                case Condition.Blocked: case Condition.Service: return Amber;
                case Condition.Charging: return Teal;
                case Condition.Waiting: return Blue;
                default: return Green;
            }
        }

        public void Show(Plant plant, float alpha, float dt)
        {
            for (int i = 0; i < indicators.Length; i++)
            {
                var m = Kit.finishes[(int)Indicator(plant.Status(i))];
                if (indicators[i].sharedMaterial != m) indicators[i].sharedMaterial = m;
            }
            for (int i = 0; i < flow.Length; i++)
            {
                var cell = plant.Cells[i];
                var p = flow[i];
                p.Root.gameObject.SetActive(cell.Part != 0);
                if (cell.Part == 0) continue;
                float f = i == Plant.Driver && plant.CellFault ? 0 : alpha;
                float x = PlantLayout.StationX(i) - Mathf.Max(0, cell.Transit - f) * (3.6f / Plant.Transfer);
                p.Root.localPosition = new Vector3(x, .938f, 0);
                float progress = Work(cell, f);
                bool carton = i > Plant.Packer || (i == Plant.Packer && progress >= .54f);
                p.Shell.gameObject.SetActive(!carton);
                p.Carton.gameObject.SetActive(carton);
                p.Insert.gameObject.SetActive(i > Plant.Robot || (i == Plant.Robot && progress >= .72f));
                p.Lid.gameObject.SetActive(i > Plant.Driver || (i == Plant.Driver && progress >= .49f));
            }
            Robot.Evaluate(Work(plant.Cells[Plant.Robot], alpha), plant.Kits > 0 || plant.Cells[Plant.Robot].Part > 0);
            float drive = Work(plant.Cells[Plant.Driver], plant.CellFault ? 0 : alpha);
            spindle.localPosition = new Vector3(PlantLayout.StationX(2), 1.8f - Mathf.Sin(drive * Mathf.PI) * .188f, 0);
            float scan = Work(plant.Cells[Plant.Tester], alpha);
            laser.gameObject.SetActive(scan > 0 && scan < 1);
            laser.localPosition = new Vector3(PlantLayout.StationX(3) + (scan - .5f) * .58f, 1.43f, 0);
            seal.localPosition = new Vector3(PlantLayout.StationX(4), 1.74f - Mathf.Sin(Work(plant.Cells[4], alpha) * Mathf.PI) * .2f, 0);
            for (int i = 0; i < kits.Length; i++) kits[i].gameObject.SetActive(i < plant.Kits);
            for (int i = 0; i < packed.Length; i++) packed[i].gameObject.SetActive(i < plant.Packed);

            for (int i = 0; i < carriers.Length; i++)
            {
                var cart = plant.Carts[i];
                var pos = new Vector3(cart.X, 0, cart.Z);
                if (cart.At != cart.Next)
                {
                    var target = new Vector3(PlantLayout.X[cart.Next], 0, PlantLayout.Z[cart.Next]);
                    var basis = new Vector3(PlantLayout.X[cart.At], 0, PlantLayout.Z[cart.At]);
                    var rot = Quaternion.LookRotation(target - basis);
                    carriers[i].rotation = dt > 0 ? Quaternion.RotateTowards(carriers[i].rotation, rot, 330f * dt) : rot;
                    if (!plant.CartFault || i == 0) pos = Vector3.MoveTowards(pos, target, alpha * (plant.FleetPlus ? .235f : .18f));
                }
                carriers[i].position = pos;
                int loadKey = cart.Load + (cart.Job == Job.Ship ? 10 : 0);
                if (cargoShown[i] != loadKey)
                {
                    cargoShown[i] = loadKey;
                    pallets[i].gameObject.SetActive(cart.Load > 0);
                    for (int j = 0; j < 5; j++)
                    {
                        var item = cargo[i, j];
                        item.gameObject.SetActive(j < cart.Load);
                        var renderer = item.GetChild(0).GetComponent<MeshRenderer>();
                        renderer.sharedMaterial = Kit.finishes[(int)(cart.Job == Job.Ship ? Crate : Blue)];
                    }
                }
            }
        }
    }
}
