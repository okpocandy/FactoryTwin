using System;
using FactoryTwin.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FactoryTwin
{
    public sealed partial class FactoryHud
    {
        void Pair(Transform parent, float y, string key, Func<string> value)
        {
            Block(parent, edge, 19, y, 334, 1);
            Text(parent, key, 19, y + 1, 139, 42, 16, grey);
            Value(parent, value, 148, y + 1, 205, 42, 17, bright, 1, TextAlignmentOptions.MidlineRight);
        }

        void Details(Transform box)
        {
            int id = app.Selected;
            var t = Value(box, () => states[(int)Live.Status(id)], 19, 54, 314, 29, 18, aqua, 1);
            updates.Add(() => t.color = StateColor(Live.Status(id)));
            if (id == Plant.Robot || id >= Plant.CartA)
            {
                var path = Button(box, id == Plant.Robot ? "끝점 경로" : "예정 경로", 217, 54, 136, 34,
                    () => { app.ShowPaths = !app.ShowPaths; Refresh(); }, false, 15);
                Active(path, () => app.ShowPaths);
            }
            if (id < Plant.CartA)
            {
                var unit = Button(box, "", 18, 94, 336, 41, () => OpenProducts(Live.Cells[id].Part));
                unit.name = "Trace part";
                Text(unit.transform, "작업 중 제품", 10, 0, 142, 41, 16, grey);
                Value(unit.transform, () => Live.Cells[id].Part == 0 ? "전체 기록  →" : $"FT-{Live.Cells[id].Part:0000}  →",
                    151, 0, 172, 41, 17, aqua, 1, TextAlignmentOptions.MidlineRight);
                Pair(box, 137, "누적 처리", () => $"{Live.Cells[id].Finished}대");
                Pair(box, 180, "후속 공정 대기", () => $"{Live.Cells[id].Blocked * .1f:N1}초");
                Pair(box, 223, "작업 진척도", () => Live.Cells[id].Part == 0 ? "—" : $"{Live.Cells[id].Progress:P0}");
                Meter(box, 19, 277, 334, () => Live.Cells[id].Part > 0 ? Live.Cells[id].Progress : 0, aqua);
                if (id == Plant.Robot)
                {
                    Text(box, "관절각    /    IK", 19, 301, 320, 32, 17, aqua, 1);
                    for (int i = 0; i < 6; i++)
                    {
                        int j = i;
                        float x = 19 + (i % 2) * 169, y = 342 + i / 2 * 43;
                        var slot = Block(box, rail, x, y, 164, 38);
                        Text(slot.transform, "J" + (i + 1), 12, 0, 43, 38, 17, grey, 2);
                        Value(slot.transform, () => $"{Joint(j):0.0}°", 43, 0, 109, 38, 18, bright, 2, TextAlignmentOptions.MidlineRight);
                    }
                    Pair(box, 490, "끝점 위치 오차", () => app.Line.Robot.Reachable ? $"{app.Line.Robot.ErrorMm:F4} mm" : "도달 불가");
                }
                else
                {
                    Pair(box, 305, "누적 대기", () => $"{Live.Cells[id].Idle * .1f:N1}초");
                    Pair(box, 348, "키트 재고", () => $"{Live.Kits} / {Plant.KitCapacity}");
                    Pair(box, 391, "출하 대기", () => $"{Live.Packed} / {Plant.OutputCapacity}");
                    Pair(box, 434, "불량 격리", () => Live.Scrap + "대");
                    Pair(box, 477, "시간당 생산", () => $"{Live.Rate}대");
                }
            }
            else
            {
                Cart Cart() => Live.Carts[id - Plant.CartA];
                Pair(box, 95, "배터리", () => $"{Cart().Charge / 100f:0.0} %");
                Meter(box, 19, 145, 334, () => Cart().Charge * .0001f, aqua);
                Pair(box, 173, "현재 임무", () => Cart().Job == Job.Ship ? "출하" : Cart().Job == Job.Supply ? "부품 보급" :
                    Cart().Job == Job.Charge ? "충전 복귀" : "대기 위치");
                Pair(box, 216, "현재 적재", () => $"{Cart().Load} / {Live.Payload}");
                Pair(box, 259, "누적 운송", () => Cart().Trips + "회");
                Pair(box, 302, "누적 이동", () => $"{Cart().Metres:N1} m");
                Pair(box, 345, "경로 대기", () => $"{Cart().Wait * .1f:0.0}초");
                Pair(box, 388, "경로 구간", () => $"{Cart().At:00} → {Cart().Next:00}");
                Pair(box, 431, "위치  X / Z", () => $"{Cart().X:0.0} / {Cart().Z:0.0} m");
                Pair(box, 474, "도착 지점", () => $"{Cart().Destination:00}  ·  {Destination(Cart().Destination)}");
            }
            Button(box, "설비 목록", 18, 559, 153, 54, () => app.Show(Pane.Machines));
            Button(box, "가까이 보기", 180, 559, 174, 54, () => app.SetView(ViewMode.Track), true);
        }

        static string Destination(int id)
        {
            switch (id)
            {
                case PlantLayout.Warehouse: return "부품 창고";
                case PlantLayout.Supply: return "키트 공급";
                case PlantLayout.Packing: return "출하 대기대";
                case PlantLayout.Dock: return "출하 도크";
                default: return "충전대";
            }
        }

        float Joint(int i)
        {
            var j = app.Line.Robot.Angles;
            switch (i)
            {
                case 0: return j.J1;
                case 1: return j.J2;
                case 2: return j.J3;
                case 3: return j.J4;
                case 4: return j.J5;
                default: return j.J6;
            }
        }

        void Manage(Transform box)
        {
            Text(box, "운전 속도", 19, 62, 300, 29, 16, grey);
            Text(box, "운반차 우선순위", 19, 159, 300, 29, 16, grey);
            string[] speed = { "절전", "표준", "고속" };
            string[] policy = { "균형", "공급", "출하" };
            for (int i = 0; i < 3; i++)
            {
                int id = i;
                float x = 18 + i * 114;
                Active(Button(box, speed[i], x, 98, 108, 45, () => app.Apply(Order.Slow + id)),
                    () => (int)Live.Pace == id);
                Active(Button(box, policy[i], x, 194, 108, 45, () => app.Apply(Order.Balance + id)),
                    () => (int)Live.Policy == id);
            }
            var precise = Button(box, "정밀 공정", 18, 255, 336, 46, () => app.Apply(Order.TogglePrecision));
            var label = precise.GetComponentInChildren<TextMeshProUGUI>();
            updates.Add(() => label.text = "정밀 공정      " + (Live.Precision ? "ON" : "OFF"));
            Active(precise, () => Live.Precision);
            Text(box, "장애 대응", 19, 311, 339, 30, 16, grey);
            var service = Button(box, "체결기 정비", 18, 348, 163, 48, () => app.Apply(Order.Service), false, 16);
            var rescue = Button(box, "운반차 복구", 190, 348, 164, 48, () => app.Apply(Order.RestoreFleet), false, 16);
            var st = service.GetComponentInChildren<TextMeshProUGUI>();
            var rt = rescue.GetComponentInChildren<TextMeshProUGUI>();
            updates.Add(() =>
            {
                service.interactable = Live.CellFault && Live.RepairLeft == 0;
                rescue.interactable = Live.CartFault && Live.CartRepairLeft == 0;
                st.color = service.interactable ? orange : dim;
                rt.color = rescue.interactable ? orange : dim;
            });

            if (Live.Mode == Mode.Career)
            {
                Text(box, "정비 60만 원   /   복구 40만 원", 19, 397, 339, 30, 15, grey);
                Upgrade(box, "운반 증설", Plant.FleetCost, Order.UpgradeFleet, 437, Live.FleetPlus);
                Upgrade(box, "조립 개선", Plant.CellCost, Order.UpgradeCell, 497, Live.CellPlus);
                Upgrade(box, "검사 개선", Plant.VisionCost, Order.UpgradeVision, 557, Live.VisionPlus);
            }
            else
            {
                Text(box, "가상 장애 주입", 19, 408, 335, 34, 16, grey);
                Button(box, "체결기 정지", 18, 447, 163, 45, () => app.Apply(Order.FaultCell), false, 16);
                Button(box, "통신 장애", 190, 447, 164, 45, () => app.Apply(Order.FaultCart), false, 16);
                if (Live.Mode == Mode.Sandbox)
                {
                    Button(box, Live.FleetPlus ? "증설 완료" : "운반 증설", 18, 509, 105, 46, () => app.Apply(Order.UpgradeFleet), false, 15, Live.FleetPlus);
                    Button(box, Live.CellPlus ? "개선 완료" : "조립 개선", 132, 509, 106, 46, () => app.Apply(Order.UpgradeCell), false, 15, Live.CellPlus);
                    Button(box, Live.VisionPlus ? "개선 완료" : "검사 개선", 247, 509, 107, 46, () => app.Apply(Order.UpgradeVision), false, 15, Live.VisionPlus);
                }
                else Pair(box, 509, "누적 전력량", () => $"{Live.EnergyWh:N1} Wh");
                Button(box, "모든 장애 해제", 18, 569, 336, 47, () => app.Apply(Order.ClearFaults));
            }
        }

        void Upgrade(Transform parent, string name, int cost, Order order, float y, bool done)
        {
            int reserve = (Live.Contract.CellFailure > Live.Tick / 10 || Live.CellFault && Live.RepairLeft == 0 ? 60 : 0)
                          + (Live.Contract.CartFailure > Live.Tick / 10 || Live.CartFault && Live.CartRepairLeft == 0 ? 40 : 0);
            var button = Button(parent, name + (done ? "    완료" : $"    {cost}만 원"), 18, y, 336, 48,
                () => app.Apply(order), false, 16, done || cost + reserve > Live.Funds);
        }

        void Forecast()
        {
            var box = Modal(1020, 628, "WHAT IF    /    SAME INITIAL STATE", "운영안 비교");
            int seconds = Live.Mode == Mode.Career ? Mathf.Min(90, Live.Remaining) : 90;
            Text(box, $"현재 상태를 복제해 최대 {seconds}초간 모의 운전합니다. 원래 공장은 그대로 유지됩니다.", 34, 110, 946, 39, 18, grey);
            Order a = Live.CellFault && Live.RepairLeft == 0 ? Order.Service :
                Live.Pace == Pace.Boost ? Order.Normal : Order.Fast;
            Order b = Live.CartFault && Live.CartRepairLeft == 0 ? Order.RestoreFleet :
                Live.Policy == Dispatch.Outbound ? Order.FeedFirst : Order.ShipFirst;
            Order c = Live.Contract.EnergyLimit > 0 && Live.Pace != Pace.Economy ? Order.Slow : Order.TogglePrecision;
            var options = new Order?[] { null, a, b, c };
            string[] rows = { "추가 출하", "양품률", "대기 제품", "소비 전력량", "진행 결과" };
            for (int i = 0; i < rows.Length; i++) Text(box, rows[i], 32, 225 + i * 53, 143, 48, 17, grey);
            for (int i = 0; i < options.Length; i++)
            {
                var change = options[i];
                var branch = Live.Copy();
                bool ok = !change.HasValue || branch.Issue(change.Value);
                branch = branch.Forecast(seconds);
                float x = 182 + i * 204;
                var col = Block(box, i == 0 ? ink : rail, x, 168, 192, 325);
                Text(col.transform, change.HasValue ? Plant.Describe(change.Value) : "현재 유지", 0, 0, 192, 54,
                    17, i == 0 ? grey : aqua, 1, TextAlignmentOptions.Midline);
                string[] values = { "+" + (branch.Delivered - Live.Delivered) + "대", QualityLabel(branch) + "%",
                    branch.Packed + "대", $"{branch.EnergyWh - Live.EnergyWh:0.0} Wh",
                    !ok ? "예산 부족" : branch.Result == Result.Won ? "계약 달성" : branch.Result == Result.Lost ? "미달" : "가동 중" };
                for (int r = 0; r < values.Length; r++)
                {
                    Block(col.transform, edge, 14, 54 + r * 53, 164, 1);
                    Text(col.transform, values[r], 1, 55 + r * 53, 190, 53, 19, bright, 1, TextAlignmentOptions.Midline);
                }
                Button(box, i == 0 ? "돌아가기" : "적용", x, 517, 192, 57,
                    () => { if (change.HasValue) app.ChooseForecast(change.Value); else app.Back(); }, i > 0, 17, !ok);
            }
        }

        void Playback()
        {
            var strip = Surface(root, 29, 27, w - 58, 72);
            Text(strip, "REPLAY", 22, 0, 145, 72, 24, orange, 2);
            Value(strip, () => $"{Clock(Live.Tick / 10)}    /    출하 {Live.Delivered}대     양품 {Live.Good}대     재고 {Live.Kits}개", 167, 0, 820, 72, 20, bright, 1);
            Button(strip, "실시간 복귀", w - 241, 12, 163, 48, app.Back, true);
            var controls = Surface(root, 29, h - 143, w - 58, 118);
            int n = app.History.Count;
            int samples = Mathf.Min(60, n);
            float length = (w - 417) / samples;
            for (int i = 0; i < samples; i++)
            {
                int id = samples == 1 ? 0 : i * (n - 1) / (samples - 1);
                var sample = app.History[id];
                var btn = Button(controls, "", 25 + i * length, 18, length - 2, 56, () => app.Seek(id));
                btn.name = "Time " + id;
                float level = 4 + (sample.Packed + sample.Kits) * 3.1f;
                var bar = Block(btn.transform, edge, 0, 56 - level, length - 2, level);
                updates.Add(() => bar.color = id <= app.HistoryIndex ? aqua : dim);
            }
            Text(controls, "재고와 출하 대기 합계    /    최근 120초 중 기록된 시점을 선택하세요.", 25, 79, 922, 29, 16, grey);
            Button(controls, "- 5초", w - 368, 27, 81, 58, () => app.Seek(app.HistoryIndex - 5));
            var play = Button(controls, "재생", w - 277, 27, 105, 58, app.ToggleReplay, true);
            var text = play.GetComponentInChildren<TextMeshProUGUI>();
            updates.Add(() => text.text = app.PlayingHistory ? "멈춤" : "재생");
            Button(controls, "+ 5초", w - 162, 27, 81, 58, () => app.Seek(app.HistoryIndex + 5));
        }
    }
}
