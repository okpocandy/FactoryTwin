using System;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using FactoryTwin.Simulation;

static class Program
{
    static readonly JsonSerializerOptions Wire = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
    static int tests;

    public static void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception(reason);
        tests++;
    }

    static void Audit(Plant p)
    {
        var a = p.Carts[0];
        var b = p.Carts[1];
        Check(a.At != b.At && a.Next != b.At && a.At != b.Next && a.Next != b.Next, "Segment overlap");
        Check(p.Kits >= 0 && p.Kits <= Plant.KitCapacity && p.Packed >= 0 && p.Packed <= Plant.OutputCapacity, "Buffer overflow");
        int products = p.Scrap + p.Packed + p.Delivered;
        int stock = p.Started + p.Kits;
        foreach (var cart in p.Carts)
        {
            if (cart.Job == Job.Supply) stock += cart.Load;
            if (cart.Job == Job.Ship) products += cart.Load;
        }
        foreach (var cell in p.Cells) if (cell.Part != 0) products++;
        Check(stock == p.Inbound && products == p.Started, "Lost or double-counted part at " + p.Tick);
    }

    static Plant Run(int mission, bool assist, params Order[] actions)
        => RunShift(mission, assist, false, actions);

    static Plant RunShift(int mission, bool assist, bool accept, params Order[] actions)
    {
        var p = Plant.Create(Mode.Career, mission);
        foreach (var action in actions) Check(p.Issue(action), "Rejected " + action);
        while (p.Result == Result.Running)
        {
            if (assist && p.CellFault && p.RepairLeft == 0) p.Issue(Order.Service);
            if (assist && p.CartFault && p.CartRepairLeft == 0) p.Issue(Order.RestoreFleet);
            if (accept && p.CanDecide) Check(p.Issue(Order.AcceptExtra), "Extra order refused");
            p.Step();
            Audit(p);
        }
        Check(p.Started <= Plant.TraceCapacity && p.Traces.Count(u => u.Shipped > 0) == p.Delivered &&
            p.Traces.Count(u => u.Rejected) == p.Scrap && p.IsValid(), "Career trace mismatch " + mission);
        int end = p.Tick;
        p.Step();
        Check(p.Tick == end && !p.Issue(Order.Fast), "Finished shift changed");
        return p;
    }

    static void CheckOffers()
    {
        var probe = Plant.Create(Mode.Career, 1);
        Check(!probe.Issue(Order.AcceptExtra) && !probe.Issue(Order.DeclineExtra), "Offer opened early");
        probe = probe.Forecast(probe.Contract.OfferStart);
        Check(probe.CanDecide, "Offer did not open");
        var accepted = probe.Forecast(0, Order.AcceptExtra);
        var declined = probe.Forecast(0, Order.DeclineExtra);
        var expired = probe.Forecast(45);
        Check(!expired.CanDecide && !expired.Issue(Order.AcceptExtra) && expired.Target == probe.Target, "Expired");
        Check(!declined.CanDecide && !declined.Issue(Order.AcceptExtra) && declined.Reward == probe.Reward, "Declined");
        Check(!accepted.Issue(Order.DeclineExtra) && !accepted.Issue(Order.AcceptExtra) && probe.CanDecide, "Decision mutated");
        Check(accepted.Target == probe.Target + 5 && accepted.Reward == probe.Reward + 430, "Extra pricing");
        var failure = RunShift(1, true, true);
        Console.WriteLine($"Extra 2, standard | {failure.Result} {failure.Delivered}/{failure.Target} @ {failure.Seconds:F1}s, net {failure.NetIncome}");
        Order[][] extraStrategy =
        {
            Array.Empty<Order>(),
            new[] { Order.Fast, Order.TogglePrecision },
            new[] { Order.Fast, Order.TogglePrecision, Order.UpgradeFleet },
            new[] { Order.Fast, Order.TogglePrecision, Order.UpgradeVision },
            new[] { Order.Fast, Order.TogglePrecision, Order.UpgradeFleet, Order.UpgradeVision },
            new[] { Order.Fast, Order.UpgradeCell, Order.UpgradeFleet },
            new[] { Order.Slow, Order.TogglePrecision, Order.UpgradeCell },
            new[] { Order.Fast, Order.TogglePrecision, Order.UpgradeCell, Order.UpgradeFleet, Order.UpgradeVision }
        };
        int won = 0;
        for (int i = 1; i < Contract.All.Length; i++)
        {
            var result = RunShift(i, true, true, extraStrategy[i]);
            if (result.HasExtra && result.Result == Result.Won && result.NetIncome == result.Reward - result.Spent) won++;
            Console.WriteLine($"Extra {i+1} | {result.Result} {result.Delivered}/{result.Target} @ {result.Seconds:F1}s, {result.EnergyWh:0}Wh, net {result.NetIncome}");
        }
        Check(won == Contract.All.Length - 1, "Some extra orders cannot be won");
        Check(failure.Result == Result.Lost && failure.Delivered >= failure.Contract.Goal && failure.NetIncome == -60,
            "Failure must forfeit the whole order");
        // A player responds after the request appears, with an ordinary line and a repaired driver.
        var midShift = Plant.Create(Mode.Career, 1).Forecast(40).Forecast(26, Order.Service);
        Check(midShift.CanDecide && !midShift.CellFault, "No mid-shift choice");
        var baseOnly = midShift.Forecast(midShift.Remaining, Order.DeclineExtra);
        var keepSettings = midShift.Forecast(midShift.Remaining, Order.AcceptExtra);
        Check(baseOnly.Result == Result.Won && keepSettings.Result == Result.Lost, "Offer without trade-off");
        var adjusted = midShift.Forecast(midShift.Remaining, Order.AcceptExtra, Order.ShipFirst, Order.Fast, Order.TogglePrecision);
        Check(adjusted.Result == Result.Won && adjusted.NetIncome > baseOnly.NetIncome, "Mid-shift recovery");
        Console.WriteLine($"Decision @ 66s | base {baseOnly.Delivered} -> {baseOnly.NetIncome}, unchanged extra {keepSettings.Delivered} -> {keepSettings.NetIncome}, adjusted extra {adjusted.Delivered} -> {adjusted.NetIncome}");
    }

    static void CheckUnits()
    {
        var plant = Plant.Create(Mode.Monitor);
        int lastShipped = 0, lastLoaded = 0;
        for (int t = 1; t <= 36000; t++)
        {
            if (t == 900) plant.Issue(Order.Fast);
            if (t == 2020) plant.Issue(Order.FaultCart);
            if (t == 2510) plant.Issue(Order.RestoreFleet);
            if (t == 4420) plant.Issue(Order.UpgradeFleet);
            if (t == 8120) plant.Issue(Order.UpgradeCell);
            if (t == 12450) plant.Issue(Order.ShipFirst);
            if (t == 16823) plant.Issue(Order.FaultCell);
            if (t == 17113) plant.Issue(Order.Service);
            int shipped = plant.Delivered;
            plant.Step();
            int queued = 0, arrived = 0, aboardA = 0, aboardB = 0;
            for (int id = plant.OldestId; id <= plant.Started; id++)
            {
                var unit = plant.FindUnit(id);
                if (unit.Id != id || !unit.Valid(t))
                    throw new Exception($"Invalid trace @{t} " + JsonSerializer.Serialize(unit, Wire));
                if (unit.Loaded == t) { Check(id > lastLoaded, "Loading out of sequence"); lastLoaded = id; }
                if (unit.Shipped == t) { Check(id > lastShipped, "Shipping out of sequence"); lastShipped = id; arrived++; }
                if (unit.InQueue) queued++;
                if (unit.InTransit) { if (unit.Vehicle == 1) aboardA++; else aboardB++; }
                if (unit.Rejected && (unit.Loaded > 0 || unit.Shipped > 0)) throw new Exception("Shipped rejected unit");
            }
            Check(queued == plant.Packed && arrived == plant.Delivered - shipped, "Trace counters " + t);
            Check(aboardA == (plant.Carts[0].Job == Job.Ship ? plant.Carts[0].Load : 0) &&
                  aboardB == (plant.Carts[1].Job == Job.Ship ? plant.Carts[1].Load : 0), "Untracked load " + t);
            if (t % 20 == 0) Check(plant.IsValid(), "Invalid snapshot at " + t);
        }
        Check(plant.FindUnit(1).Id == 0 && plant.FindUnit(plant.Started).Id == plant.Started, "Trace ring");
        var csv = plant.ProductCsv().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        Check(csv.Length == Plant.TraceCapacity + 1 && csv.All(row => row.Split(',').Length == 12), "Invalid export");
        int bytes = JsonSerializer.SerializeToUtf8Bytes(new Telemetry { State = plant, Session = new string('A', 32) }, Wire).Length;
        Check(bytes < 32768, "Telemetry exceeds receive buffer");
        var invalid = plant.Copy();
        invalid.Traces[(plant.Started - 1) % Plant.TraceCapacity].Shipped = 1;
        Check(!invalid.IsValid(), "Bad shipping time accepted");
        Console.WriteLine($"Unit tracing 1h | shipped {plant.Delivered}, scrap {plant.Scrap}, retained {csv.Length - 1}, frame {bytes} bytes");
    }

    static void CheckAnalysis()
    {
        var state = Plant.Create(Mode.Monitor);
        var history = new System.Collections.Generic.List<Plant>();
        var meter = new LineAnalysis();
        for (int i = 0; i <= 150; i++)
        {
            if (i == 40) state.Issue(Order.FaultCart);
            if (i == 82) state.Issue(Order.RestoreFleet);
            if (i == 102) state.Issue(Order.Fast);
            history.Add(state.Copy());
            string saved = JsonSerializer.Serialize(state, Wire);
            meter.Measure(state, history);
            Check(saved == JsonSerializer.Serialize(state, Wire), "Analysis changed state");
            Check(meter.FromTick == Math.Max(0, state.Tick - LineAnalysis.HistorySeconds * Plant.Hz), "Window start");
            var start = history[meter.FromTick / Plant.Hz];
            Check(meter.WindowShipments == state.Delivered - start.Delivered, "Shipment counter delta");
            Check(meter.BlockedTicks == state.Cells.Select((cell, n) => cell.Blocked - start.Cells[n].Blocked).Max(), "Maximum block");
            var expected = state.Copy();
            int empty = -1, full = -1, arrival = -1;
            for (int tick = 0; tick <= LineAnalysis.LookAheadSeconds * Plant.Hz; tick++)
            {
                if (tick > 0) expected.Step();
                if (empty < 0 && expected.Kits == 0) empty = tick;
                if (full < 0 && expected.Packed == Plant.OutputCapacity) full = tick;
                if (arrival < 0 && expected.Delivered > state.Delivered) arrival = tick;
            }
            Check(meter.EmptyKits == empty && meter.FullBuffer == full && meter.NextShipment == arrival, "Predicted event times");
            Check(meter.ProjectedShipments == expected.Delivered - state.Delivered, "Projected quantities");
            for (int j = 0; j < Plant.Hz; j++) state.Step();
        }
        var nearEnd = Plant.Create(Mode.Career).Forecast(147);
        meter.Measure(nearEnd, Array.Empty<Plant>());
        Check(meter.Horizon == 10 && meter.FromTick == nearEnd.Tick, "Forecast crossed deadline");
        var transferring = Plant.Create(Mode.Monitor);
        for (int t = 0; t < 300 && transferring.Cells[Plant.Driver].Transit == 0; t++) transferring.Step();
        Check(transferring.Cells[Plant.Driver].Transit > 0, "No transfer to driver");
        transferring.Issue(Order.FaultCell);
        var stopped = transferring.Forecast(4);
        Check(stopped.Cells[Plant.Driver].Transit == 0 && stopped.Cells[Plant.Driver].Work == 0 && stopped.CellFault, "Fault stopped the wrong drive");
        Console.WriteLine("Analysis | 151 rolling windows, no state mutation, deadline and driver fault");
    }

    static void Main()
    {
        CheckAnalysis();
        CheckUnits();
        CheckOffers();
        float maxError = 0, maxJump = 0;
        Joints lastPose = default;
        for (int i = 0; i <= 1000; i++)
        {
            var goal = ArmKinematics.Path(i / 1000f);
            Check(ArmKinematics.TrySolve(goal, out var pose), "Unreachable waypoint " + i);
            var fk = ArmKinematics.Forward(pose);
            maxError = Math.Max(maxError, Vector3.Distance(goal.Tip, fk.Tip));
            Check(Math.Abs(Quaternion.Dot(fk.Orientation, goal.Orientation)) > .99999f, "Tool rotation error");
            if (i > 0)
            {
                float change = new[] { pose.J1 - lastPose.J1, pose.J2 - lastPose.J2, pose.J3 - lastPose.J3,
                    pose.J4 - lastPose.J4, pose.J5 - lastPose.J5, pose.J6 - lastPose.J6 }.Max(Math.Abs);
                maxJump = Math.Max(change, maxJump);
            }
            lastPose = pose;
        }
        Check(maxError < .0001f && maxJump < 2f, "Pose divergence");
        Check(!ArmKinematics.TrySolve(new ArmPose(new Vector3(10, 1, 10), Quaternion.Identity), out _), "Target beyond reach");
        Console.WriteLine($"IK 1001 poses | max FK error {maxError * 1000:F5} mm, max step {maxJump:F3} deg");

        for (int i = 0; i < PlantLayout.X.Length; i++)
        for (int j = 0; j < PlantLayout.X.Length; j++)
        {
            int n = i;
            for (int h = 0; h < PlantLayout.X.Length && n != j; h++)
            {
                int next = PlantLayout.Next(n, j);
                Check(PlantLayout.Lanes[n].Contains(next), "Illegal lane");
                n = next;
            }
            Check(n == j, "No route");
        }

        var branch = Plant.Create(Mode.Sandbox).Forecast(45);
        var before = JsonSerializer.Serialize(branch, Wire);
        var predicted = branch.Forecast(140, Order.Fast, Order.TogglePrecision);
        Check(before == JsonSerializer.Serialize(branch, Wire), "Preview changed original");
        var resume = JsonSerializer.Deserialize<Plant>(before, Wire);
        resume.Issue(Order.Fast);
        resume.Issue(Order.TogglePrecision);
        for (int i = 0; i < 140 * Plant.Hz; i++) resume.Step();
        Check(JsonSerializer.Serialize(predicted, Wire) == JsonSerializer.Serialize(resume, Wire), "Non-deterministic replay");
        var fault = branch.Forecast(30, Order.FaultCell);
        Check(fault.CellFault && fault.Cells[Plant.Robot].Blocked > 0, "Fault did not propagate");
        var fixedPlant = fault.Forecast(60, Order.Service);
        Check(!fixedPlant.CellFault && fixedPlant.Good > fault.Good, "Service failed");
        var budget = Plant.Create(Mode.Career);
        Check(!budget.Issue(Order.UpgradeCell) && budget.Issue(Order.UpgradeFleet) && !budget.Issue(Order.UpgradeFleet), "Upgrade validation");

        Order[][] strategy =
        {
            new[] { Order.Normal }, Array.Empty<Order>(), new[] { Order.UpgradeFleet },
            new[] { Order.TogglePrecision },
            new[] { Order.Fast, Order.TogglePrecision },
            new[] { Order.UpgradeCell, Order.Fast, Order.UpgradeFleet },
            new[] { Order.Slow, Order.TogglePrecision },
            new[] { Order.Fast, Order.TogglePrecision, Order.UpgradeCell, Order.UpgradeFleet, Order.UpgradeVision }
        };
        int wins = 0;
        for (int i = 0; i < Contract.All.Length; i++)
        {
            var idle = Run(i, false);
            var p = Run(i, true, strategy[i]);
            Check(idle.Result == Result.Lost, "No decision needed for mission " + i);
            Console.WriteLine($"M{i+1} idle {idle.Result} {idle.Delivered} | assisted {p.Result} {p.Delivered}/{p.Contract.Goal} @ {p.Seconds:0.0}s {p.Quality}% {p.EnergyWh:0}Wh");
            if (p.Result == Result.Won) wins++;
        }
        foreach (var order in new[] { Order.Balance, Order.FeedFirst, Order.ShipFirst })
        {
            var p = Plant.Create(Mode.Monitor);
            p.Issue(order);
            int last = 0;
            for (int i = 1; i <= 36000; i++)
            {
                p.Step();
                Audit(p);
                if (i % 1200 == 0)
                {
                    Check(p.Delivered > last, "Traffic deadlock " + order + " tick " + i);
                    last = p.Delivered;
                }
            }
            Console.WriteLine($"{order} 1h | shipped {p.Delivered}, scrap {p.Scrap}, wait ticks {p.Carts.Sum(c => c.Wait)}");
        }
        Check(wins == strategy.Length, "Some contracts cannot be won");
        Console.WriteLine($"PASS | {tests:N0} checks");
    }
}
