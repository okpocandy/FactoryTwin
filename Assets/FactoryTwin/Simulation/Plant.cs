using System;

namespace FactoryTwin.Simulation
{
    // All mutable simulation state lives in this snapshot. Unity and the standalone device host
    // advance the same model. Quantities use pieces, deciseconds, Wh and 10,000 KRW.
    [Serializable]
    public sealed partial class Plant
    {
        public const int Hz = 10, Transfer = 20, Exchange = 12, KitCapacity = 9, OutputCapacity = 6;
        public const int CartA = 6, CartB = 7, Intake = 0, Robot = 1, Driver = 2, Tester = 3, Packer = 4, Buffer = 5;
        public const int FleetCost = 280, CellCost = 420, VisionCost = 220;
        public int Tick, Mission, Funds, Spent, Kits, Inbound, Started, Good, Scrap, Packed, Delivered;
        public int FaultTime, RepairLeft, CartRepairLeft, LastPacked, ActiveTicks;
        public long EnergyWattTicks;
        public Mode Mode;
        public Result Result;
        public ExtraOrder Extra;
        public Dispatch Policy;
        public Pace Pace;
        public bool Precision, CellFault, CartFault, FleetPlus, CellPlus, VisionPlus;
        public Cell[] Cells;
        public Cart[] Carts;
        public PlantEvent[] Events;
        public int EventCount;

        public Contract Contract => Contract.All[Mission];
        public bool HasExtra => Extra == ExtraOrder.Accepted;
        public bool CanDecide => Mode == Mode.Career && Result == Result.Running && Contract.ExtraUnits > 0 &&
            Extra == ExtraOrder.Undecided && Tick >= Contract.OfferStart * Hz && Tick < Contract.OfferEnd * Hz;
        public int Target => Contract.Goal + (HasExtra ? Contract.ExtraUnits : 0);
        public int Reward => Contract.Reward + (HasExtra ? Contract.ExtraPay : 0);
        public int NetIncome => (Result == Result.Won ? Reward : 0) - Spent;
        public float Seconds => Tick * 0.1f;
        public int Quality => Good + Scrap == 0 ? 100 : Good * 100 / (Good + Scrap);
        public int ReadyToShip => Packed + CartsWithLoad(Job.Ship);
        public int Remaining => Math.Max(0, Contract.Seconds - Tick / Hz);
        public float EnergyWh => EnergyWattTicks / 36000f;
        public int PowerW => (Pace == Pace.Economy ? 3300 : Pace == Pace.Normal ? 7100 : 11200)
            + (Cells[Robot].Part > 0 ? 1500 : 200) + (Precision ? 500 : 0)
            + (Carts[0].At != Carts[0].Next ? 450 : 0) + (Carts[1].At != Carts[1].Next ? 450 : 0);
        public float Availability => Tick == 0 ? 1 : (float)ActiveTicks / Tick;
        public float Performance => ActiveTicks == 0 ? 0 : Math.Min(1, (Good + Scrap) * 60f / ActiveTicks);
        public float Oee => Availability * Performance * (Good + Scrap == 0 ? 1 : (float)Good / (Good + Scrap));
        public int CycleTicks => Duration(Robot) + Transfer;
        public int Rate => Tick == 0 ? 0 : (int)(Good * 36000L / Tick);
        public int StarCount => Result != Result.Won ? 0 :
            1 + (Remaining >= Contract.Seconds / 8 ? 1 : 0) + (Quality >= 95 ? 1 : 0);

        public static Plant Create(Mode mode, int mission = 0)
        {
            var plant = new Plant
            {
                Mode = mode, Mission = mission, Pace = mode == Mode.Career && mission == 0 ? Pace.Economy : Pace.Normal,
                Funds = mode == Mode.Career ? Contract.All[mission].Funds : 0,
                Kits = 4, Inbound = 4,
                Cells = new Cell[6], Events = new PlantEvent[14],
                Carts = new[] {
                    new Cart { At = 0, Next = 0, Home = PlantLayout.ChargerA, Job = Job.Supply },
                    new Cart { At = 3, Next = 3, Home = PlantLayout.ChargerB, Job = Job.Park }
                }
            };
            for (int i = 0; i < plant.Cells.Length; i++) plant.Cells[i] = new Cell();
            plant.Log(Intake, "라인 A 가동 시작");
            return plant;
        }

