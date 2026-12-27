using System;
using System.Globalization;
using System.Text;

namespace FactoryTwin.Simulation
{
    [Serializable]
    public struct UnitTrace
    {
        // Positive timestamps are simulation ticks. Zero always means "no observation yet".
        public int Id, Released, Assembled, Fastened, Inspected, Boxed, Queued, Loaded, Shipped;
        public int Vehicle;
        public bool Rejected;
        public bool InQueue => Queued > 0 && Loaded == 0;
        public bool InTransit => Loaded > 0 && Shipped == 0;
        public int Latest => Shipped != 0 ? Shipped : Loaded != 0 ? Loaded : Queued != 0 ? Queued :
            Boxed != 0 ? Boxed : Inspected != 0 ? Inspected : Fastened != 0 ? Fastened : Assembled != 0 ? Assembled : Released;

        public bool Valid(int now)
        {
            if (Id == 0) return Latest == 0 && Vehicle == 0 && !Rejected;
            return Id > 0 && Released > 0 && Latest <= now &&
                After(Assembled, Released) && After(Fastened, Assembled) && After(Inspected, Fastened) &&
                After(Boxed, Inspected) && After(Queued, Boxed) && After(Shipped, Loaded) &&
                // The line queues a carton before the AGVs load it on the same simulation tick.
                (Loaded == 0 || Queued > 0 && Loaded >= Queued) &&
                (Loaded == 0 ? Vehicle == 0 : Vehicle == 1 || Vehicle == 2) &&
                (!Rejected || (Inspected > 0 && Boxed == 0));
        }

        static bool After(int later, int earlier) => later == 0 || (earlier > 0 && later > earlier);
    }

    public sealed partial class Plant
    {
        // Bounded, even during unattended monitoring. An entire career shift fits in this window.
        public const int TraceCapacity = 64;
        public UnitTrace[] Traces = new UnitTrace[TraceCapacity];
        public int OldestId => Math.Max(1, Started - TraceCapacity + 1);

        public UnitTrace FindUnit(int id)
        {
            if (id <= 0) return default;
            var trace = Traces[(id - 1) % TraceCapacity];
            return trace.Id == id ? trace : default;
        }

        void Stamp(int station, int part, bool failed = false)
        {
            ref UnitTrace trace = ref Traces[(part - 1) % TraceCapacity];
            if (station == Intake)
            {
                trace = new UnitTrace { Id = part, Released = Tick };
                return;
            }
            // A save made before product tracing has no reliable timestamps for older units.
            if (trace.Id != part) return;
            switch (station)
            {
                case Robot: trace.Assembled = Tick; break;
                case Driver: trace.Fastened = Tick; break;
                case Tester: trace.Inspected = Tick; trace.Rejected = failed; break;
                case Packer: trace.Boxed = Tick; break;
                case Buffer: trace.Queued = Tick; break;
            }
        }

        void Collect(int vehicle, int quantity)
        {
            // FIFO queue. Skip the newest cartons left behind, including during a legacy save migration.
            int stay = Packed - quantity;
            for (int id = Started; id >= OldestId; id--)
            {
                ref UnitTrace unit = ref Traces[(id - 1) % TraceCapacity];
                if (unit.Id != id || !unit.InQueue) continue;
                if (stay > 0) { stay--; continue; }
                unit.Vehicle = vehicle;
                unit.Loaded = Tick;
            }
        }

        void Deliver(int vehicle)
        {
            for (int i = 0; i < Traces.Length; i++)
                if (Traces[i].Vehicle == vehicle && Traces[i].InTransit) Traces[i].Shipped = Tick;
        }

        public int LocateUnit(int id)
        {
            var unit = FindUnit(id);
            if (unit.Id == 0 || unit.Shipped > 0) return -1;
            if (unit.Rejected) return Tester;
            if (unit.InQueue) return Buffer;
            if (unit.InTransit) return CartA + unit.Vehicle - 1;
            for (int i = 0; i < Cells.Length; i++)
                if (Cells[i].Part == id) return i;
            return -1;
        }

        public string ProductCsv()
        {
            var rows = new StringBuilder();
            rows.AppendLine("unit_id,released_s,assembled_s,fastened_s,inspected_s,inspection,boxed_s,queued_s,agv,loaded_s,shipped_s,lead_s");
            string SecondsOf(int tick) => tick == 0 ? "" : ((double)tick / Hz).ToString("F1", CultureInfo.InvariantCulture);
            for (int id = OldestId; id <= Started; id++)
            {
                var u = FindUnit(id);
                if (u.Id == 0) continue;
                rows.Append($"FT-{u.Id:0000},{SecondsOf(u.Released)},{SecondsOf(u.Assembled)},{SecondsOf(u.Fastened)},");
                rows.Append($"{SecondsOf(u.Inspected)},{(u.Inspected == 0 ? "" : u.Rejected ? "NG" : "OK")},");
                rows.Append($"{SecondsOf(u.Boxed)},{SecondsOf(u.Queued)},{(u.Vehicle > 0 ? "AGV-0" + u.Vehicle : "")},");
                rows.AppendLine($"{SecondsOf(u.Loaded)},{SecondsOf(u.Shipped)},{SecondsOf(u.Shipped > 0 ? u.Shipped - u.Released : 0)}");
            }
            return rows.ToString();
        }
    }
}
