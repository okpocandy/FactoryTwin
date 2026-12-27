using System;
using FactoryTwin.Simulation;
using TMPro;
using UnityEngine;

namespace FactoryTwin
{
    public sealed partial class FactoryHud
    {
        void Dashboard()
        {
            detailOnRight = app.Panel != Pane.None;
            var top = Block(root, ink, 0, 0, w, 72, true);
            Logo(root, 26, 22, 25);
            Text(root, "FACTORY TWIN", 70, 0, 225, 72, 27, bright, 2);
            Block(root, edge, 287, 20, 1, 32);
            Text(root, modes[(int)Live.Mode], 310, -1, 158, 72, 20, bright, 1);
            if (Live.Mode == Mode.Monitor)
            {
                var source = Button(root, "서버 연결", 467, 14, 257, 44, app.ToggleLink, false, 15);
                var label = source.GetComponentInChildren<TextMeshProUGUI>();
                updates.Add(() =>
                {
                    label.text = !app.External ? "로컬 모의    /    서버 연결" :
                        app.Online ? "서버 수신 중    /    연결 해제" : "재연결 중    /    로컬 복귀";
                    label.color = !app.External ? grey : app.Online ? aqua : orange;
                });
            }
            else
            {
                Block(root, aqua, 482, 32, 8, 8);
                Text(root, "가상 설비   /   LINE A", 505, 0, 238, 72, 16, grey);
            }
            Value(root, () => Clock(Live.Tick / 10), w - 840, 0, 115, 72, 26, bright, 2);
            var pause = Button(root, "정지", w - 734, 14, 81, 44, () => app.SetSpeed(0), false, 16);
            var pauseText = pause.GetComponentInChildren<TextMeshProUGUI>();
            updates.Add(() => pauseText.text = app.Paused ? "재개" : "정지");
            for (int i = 0; i < 3; i++)
            {
                int speed = 1 << i;
                Active(Button(root, speed + "x", w - 646 + 58 * i, 14, 53, 44, () => app.SetSpeed(speed), false, 16),
                    () => app.Speed == speed && !app.Paused);
            }
            Block(root, edge, w - 462, 20, 1, 32);
            Button(root, "운영안 비교", w - 443, 14, 147, 44, () => app.Open(Page.Forecast), true, 16);
            Button(root, "이력 재생", w - 287, 14, 129, 44, () => app.Open(Page.History), false, 16);
            Button(root, "메뉴  ESC", w - 149, 14, 124, 44, () => app.Open(Page.Hold), false, 16);

            var strip = Surface(root, 25, 94, 628, 86);
            Kpi(strip, 0, "양품 생산", () => Live.Good.ToString("N0"), "대");
            Kpi(strip, 1, "출하 완료", () => Live.Delivered.ToString("N0"), "대");
            Kpi(strip, 2, "양품률", () => QualityLabel(Live), "%");
            Kpi(strip, 3, "설비종합효율", () => (100 * Live.Oee).ToString("0.0"), "%");
            if (Live.Mode == Mode.Career) Goal();
            SidePane();

            var footer = Block(root, ink, 0, h - 68, w, 68, true).transform;
            Text(footer, "시점", 27, 0, 62, 67, 16, grey, 1);
            for (int i = 0; i < views.Length; i++)
            {
                int kind = i;
                var button = Button(footer, $"{i + 1}   {views[i]}", 85 + i * 104, 12, 96, 44,
                    () => app.SetView((ViewMode)kind), false, 16);
                Active(button, () => (int)app.Rig.Mode == kind);
            }
            var toggle = Button(footer, "설비 표식", 612, 12, 112, 44, () => { names = !names; Build(); }, false, 16);
            Active(toggle, () => names);
            Button(footer, "조작 안내", 733, 12, 112, 44, () => app.Open(Page.Help), false, 16);
            Button(footer, "제품 추적", 854, 12, 112, 44, () => OpenProducts(), false, 16);
            Text(footer, app.Touring ? "자동 시연 중      /      클릭하면 시연 종료" :
                "WASD  이동    우클릭  회전    휠  확대    H  숨김", w - 608, 0, 438, 68, 16, grey, 0, TextAlignmentOptions.MidlineRight);
            Value(footer, () => $"{Live.PowerW / 1000f:0.0} kW", w - 153, 0, 128, 68, 22, aqua, 2, TextAlignmentOptions.MidlineRight);

            var alert = Button(root, "", 25, h - 168, 535, 80, () => app.Select(AlertTarget(), true)).transform;
            alert.name = "Focus event";
            var flag = Block(alert, aqua, 0, 0, 4, 80);
            var title = Text(alert, "", 20, 8, 447, 28, 15, aqua, 1);
            var note = Text(alert, "", 20, 35, 447, 36, 18, bright, 1);
            Text(alert, "→", 471, 0, 52, 80, 23, grey, 1, TextAlignmentOptions.Midline);
            updates.Add(() =>
            {
                title.color = flag.color = Live.CellFault || Live.CartFault ? red : Live.Kits <= 1 || Live.Packed >= 4 ? orange : aqua;
                title.text = Live.CellFault || Live.CartFault ? "경보   /   운영 탭에서 복구" :
                    Live.Packed >= 4 ? "출하 적체" : Live.Kits <= 1 ? "공급 주의" : "최근 이벤트";
                note.text = Live.CellFault ? (Live.RepairLeft > 0 ? $"체결기 정비 중    {Live.RepairLeft * .1f:0.0}초" : "체결기 정지 · 구동 토크 이상") :
                    Live.CartFault ? (Live.CartRepairLeft > 0 ? $"운반차 복구 중    {Live.CartRepairLeft * .1f:0.0}초" : "운반차 02 통신 장애") :
                    Live.Packed >= 4 ? $"출하 대기 {Live.Packed}대 · 배차를 확인하세요" :
                    Live.Kits <= 1 ? $"키트 잔여 {Live.Kits}개 · 부품 보급 상태를 확인하세요" :
                    Clock(Live.Events[0].Tick / 10) + "     " + Live.Events[0].Message;
            });
            var toast = Block(root, Hex(0x063634, .97f), w * .5f - 213, h - 148, 426, 52);
            var toastLabel = Text(toast.transform, "", 8, 0, 410, 52, 17, aqua, 1, TextAlignmentOptions.Midline);
            updates.Add(() =>
            {
                bool stale = app.External && !app.Online;
                toast.gameObject.SetActive(!string.IsNullOrEmpty(app.Notice) || app.Paused || stale);
                toastLabel.text = app.Notice ?? (stale ? "수신 대기 · 마지막 상태 표시" : "시간 정지  /  Space로 재개");
            });
            Markers();
        }