        public Plant Copy()
        {
            var copy = (Plant)MemberwiseClone();
            copy.Cells = new Cell[Cells.Length];
            for (int i = 0; i < Cells.Length; i++) copy.Cells[i] = Cells[i].Clone();
            copy.Carts = new[] { Carts[0].Clone(), Carts[1].Clone() };
            copy.Events = (PlantEvent[])Events.Clone();
            copy.Traces = (UnitTrace[])Traces.Clone();
            return copy;
        }

        public bool IsValid()
        {
            if (Mission < 0 || Mission >= Contract.All.Length || Tick < 0 || Cells == null || Cells.Length != 6 ||
                Carts == null || Carts.Length != 2 || Events == null || Events.Length != 14 ||
                EventCount < 0 || EventCount > Events.Length || Kits < 0 || Kits > KitCapacity ||
                Packed < 0 || Packed > OutputCapacity || (uint)Mode > (uint)Mode.Sandbox ||
                (uint)Pace > (uint)Pace.Boost || (uint)Policy > (uint)Dispatch.Outbound ||
                (uint)Result > (uint)Result.Lost || (uint)Extra > (uint)ExtraOrder.Declined ||
                Extra != ExtraOrder.Undecided && (Mode != Mode.Career || Contract.ExtraUnits == 0 || Tick < Contract.OfferStart * Hz)) return false;
            if (Traces == null || Traces.Length != TraceCapacity || Started < 0 || Started > Tick) return false;
            for (int i = 0; i < Traces.Length; i++)
            {
                var unit = Traces[i];
                if (!unit.Valid(Tick) || (unit.Id != 0 && (unit.Id < OldestId || unit.Id > Started ||
                    (unit.Id - 1) % TraceCapacity != i))) return false;
            }
            for (int i = 0; i < EventCount; i++)
                if ((uint)Events[i].Equipment > CartB) return false;
            foreach (var cell in Cells)
                if (cell == null || cell.Part < 0 || (cell.Part > 0 && cell.Required < 1)) return false;
            foreach (var cart in Carts)
                if (cart == null || (uint)cart.At >= PlantLayout.X.Length || (uint)cart.Next >= PlantLayout.X.Length ||
                    (uint)cart.Home >= PlantLayout.X.Length || (uint)cart.Job > (uint)Job.Charge ||
                    cart.Load < 0 || cart.Load > 5) return false;
            return true;
        }

        public Plant Forecast(int seconds, params Order[] changes)
        {
            var branch = Copy();
            foreach (var change in changes) branch.Issue(change);
            for (int i = 0; i < seconds * Hz && branch.Result == Result.Running; i++) branch.Step();
            return branch;
        }

        public Condition Status(int index)
        {
            if (index >= CartA)
            {
                var cart = Carts[index - CartA];
                if (index == CartB && CartFault) return CartRepairLeft > 0 ? Condition.Service : Condition.Offline;
                if (cart.Waiting) return Condition.Blocked;
                if (cart.At != cart.Next) return Condition.Moving;
                if (cart.Job == Job.Charge) return Condition.Charging;
                return cart.Job == Job.Park ? Condition.Waiting : Condition.Working;
            }
            if (index == Driver && CellFault) return RepairLeft > 0 ? Condition.Service : Condition.Fault;
            var cell = Cells[index];
            if (cell.Part == 0) return Condition.Waiting;
            if (cell.Transit > 0) return Condition.Moving;
            return cell.Work >= cell.Required ? Condition.Blocked : Condition.Working;
        }

