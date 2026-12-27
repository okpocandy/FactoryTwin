using System;
using System.Collections.Generic;

namespace FactoryTwin.Simulation
{
    // Windowed counters come from observed state. Look-ahead uses a private branch with no new commands.
    public sealed class LineAnalysis
    {
        public const int HistorySeconds = 30, LookAheadSeconds = 45;
        public int FromTick { get; private set; }
        public int ToTick { get; private set; }
        public int WindowShipments { get; private set; }
        public int WindowRejects { get; private set; }
        public int MostBlocked { get; private set; }
        public int BlockedTicks { get; private set; }
        public int NextShipment { get; private set; }
        public int EmptyKits { get; private set; }
        public int FullBuffer { get; private set; }
        public int Horizon { get; private set; }
        public int ProjectedShipments { get; private set; }

        public void Measure(Plant state, IReadOnlyList<Plant> history)
        {
            var start = state;
            ToTick = state.Tick;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                if (ToTick - history[i].Tick > HistorySeconds * Plant.Hz) break;
                start = history[i];
            }
            FromTick = start.Tick;
            WindowShipments = state.Delivered - start.Delivered;
            WindowRejects = state.Scrap - start.Scrap;
            BlockedTicks = 0;
            MostBlocked = -1;
            for (int i = 0; i < state.Cells.Length; i++)
            {
                int elapsed = state.Cells[i].Blocked - start.Cells[i].Blocked;
                if (elapsed <= BlockedTicks) continue;
                BlockedTicks = elapsed;
                MostBlocked = i;
            }

            var future = state.Copy();
            EmptyKits = state.Kits == 0 ? 0 : -1;
            FullBuffer = state.Packed == Plant.OutputCapacity ? 0 : -1;
            NextShipment = -1;
            while (future.Tick - ToTick < LookAheadSeconds * Plant.Hz && future.Result == Result.Running)
            {
                future.Step();
                int delay = future.Tick - ToTick;
                if (EmptyKits < 0 && future.Kits == 0) EmptyKits = delay;
                if (FullBuffer < 0 && future.Packed == Plant.OutputCapacity) FullBuffer = delay;
                if (NextShipment < 0 && future.Delivered > state.Delivered) NextShipment = delay;
            }
            Horizon = future.Tick - ToTick;
            ProjectedShipments = future.Delivered - state.Delivered;
        }
    }
}