        int AlertTarget() => Live.CellFault ? Plant.Driver : Live.CartFault ? Plant.CartB :
            Live.Packed >= 4 ? Plant.Buffer : Live.Kits <= 1 ? Plant.Intake : Live.Events[0].Equipment;

        static string QualityLabel(Plant state) => state.Good + state.Scrap > 0 ? state.Quality.ToString() : "—";

        void Kpi(Transform p, int i, string key, Func<string> getter, string unit)
        {
            float x = 19 + i * 157;
            if (i > 0) Block(p, edge, x - 19, 15, 1, 56);
            Text(p, key, x, 8, 130, 26, 15, grey);
            Value(p, getter, x, 33, 101, 43, 32, i == 1 ? aqua : bright, 2);
            Text(p, unit, x + 100, 39, 32, 35, 17, grey);
        }

        void Goal()
        {
            var c = Live.Contract;
            var box = Surface(root, 25, 193, 433, 211);
            Text(box, $"{Live.Mission + 1:00}    {c.Title}", 18, 12, 265, 36, 22, bright, 1);
            var time = Value(box, () => Clock(Live.Remaining), 278, 11, 134, 36, 27, orange, 2, TextAlignmentOptions.MidlineRight);
            updates.Add(() => time.color = Live.Remaining < 31 ? red : orange);
            Value(box, () => $"출하   {Live.Delivered} / {Live.Target}대", 19, 52, 189, 33, 18, aqua, 1);
            Value(box, () => c.Yield > 0 ? $"목표 양품률  {c.Yield} %" :
                    c.EnergyLimit > 0 ? $"{Live.EnergyWh:0} / {c.EnergyLimit} Wh" : $"보상  {Live.Reward:N0}만 원",
                188, 53, 224, 33, 16, grey, 0, TextAlignmentOptions.MidlineRight);
            Meter(box, 20, 94, 392, () => (float)Live.Delivered / Live.Target, aqua);
            var brief = Text(box, c.Brief, 19, 108, 392, 59, 17, bright);
            brief.textWrappingMode = TextWrappingModes.Normal;
            Value(box, () => $"남은 예산    {Live.Funds:N0}만 원", 19, 167, 206, 31, 16, grey);
            if (Live.HasExtra)
                Text(box, $"추가  +{c.ExtraPay:N0}만 원", 224, 167, 189, 31, 16, orange, 1, TextAlignmentOptions.MidlineRight);
            if (c.ExtraUnits > 0 && Live.Extra == ExtraOrder.Undecided) Offer(c);
        }