        public void Step()
        {
            if (Result != Result.Running) return;
            Tick++;
            if (Mode == Mode.Career)
            {
                if (Tick == Contract.CellFailure * Hz) FailCell();
                if (Tick == Contract.CartFailure * Hz) FailCart();
                if (CanDecide && Tick == Contract.OfferStart * Hz)
                    Log(Buffer, $"추가 주문 제안 · {Contract.ExtraUnits}대");
                if (Contract.ExtraUnits > 0 && Extra == ExtraOrder.Undecided && Tick == Contract.OfferEnd * Hz)
                    Log(Buffer, "추가 주문 만료 · 기본 계약 유지");
            }
            if (CellFault)
            {
                FaultTime++;
                if (RepairLeft > 0 && --RepairLeft == 0)
                {
                    CellFault = false;
                    Log(Driver, "정비 완료 · 체결기 재가동");
                }
            }
            if (CartFault && CartRepairLeft > 0 && --CartRepairLeft == 0)
            {
                CartFault = false;
                Log(CartB, "운반차 02 복구 완료");
            }

            if (!CellFault) ActiveTicks++;
            AdvanceLine();
            // Alternate arbitration for simultaneous lane requests.
            int first = Tick % 2;
            MoveCart(first);
            MoveCart(1 - first);
            EnergyWattTicks += PowerW;
            if (Mode != Mode.Career) return;

            if (Contract.EnergyLimit > 0 && EnergyWh > Contract.EnergyLimit)
                Result = Result.Lost;
            else if (Delivered >= Target && Quality >= Contract.Yield)
                Result = Result.Won;
            else if (Tick >= Contract.Seconds * Hz)
                Result = Result.Lost;
            if (Result != Result.Running) Log(Buffer, Result == Result.Won ? "계약 달성" : "계약 조건 미달");
        }

        int Duration(int station)
        {
            int duration;
            switch (station)
            {
                case Intake: duration = 12; break;
                case Robot: duration = CellPlus ? 45 : 64; break;
                case Driver: duration = 36; break;
                case Tester: duration = Precision ? (VisionPlus ? 38 : 60) : 30; break;
                case Packer: duration = 38; break;
                default: return 1;
            }
            return Pace == Pace.Economy ? duration * 13 / 10 : Pace == Pace.Boost ? duration * 7 / 10 : duration;
        }

        void Enter(int index, int id)
        {
            var cell = Cells[index];
            cell.Part = id;
            cell.Transit = index == 0 ? 0 : Transfer;
            cell.Work = 0;
            cell.Required = Duration(index);
        }

        void AdvanceLine()
        {
            // Move downstream first. One product can cross at most one stage boundary per tick.
            for (int i = Buffer; i >= Intake; i--)
            {
                var cell = Cells[i];
                if (cell.Part == 0) { cell.Idle++; continue; }
                // An in-flight conveyor completes its transfer even when the driver motor is stopped.
                if (cell.Transit > 0) { cell.Transit--; continue; }
                if (i == Driver && CellFault) continue;
                if (cell.Work < cell.Required)
                {
                    if (++cell.Work < cell.Required) continue;
                    if (i == Robot || i == Driver || i == Packer) Stamp(i, cell.Part);
                    if (i == Tester)
                    {
                        // Repeatable lot defects. Precision is a combined assembly and inspection recipe.
                        int frequency = Precision ? (VisionPlus ? 100 : 40) : (Pace == Pace.Boost ? 6 : 11);
                        bool rejected = cell.Part % frequency == 0;
                        Stamp(Tester, cell.Part, rejected);
                        if (rejected)
                        {
                            Scrap++;
                            Log(Tester, "검사 NG · 제품 " + cell.Part + " 격리");
                            cell.Part = 0;
                            cell.Finished++;
                            continue;
                        }
                        Good++;
                    }
                }

                if (i == Buffer)
                {
                    if (Packed >= OutputCapacity) { cell.Blocked++; continue; }
                    Stamp(Buffer, cell.Part);
                    Packed++;
                    LastPacked = Tick;
                    if (Packed == OutputCapacity) Log(Buffer, "출하 대기대 만재");
                }
                else
                {
                    if (Cells[i + 1].Part != 0) { cell.Blocked++; continue; }
                    Enter(i + 1, cell.Part);
                }
                cell.Part = 0;
                cell.Finished++;
            }
            if (Cells[Intake].Part == 0 && Kits > 0)
            {
                Enter(Intake, ++Started);
                Stamp(Intake, Started);
                Kits--;
                if (Kits == 0) Log(Intake, "부품 소진 · 보급 대기");
            }
        }

