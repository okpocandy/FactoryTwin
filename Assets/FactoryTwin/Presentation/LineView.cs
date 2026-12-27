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
        readonly Product reject;
        readonly ControlDesk desk;
        readonly Transform[] progress = new Transform[6];
        readonly MeshRenderer[] screens = new MeshRenderer[6];
        readonly Transform[] kits = new Transform[Plant.KitCapacity], packed = new Transform[Plant.OutputCapacity];
        readonly Transform[] carriers = new Transform[2], pallets = new Transform[2];
        readonly Transform[,] cargo = new Transform[2, 5];
        readonly MeshRenderer[,,] chargeBars = new MeshRenderer[2, 2, 4];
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
            desk = new ControlDesk(Movables);
            Robot = new RobotRig(kit, Movables);
            for (int i = 0; i < flow.Length; i++)
            {
                float x = PlantLayout.StationX(i);
                flow[i] = NewProduct(Movables);
                indicators[i] = Drum(Movables, Green, x + .9f, 2.7f, -1.04f, .108f, .161f).GetComponent<MeshRenderer>();
                progress[i] = Solid(Movables, Teal, x + .9f, 1.465f, -1.192f, .01f, .023f, .01f, Box);
                screens[i] = progress[i].GetComponent<MeshRenderer>();
                PostCap(x + .9f);
            }

            reject = NewProduct(Movables);
            reject.Root.name = "Inspection • NG hold";
            reject.Carton.gameObject.SetActive(false);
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
            Solid(box, Waybill, -.142f, .265f, -.298f, .218f, .13f, .011f, Box);
            Solid(box, Waybill, -.142f, .264f, .298f, .218f, .13f, .011f, Box);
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
            // Rubber runners, captive fasteners and a recessed lifting plate.
            Solid(t, Tread, 0, .557f, -.035f, .52f, .008f, .997f, Box);
            Solid(t, Graphite, 0, .564f, -.022f, .35f, .008f, .633f, Box);
            Solid(t, Panel, 0, .569f, -.022f, .317f, .007f, .602f, Box);
            for (int rib = -3; rib <= 3; rib++)
                Solid(t, Rubber, 0, .574f, -.022f + rib * .074f, .226f, .006f, .013f, Box);
            for (int side = -1; side <= 1; side += 2)
            {
                Solid(t, Graphite, side * .333f, .558f, -.035f, .104f, .009f, 1.08f, Box);
                Solid(t, Rubber, side * .333f, .566f, -.035f, .075f, .019f, 1.02f);
                Solid(t, Alloy, side * .467f, .561f, -.035f, .02f, .017f, 1.099f);
                Solid(t, Yellow, side * .403f, .518f, .645f, .128f, .03f, .098f);
                Drum(t, Red, side * .403f, .547f, .645f, .062f, .036f);
                Solid(t, Rubber, side * .53f, .261f, .677f, .063f, .094f, .12f);
                Solid(t, DarkGlass, side * .567f, .261f, .677f, .015f, .068f, .098f);
                Solid(t, Graphite, side * .547f, .296f, 0, .051f, .14f, .847f);
                Solid(t, White, side * .579f, .293f, -.207f, .017f, .083f, .216f);
                Solid(t, DarkGlass, side * .576f, .297f, .23f, .013f, .09f, .277f);
                for (int led = 0; led < 4; led++)
                    chargeBars[i, (side + 1) / 2, led] = Solid(t, Teal, side * .585f, .297f, .154f + led * .043f,
                        .011f, .042f, .029f, Box).GetComponent<MeshRenderer>();
                for (int band = 0; band <= i; band++)
                    Solid(t, Petrol, side * .589f, .293f, -.243f + band * .063f, .009f, .064f, .035f, Box, -18);
                for (int axle = -1; axle <= 1; axle += 2)
                {
                    Drum(t, Graphite, side * .419f, .56f, axle * .516f - .035f, .049f, .009f);
                    Drum(t, Alloy, side * .419f, .566f, axle * .516f - .035f, .03f, .007f);
                    Drum(t, Rubber, side * .464f, .139f, axle * .485f, .273f, .136f, 0, 90);
                    Drum(t, Alloy, side * .533f, .14f, axle * .485f, .162f, .033f, 0, 90);
                    Drum(t, Graphite, side * .554f, .14f, axle * .485f, .088f, .026f, 0, 90);
                    Solid(t, Rubber, side * .33f, .309f, axle * .771f, .307f, .105f, .029f);
                    Solid(t, axle > 0 ? Lamp : Red, side * .33f, .313f, axle * .773f, .25f, .068f, .031f);
                }
            }
            Solid(t, Rubber, 0, .29f, -.777f, .357f, .101f, .025f);
            for (int slot = -2; slot <= 2; slot++)
                Solid(t, Steel, slot * .056f, .289f, -.794f, .018f, .077f, .013f, Box, 0, 0, -18);
            Solid(t, Rubber, 0, .273f, .773f, .293f, .174f, .067f);
            Solid(t, DarkGlass, 0, .276f, .808f, .247f, .094f, .021f);
            Drum(t, Graphite, 0, .572f, .623f, .203f, .197f);
            Drum(t, Alloy, 0, .603f, .623f, .213f, .014f);
            Drum(t, Rubber, 0, .689f, .623f, .203f, .019f);
            indicators[Plant.CartA + i] = Drum(t, Green, 0, .653f, .623f, .208f, .056f).GetComponent<MeshRenderer>();
            var stack = pallets[i] = Pivot(t, "Load", 0, .577f, -.096f);
            for (int j = 0; j < 5; j++)
            {
                var tote = cargo[i, j] = Pivot(stack, "Tote", j == 4 ? 0 : j % 2 * .441f - .22f, .169f + j / 4 * .345f, j == 4 ? 0 : j / 2 * .482f - .241f);
                Solid(tote, Blue, 0, 0, 0, .421f, .331f, .46f);
                Solid(tote, Waybill, .04f, .034f, -.233f, .19f, .108f, .018f, Box);
                Solid(tote, Waybill, .04f, .034f, .233f, .19f, .108f, .018f, Box);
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

        float RejectAge(Plant plant, float alpha)
        {
            for (int id = plant.Started; id >= plant.OldestId; id--)
            {
                var u = plant.FindUnit(id);
                if (u.Inspected == 0) continue;
                float age = (plant.Tick - u.Inspected + alpha) / Plant.Hz;
                if (age >= 5) break;
                if (u.Rejected) return age;
            }
            return -1;
        }

        public void Show(Plant plant, float alpha, float dt)
        {
            desk.Show(plant);
            float age = RejectAge(plant, alpha);
            reject.Root.gameObject.SetActive(age >= 0);
            if (age >= 0)
                reject.Root.localPosition = new Vector3(PlantLayout.StationX(Plant.Tester), .938f,
                    Mathf.SmoothStep(0, -1.362f, age / .94f));
            for (int i = 0; i < indicators.Length; i++)
            {
                var material = i == Plant.Tester && age >= 0 && age < 2 ? Red : Indicator(plant.Status(i));
                var m = Kit.finishes[(int)material];
                if (indicators[i].sharedMaterial != m) indicators[i].sharedMaterial = m;
                if (i < progress.Length)
                {
                    var cell = plant.Cells[i];
                    float amount = i == Plant.Intake ? (float)plant.Kits / Plant.KitCapacity :
                        i == Plant.Buffer ? (float)plant.Packed / Plant.OutputCapacity :
                        i == Plant.Driver && plant.CellFault ? 1f : Work(cell, alpha);
                    float width = .012f + .382f * amount;
                    progress[i].localScale = new Vector3(width, .023f, .01f);
                    progress[i].localPosition = new Vector3(PlantLayout.StationX(i) + .703f + width * .5f, 1.465f, -1.192f);
                    if (screens[i].sharedMaterial != m) screens[i].sharedMaterial = m;
                }
            }
            for (int i = 0; i < flow.Length; i++)
            {
                var cell = plant.Cells[i];
                var p = flow[i];
                p.Root.gameObject.SetActive(cell.Part != 0);
                if (cell.Part == 0) continue;
                float f = i == Plant.Driver && plant.CellFault && cell.Transit == 0 ? 0 : alpha;
                float x = PlantLayout.StationX(i) - Mathf.Max(0, cell.Transit - f) * (3.6f / Plant.Transfer);
                // Stage the next housing on the inlet until the previous one clears its footprint.
                if (i == Plant.Intake) x -= Mathf.Max(0, .76f - (cell.Work + f) * (3.6f / Plant.Transfer));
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
            int atBuffer = plant.Packed;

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
                for (int led = 0; led < 4; led++)
                {
                    var paint = cart.Charge <= 2500 * led ? Steel : cart.Charge < 1650 ? Amber : Teal;
                    var material = Kit.finishes[(int)paint];
                    if (chargeBars[i, 0, led].sharedMaterial != material)
                        chargeBars[i, 0, led].sharedMaterial = chargeBars[i, 1, led].sharedMaterial = material;
                }
                // The physical transfer spans the existing 1.2 s loading dwell. Ownership only
                // changes on the last tick. At pickup the same pallet starts on the roller table.
                int load = cart.Load;
                var deck = carriers[i].TransformPoint(new Vector3(0, .577f, -.096f));
                var table = new Vector3(PlantLayout.X[cart.At], .577f, -1.39f);
                float reach = 0;
                if (cart.Dwell > 0)
                {
                    float phase = (cart.Dwell + (plant.CartFault && i == 1 ? 0 : alpha)) / Plant.Exchange;
                    reach = Mathf.SmoothStep(0, 1, cart.Load > 0 ? phase : 1 - phase);
                    if (cart.Load == 0)
                    {
                        load = Mathf.Min(plant.Payload, cart.Job == Job.Supply ? Plant.KitCapacity - plant.Kits : plant.Packed);
                        if (cart.Job == Job.Ship) atBuffer -= load;
                    }
                }
                pallets[i].SetPositionAndRotation(Vector3.Lerp(deck, table, reach), carriers[i].rotation);
                int loadKey = load + (cart.Job == Job.Ship ? 10 : 0);
                if (cargoShown[i] != loadKey)
                {
                    cargoShown[i] = loadKey;
                    pallets[i].gameObject.SetActive(load > 0);
                    for (int j = 0; j < 5; j++)
                    {
                        var item = cargo[i, j];
                        item.gameObject.SetActive(j < load);
                        var renderer = item.GetChild(0).GetComponent<MeshRenderer>();
                        renderer.sharedMaterial = Kit.finishes[(int)(cart.Job == Job.Ship ? Crate : Blue)];
                    }
                }
            }
            for (int i = 0; i < packed.Length; i++) packed[i].gameObject.SetActive(i < atBuffer);
        }
    }
}