        void Offer(Contract c)
        {
            var offer = Surface(root, 25, 417, 433, 238);
            Block(offer, orange, 0, 0, 4, 238);
            Text(offer, "추가 주문 요청", 20, 10, 210, 34, 20, orange, 1);
            var timer = Text(offer, "", 228, 10, 184, 34, 17, bright, 1, TextAlignmentOptions.MidlineRight);
            Text(offer, $"{c.Goal}대 → {c.Goal + c.ExtraUnits}대      보상  +{c.ExtraPay:N0}만 원", 19, 49, 395, 31, 18, bright, 1);
            Text(offer, "납기는 같습니다. 미달 시 전체 보상을 잃습니다.", 19, 82, 395, 30, 16, grey);
            var forecast = Text(offer, "", 19, 119, 394, 32, 16, aqua, 1);
            Button(offer, "기본 계약 유지", 19, 166, 182, 51, () => app.Apply(Order.DeclineExtra), false, 17);
            Button(offer, "추가 주문 수락", 212, 166, 201, 51, () => app.Apply(Order.AcceptExtra), true, 17);
            int last = -1;
            updates.Add(() =>
            {
                offer.gameObject.SetActive(Live.CanDecide);
                int second = Live.Tick / Plant.Hz;
                if (!Live.CanDecide || last == second) return;
                last = second;
                timer.text = $"응답까지   {c.OfferEnd - second}초";
                var preview = Live.Forecast(Live.Remaining, Order.AcceptExtra);
                bool won = preview.Result == Result.Won;
                forecast.color = won ? aqua : orange;
                forecast.text = $"수락 후 현 설정 유지   /   {preview.Delivered}대  ·  {(won ? "달성 예상" : "미달 예상")}";
            });
        }