        int CartsWithLoad(Job job)
        {
            int load = 0;
            foreach (var cart in Carts) if (cart.Job == job) load += cart.Load;
            return load;
        }

        public int Payload => FleetPlus ? 5 : 3;
        void Assign(Cart cart, Cart other)
        {
            if (cart.Charge < 1650) { cart.Job = Job.Charge; return; }
            bool supply = Kits <= KitCapacity - Payload && other.Job != Job.Supply;
            bool last = Mode == Mode.Career && Delivered + Packed >= Target;
            bool ship = Packed > 0 && other.Job != Job.Ship &&
                (Packed >= (Policy == Dispatch.Outbound ? 1 : 2) || last || Tick - LastPacked > 105);
            if (ship && (!supply || Policy == Dispatch.Outbound ||
                         (Policy == Dispatch.Balanced && (Kits >= 2 || Packed >= 4))))
                cart.Job = Job.Ship;
            else if (supply) cart.Job = Job.Supply;
            else cart.Job = Job.Park;
        }

        void MoveCart(int index)
        {
            var cart = Carts[index];
            if (index == 1 && CartFault) return;
            var other = Carts[1 - index];
            cart.Waiting = false;
            if (cart.Next != cart.At)
            {
                float length = PlantLayout.Distance(cart.At, cart.Next);
                float distance = Math.Min(length - cart.Travel, FleetPlus ? 0.235f : 0.18f);
                cart.Travel += distance;
                cart.Metres += distance;
                cart.Charge = Math.Max(0, cart.Charge - 3);
                if (cart.Travel + 0.0001f >= length)
                {
                    cart.At = cart.Next;
                    cart.Travel = 0;
                }
                return;
            }
            if (cart.Job == Job.Park) Assign(cart, other);
            if (cart.At == cart.Destination)
            {
                if (cart.Job == Job.Charge || cart.Job == Job.Park)
                {
                    cart.Charge = Math.Min(10000, cart.Charge + 55);
                    if (cart.Charge == 10000) cart.Job = Job.Park;
                    return;
                }
                if (++cart.Dwell < Exchange) return;
                cart.Dwell = 0;
                if (cart.Load == 0)
                {
                    if (cart.Job == Job.Supply)
                    {
                        cart.Load = Math.Min(Payload, KitCapacity - Kits);
                        Inbound += cart.Load;
                    }
                    else
                    {
                        cart.Load = Math.Min(Payload, Packed);
                        Collect(index + 1, cart.Load);
                        Packed -= cart.Load;
                    }
                    if (cart.Load == 0) cart.Job = Job.Park;
                }
                else
                {
                    if (cart.Job == Job.Supply) Kits += cart.Load;
                    else
                    {
                        Deliver(index + 1);
                        Delivered += cart.Load;
                        Log(Buffer, cart.Load + "대 상차 · 누적 " + Delivered + "대");
                    }
                    cart.Load = 0;
                    cart.Trips++;
                    cart.Job = Job.Park;
                }
                return;
            }

            int next = PlantLayout.Next(cart.At, cart.Destination);
            // Reserve both endpoints until the previous vehicle clears the segment.
            if (next == other.At || next == other.Next)
            {
                cart.Waiting = true;
                cart.Wait++;
                return;
            }
            cart.Next = next;
        }

        void FailCell()
        {
            CellFault = true;
            Log(Driver, "체결기 토크 이상 · 정비 필요");
        }

        void FailCart()
        {
            CartFault = true;
            Log(CartB, "운반차 02 통신 장애 · 복구 필요");
        }

