using System;

namespace FactoryTwin.Simulation
{
    public enum Mode { Monitor, Career, Sandbox }
    public enum Result { Running, Won, Lost }
    public enum ExtraOrder { Undecided, Accepted, Declined }
    public enum Dispatch { Balanced, Inbound, Outbound }
    public enum Pace { Economy, Normal, Boost }
    public enum Job { Park, Supply, Ship, Charge }
    public enum Condition { Waiting, Moving, Working, Blocked, Fault, Service, Offline, Charging }
    public enum Order
    {
        Balance, FeedFirst, ShipFirst, Slow, Normal, Fast, TogglePrecision, Service, RestoreFleet,
        UpgradeFleet, UpgradeCell, UpgradeVision, FaultCell, FaultCart, ClearFaults, AcceptExtra, DeclineExtra
    }

#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class Contract
    {
        public readonly string Title, Brief;
        public readonly int Goal, Seconds, Yield, EnergyLimit, Funds, Reward;
        public readonly int CellFailure, CartFailure;
        public readonly int ExtraUnits, ExtraPay;
        public int OfferStart => Seconds / 3;
        public int OfferEnd => OfferStart + 45;

        public Contract(string title, string brief, int goal, int seconds, int funds, int reward,
            int cellFailure = 0, int cartFailure = 0, int yield = 0, int energyLimit = 0,
            int extraUnits = 0, int extraPay = 0)
        {
            Title = title;
            Brief = brief;
            Goal = goal;
            Seconds = seconds;
            Funds = funds;
            Reward = reward;
            CellFailure = cellFailure;
            CartFailure = cartFailure;
            Yield = yield;
            EnergyLimit = energyLimit;
            ExtraUnits = extraUnits;
            ExtraPay = extraPay;
        }

        public static readonly Contract[] All =
        {
            new Contract("첫 출하", "절전으로 시작합니다. 표준 운전으로 바꿔 출하 목표를 맞추세요.", 11, 148, 300, 480),
            new Contract("멈춘 체결기", "체결기 고장 경보가 뜨면 정비를 지시하세요.", 12, 180, 400, 650,
                cellFailure: 36, extraUnits: 5, extraPay: 430),
            new Contract("지연된 배차", "운반차가 멈추면 복구하고 포장 대기열을 비우세요.", 15, 198, 480, 720,
                cartFailure: 31, extraUnits: 3, extraPay: 390),
            new Contract("품질 보증", "정밀 모드로 불량률을 낮추고 양품률을 지키세요.", 16, 212, 550, 950,
                yield: 96, extraUnits: 4, extraPay: 510),
            new Contract("긴급 납품", "라인 속도와 배차를 조정해 마감 전에 출하하세요.", 21, 195, 550, 1250,
                extraUnits: 4, extraPay: 650),
            new Contract("증설의 선택", "한정된 예산으로 가장 효과적인 설비에 투자하세요.", 27, 230, 720, 1490,
                extraUnits: 5, extraPay: 760),
            new Contract("전력 상한", "절전 운전과 품질 관리로 소비 전력량을 제한하세요.", 16, 254, 620, 1710,
                energyLimit: 440, extraUnits: 4, extraPay: 830),
            new Contract("마지막 교대", "정비와 복구, 양품률을 동시에 관리하세요.", 30, 298, 1200, 2400,
                75, 146, 94, extraUnits: 8, extraPay: 1260)
        };
    }

    [Serializable]
    public sealed class Cell
    {
        public int Part, Transit, Work, Required, Finished, Idle, Blocked;
        public float Progress => Required == 0 ? 0 : Math.Min(1f, (float)Work / Required);
        public Cell Clone() => (Cell)MemberwiseClone();
    }

    [Serializable]
    public sealed class Cart
    {
        public int At, Next, Home, Load, Dwell, Trips, Wait, Charge = 10000;
        public float Travel, Metres;
        public Job Job;
        public bool Waiting;
        public int Destination
        {
            get
            {
                if (Job == Job.Supply) return Load == 0 ? PlantLayout.Warehouse : PlantLayout.Supply;
                if (Job == Job.Ship) return Load == 0 ? PlantLayout.Packing : PlantLayout.Dock;
                return Home;
            }
        }
        public float Fraction => At == Next ? 0f : Travel / PlantLayout.Distance(At, Next);
        public float X => PlantLayout.X[At] + (PlantLayout.X[Next] - PlantLayout.X[At]) * Fraction;
        public float Z => PlantLayout.Z[At] + (PlantLayout.Z[Next] - PlantLayout.Z[At]) * Fraction;
        public Cart Clone() => (Cart)MemberwiseClone();
    }

    [Serializable]
    public struct PlantEvent
    {
        public int Tick, Equipment;
        public string Message;
    }
}