        void SidePane()
        {
            float left = w - 397;
            var tabs = Surface(root, left, 94, 372, 61);
            string[] names = { "설비", "운영", "분석", "기록" };
            Pane[] panes = { Pane.Machines, Pane.Manage, Pane.Analysis, Pane.Log };
            for (int i = 0; i < panes.Length; i++)
            {
                var pane = panes[i];
                Active(Button(tabs, names[i], 8 + i * 90, 9, 86, 43, () => app.Show(pane), false, 17),
                    () => app.Panel == pane || (pane == Pane.Machines && app.Panel == Pane.Detail));
            }
            if (app.Panel == Pane.None) return;
            var box = Surface(root, left, 162, 372, 636);
            string title = app.Panel == Pane.Machines ? "공정 및 물류" :
                app.Panel == Pane.Manage ? "운영 설정" : app.Panel == Pane.Log ? "이벤트 기록" :
                app.Panel == Pane.Analysis ? "흐름 분석" : devices[app.Selected];
            Text(box, title, 20, 11, 266, 43, 22, bright, 1);
            Button(box, "접기", 285, 13, 68, 36, () => app.Show(Pane.None), false, 15);
            if (app.Panel == Pane.Machines) Machines(box);
            if (app.Panel == Pane.Detail) Details(box);
            if (app.Panel == Pane.Manage) Manage(box);
            if (app.Panel == Pane.Analysis) Analysis(box);
            if (app.Panel == Pane.Log) Log(box);
        }

        void Machines(Transform box)
        {
            for (int i = 0; i < 8; i++)
            {
                int index = i;
                var row = Button(box, "", 18, 66 + 60 * i, 336, 53, () => app.Select(index, true));
                row.name = devices[i];
                Text(row.transform, i < 6 ? $"A{index + 1:00}" : "AGV", 13, 0, 55, 53, 15, dim, 2);
                Text(row.transform, devices[i], 74, 0, 145, 52, 18, bright, 1);
                var t = Value(row.transform, () => states[(int)Live.Status(index)], 218, 0, 101, 53, 16, aqua, 1, TextAlignmentOptions.MidlineRight);
                updates.Add(() => t.color = StateColor(Live.Status(index)));
            }
            Text(box, "항목을 선택하면 설비를 추적합니다.", 19, 561, 339, 42, 16, grey);
        }

        void Log(Transform box)
        {
            for (int i = 0; i < 11; i++)
            {
                int id = i;
                float y = 63 + i * 46;
                var row = Button(box, "", 18, y, 336, 43, () =>
                {
                    if (id < Live.EventCount) app.Select(Live.Events[id].Equipment, true);
                });
                row.name = "Event " + id;
                updates.Add(() => row.gameObject.SetActive(id < Live.EventCount));
                Value(row.transform, () => id < Live.EventCount ? Clock(Live.Events[id].Tick / 10) : "", 10, 0, 58, 43, 16, dim, 2);
                Value(row.transform, () => id < Live.EventCount ? Live.Events[id].Message : "", 73, 0, 257, 43, 15, bright);
            }
            Button(box, "이력 재생", 18, 571, 336, 46, () => app.Open(Page.History));
        }

        void Markers()
        {
            for (int i = 0; i < labels.Length; i++)
            {
                if (!names && !(app.Panel == Pane.Detail && app.Selected == i)) continue;
                int index = i;
                var button = Button(root, devices[i], 0, 0, 125, 35, () => app.Select(index, true), false, 15);
                var chip = Block(button.transform, aqua, 0, 0, 5, 35);
                labels[i] = (RectTransform)button.transform;
                updates.Add(() => chip.color = StateColor(Live.Status(index)));
            }
        }

        public void PositionLabels()
        {
            if (app.Screen != Page.Live || app.Hidden) return;
            for (int i = 0; i < labels.Length; i++)
            {
                var t = labels[i];
                if (!t) continue;
                var p = app.Camera.WorldToViewportPoint(app.Line.Location(i) + Vector3.up * (i < 6 ? 1.93f : .93f));
                float x = p.x * w - 62.5f, y = (1 - p.y) * h - 35;
                bool show = p.z > 0 && x >= 8 && x < w - 135 && y > 77 && y < h - 115 &&
                    !(x > w - 534 && (detailOnRight || y < 159)) &&
                    !(x < 655 && y < 182) && !(x < 462 && Live.Mode == Mode.Career && y < (Live.CanDecide ? 661 : 407)) &&
                    !(x < 565 && y > h - 210);
                t.gameObject.SetActive(show);
                t.anchoredPosition = new Vector2(x, -y);
            }
        }
    }
}