        bool Spend(int price)
        {
            if (Mode == Mode.Career && Funds < price) return false;
            if (Mode == Mode.Career) Funds -= price;
            Spent += price;
            return true;
        }

        public bool Issue(Order order)
        {
            if (Result != Result.Running) return false;
            switch (order)
            {
                case Order.Balance: Policy = Dispatch.Balanced; break;
                case Order.FeedFirst: Policy = Dispatch.Inbound; break;
                case Order.ShipFirst: Policy = Dispatch.Outbound; break;
                case Order.Slow: Pace = Pace.Economy; break;
                case Order.Normal: Pace = Pace.Normal; break;
                case Order.Fast: Pace = Pace.Boost; break;
                case Order.TogglePrecision: Precision = !Precision; break;
                case Order.Service:
                    if (!CellFault || RepairLeft > 0 || !Spend(60)) return false;
                    RepairLeft = 80;
                    break;
                case Order.RestoreFleet:
                    if (!CartFault || CartRepairLeft > 0 || !Spend(40)) return false;
                    CartRepairLeft = 55;
                    break;
                case Order.UpgradeFleet:
                    if (FleetPlus || !Spend(FleetCost)) return false;
                    FleetPlus = true;
                    break;
                case Order.UpgradeCell:
                    if (CellPlus || !Spend(CellCost)) return false;
                    CellPlus = true;
                    break;
                case Order.UpgradeVision:
                    if (VisionPlus || !Spend(VisionCost)) return false;
                    VisionPlus = true;
                    break;
                case Order.FaultCell:
                    if (Mode == Mode.Career || CellFault) return false;
                    FailCell();
                    return true;
                case Order.FaultCart:
                    if (Mode == Mode.Career || CartFault) return false;
                    FailCart();
                    return true;
                case Order.ClearFaults:
                    if (Mode == Mode.Career) return false;
                    CellFault = CartFault = false;
                    RepairLeft = CartRepairLeft = 0;
                    break;
                case Order.AcceptExtra:
                case Order.DeclineExtra:
                    if (!CanDecide) return false;
                    Extra = order == Order.AcceptExtra ? ExtraOrder.Accepted : ExtraOrder.Declined;
                    Log(Buffer, Describe(order));
                    return true;
                default: return false;
            }
            var actor = order == Order.RestoreFleet ? CartB : order == Order.Service ? Driver :
                order == Order.UpgradeFleet || order == Order.Balance ? CartA :
                order == Order.UpgradeCell ? Robot : order == Order.ShipFirst ? Buffer :
                order == Order.UpgradeVision || order == Order.TogglePrecision ? Tester : Intake;
            Log(actor, Describe(order));
            return true;
        }

        public static string Describe(Order order)
        {
            switch (order)
            {
                case Order.Balance: return "균형 배차";
                case Order.FeedFirst: return "공급 우선";
                case Order.ShipFirst: return "출하 우선";
                case Order.Slow: return "절전 운전";
                case Order.Normal: return "표준 운전";
                case Order.Fast: return "고속 운전";
                case Order.TogglePrecision: return "정밀 공정 전환";
                case Order.Service: return "체결기 정비";
                case Order.RestoreFleet: return "운반차 복구";
                case Order.UpgradeFleet: return "운반 능력 증설";
                case Order.UpgradeCell: return "조립 공정 개선";
                case Order.UpgradeVision: return "비전 검사 개선";
                case Order.FaultCell: return "체결기 고장";
                case Order.FaultCart: return "운반차 고장";
                case Order.AcceptExtra: return "추가 주문 수락";
                case Order.DeclineExtra: return "기본 계약 유지";
                default: return "장애 해제";
            }
        }

        void Log(int equipment, string message)
        {
            Array.Copy(Events, 0, Events, 1, Events.Length - 1);
            Events[0] = new PlantEvent { Tick = Tick, Equipment = equipment, Message = message };
            EventCount = Math.Min(EventCount + 1, Events.Length);
        }
    }
}
