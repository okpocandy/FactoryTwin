using System;
using System.Collections.Generic;
using System.IO;
using FactoryTwin.Simulation;
using TMPro;
using UnityEngine;

namespace FactoryTwin
{
    public sealed partial class FactoryHud
    {
        const int UnitsPerPage = 8;
        int traceId, traceFilter, tracePage;

        internal void OpenProducts(int unit = 0)
        {
            traceId = unit;
            traceFilter = tracePage = 0;
            app.Open(Page.Products);
        }

        void Products()
        {
            var box = Modal(1120, 740, "TRACEABILITY    /    LINE A", "제품 추적");
            Text(box, $"최근 {Plant.TraceCapacity}대   /   {Clock(Live.Tick / Plant.Hz)} 시점의 기록", 649, 52, 438, 36,
                17, grey, 0, TextAlignmentOptions.MidlineRight);
            string[] filters = { "전체", "공정·운송", "출하 완료", "불량 격리" };
            for (int i = 0; i < filters.Length; i++)
            {
                int filter = i;
                var tab = Button(box, filters[i], 32 + i * 126, 110, 119, 43, () =>
                {
                    traceFilter = filter;
                    traceId = tracePage = 0;
                    Build();
                }, false, 16);
                Active(tab, () => traceFilter == filter);
            }
            var selection = new List<UnitTrace>(Plant.TraceCapacity);
            for (int id = Live.Started; id >= Live.OldestId; id--)
            {
                var unit = Live.FindUnit(id);
                if (unit.Id == 0 || (traceFilter == 1 && (unit.Shipped != 0 || unit.Rejected)) ||
                    (traceFilter == 2 && unit.Shipped == 0) || (traceFilter == 3 && !unit.Rejected)) continue;
                if (traceId == id) tracePage = selection.Count / UnitsPerPage;
                selection.Add(unit);
            }
            int pages = Mathf.Max(1, (selection.Count + UnitsPerPage - 1) / UnitsPerPage);
            tracePage = Mathf.Clamp(tracePage, 0, pages - 1);
            int first = tracePage * UnitsPerPage;
            if (selection.Count > 0 && selection.TrueForAll(u => u.Id != traceId)) traceId = selection[first].Id;
            for (int i = first; i < Mathf.Min(first + UnitsPerPage, selection.Count); i++)
            {
                var unit = selection[i];
                var row = Button(box, "", 32, 173 + (i - first) * 51, 498, 46, () => { traceId = unit.Id; Build(); });
                row.name = "FT-" + unit.Id.ToString("0000");
                if (unit.Id == traceId) Block(row.transform, aqua, 0, 0, 4, 46);
                Text(row.transform, $"FT-{unit.Id:0000}", 16, 0, 136, 46, 20, unit.Id == traceId ? aqua : bright, 2);
                Text(row.transform, Clock(unit.Released / Plant.Hz), 153, 0, 92, 46, 18, grey, 2);
                Text(row.transform, UnitStatus(unit), 242, 0, 238, 46, 16,
                    unit.Rejected ? red : unit.Shipped > 0 ? aqua : bright, 1, TextAlignmentOptions.MidlineRight);
            }
            if (selection.Count == 0)
                Text(box, "이 조건에 해당하는 제품이 없습니다.", 32, 208, 496, 70, 17, grey, 0, TextAlignmentOptions.Midline);
            else UnitCard(box, Live.FindUnit(traceId));
            Button(box, "이전", 32, 598, 100, 43, () => { traceId = 0; tracePage--; Build(); }, false, 16, tracePage == 0);
            Text(box, $"{tracePage + 1} / {pages}    ·    {selection.Count}대", 143, 598, 271, 43, 17, grey, 1, TextAlignmentOptions.Midline);
            Button(box, "다음", 430, 598, 100, 43, () => { traceId = 0; tracePage++; Build(); }, false, 16, tracePage >= pages - 1);
            Block(box, edge, 32, 659, 1056, 1);
            var feedback = Text(box, "전체 기록을 CSV로 저장합니다. 단위는 초이며 빈칸은 미관측 값입니다.", 32, 674, 804, 44, 16, grey);
            Button(box, "CSV 내보내기", 863, 673, 225, 46, () => ExportUnits(feedback), true, 17, Live.Started == 0);
        }

        string UnitStatus(UnitTrace unit)
        {
            if (unit.Rejected) return "불량 격리";
            if (unit.Shipped > 0) return "출하 완료";
            if (unit.InTransit) return $"운반차 0{unit.Vehicle}  ·  운송";
            if (unit.InQueue) return "상차 대기";
            int station = Live.LocateUnit(unit.Id);
            return station < 0 ? "기록 없음" : devices[station];
        }

        static string Stamp(int tick) => tick == 0 ? "—" : $"{Clock(tick / Plant.Hz)}.{tick % Plant.Hz}";

        void UnitCard(Transform box, UnitTrace unit)
        {
            var card = Block(box, ink, 554, 110, 534, 531).transform;
            Text(card, $"FT-{unit.Id:0000}", 22, 15, 210, 43, 27, bright, 2);
            Text(card, UnitStatus(unit), 244, 15, 268, 43, 19, unit.Rejected ? red : aqua, 1, TextAlignmentOptions.MidlineRight);
            string[] steps = { "키트 투입", "필터 조립", "자동 체결", "비전 검사", "포장 완료", "출하 대기대", "운반차 적재", "도크 출하" };
            int[] ticks = { unit.Released, unit.Assembled, unit.Fastened, unit.Inspected,
                unit.Boxed, unit.Queued, unit.Loaded, unit.Shipped };
            for (int i = 0; i < ticks.Length; i++)
            {
                float y = 69 + 46 * i;
                bool observed = ticks[i] > 0;
                Color color = i == Plant.Tester && unit.Rejected ? red : observed ? aqua : edge;
                if (i < ticks.Length - 1) Block(card, ticks[i + 1] == 0 ? edge : aqua, 32, y + 23, 2, 47);
                Block(card, color, 28, y + 18, 10, 10);
                Text(card, steps[i], 61, y, 173, 46, 17, observed ? bright : dim);
                if (i == Plant.Tester && observed)
                    Text(card, unit.Rejected ? "NG" : "OK", 240, y, 95, 46, 17, color, 2);
                if (i == 6 && observed) Text(card, $"AGV 0{unit.Vehicle}", 240, y, 120, 46, 17, grey, 2);
                Text(card, Stamp(ticks[i]), 341, y, 165, 46, 19, observed ? bright : dim, 2, TextAlignmentOptions.MidlineRight);
            }
            Block(card, edge, 24, 448, 485, 1);
            int location = Live.LocateUnit(unit.Id);
            var label = unit.Shipped > 0 ? "투입 → 출하" : unit.Rejected ? "투입 → 격리" : "투입 후 경과";
            float elapsed = ((unit.Shipped > 0 || unit.Rejected ? unit.Latest : Live.Tick) - unit.Released) * .1f;
            Text(card, $"{label}    {elapsed:0.0}초", 24, 464, 268, 49, 17, bright, 1);
            if (location >= 0 && Live.Result == Result.Running)
                Button(card, unit.Rejected ? "검사기 보기" : "현재 위치 보기", 315, 465, 194, 47, () =>
                {
                    app.Back();
                    app.Select(location, true);
                }, false, 16);
        }

        void ExportUnits(TextMeshProUGUI feedback)
        {
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "Reports");
                Directory.CreateDirectory(folder);
                string name = $"units-{DateTime.Now:yyyyMMdd-HHmmss-fff}.csv";
                File.WriteAllText(Path.Combine(folder, name), Live.ProductCsv());
                feedback.color = aqua;
                feedback.text = "저장 완료    /    " + Path.Combine(folder, name);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                feedback.color = orange;
                feedback.text = "저장하지 못했습니다. Reports 폴더의 쓰기 권한을 확인하세요.";
            }
        }
    }
}
