using FactoryTwin.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FactoryTwin
{
    public sealed partial class FactoryHud
    {
        void Analysis(Transform box)
        {
            var stats = new LineAnalysis();
            int lastSecond = -1;
            const int count = LineAnalysis.HistorySeconds + 1;
            var kits = new Image[count];
            var queue = new Image[count];
            for (int i = 0; i < 4; i++) Block(box, edge, 21, 111 + 29 * i, 331, 1);
            for (int i = 0; i < count; i++)
            {
                float x = 24 + i * 10.6f;
                kits[i] = Block(box, aqua, x, 198, 4.3f, 0);
                queue[i] = Block(box, orange, x + 4.6f, 198, 4.3f, 0);
                kits[i].rectTransform.pivot = queue[i].rectTransform.pivot = Vector2.zero;
            }

            updates.Add(() =>
            {
                int second = Live.Tick / Plant.Hz;
                if (second == lastSecond) return;
                lastSecond = second;
                stats.Measure(Live, app.History);
                int cursor = app.History.Count - 1;
                for (int i = count - 1; i >= 0; i--)
                {
                    int time = second - (count - 1 - i);
                    while (cursor >= 0 && app.History[cursor].Tick / Plant.Hz > time) cursor--;
                    var sample = i == count - 1 ? Live :
                        cursor >= 0 && app.History[cursor].Tick / Plant.Hz == time ? app.History[cursor] : null;
                    kits[i].rectTransform.sizeDelta = new Vector2(4.3f, (sample?.Kits ?? 0) * 9.66f);
                    queue[i].rectTransform.sizeDelta = new Vector2(4.3f, (sample?.Packed ?? 0) * 9.66f);
                }
            });

            Value(box, () => $"키트  {Live.Kits} / {Plant.KitCapacity}", 20, 61, 151, 34, 17, aqua, 1);
            Value(box, () => $"출하 대기  {Live.Packed} / {Plant.OutputCapacity}", 160, 61, 192, 34, 17, orange, 1, TextAlignmentOptions.MidlineRight);
            Text(box, "30초 전", 20, 202, 96, 28, 14, grey);
            Text(box, "현재", 267, 202, 85, 28, 14, grey, 0, TextAlignmentOptions.MidlineRight);
            Value(box, () => $"관측   /   최근 {(stats.ToTick - stats.FromTick) * .1f:0.#}초", 19, 240, 332, 33, 16, aqua, 1);
            Pair(box, 279, "출하 / 불량", () => $"{stats.WindowShipments}대  /  {stats.WindowRejects}대");
            var row = Button(box, "", 18, 325, 336, 43, () =>
            {
                if (stats.MostBlocked >= 0) app.Select(stats.MostBlocked, true);
            });
            row.name = "Select blocked stage";
            Text(row.transform, "최장 후속 대기", 10, 0, 129, 42, 16, grey);
            Value(row.transform, () => stats.MostBlocked < 0 ? "없음" : $"{devices[stats.MostBlocked]}  {stats.BlockedTicks * .1f:0.0}초  →",
                136, 0, 190, 42, 16, bright, 1, TextAlignmentOptions.MidlineRight);
            Value(box, () => $"현 조건   /   {stats.Horizon * .1f:0.#}초간 {stats.ProjectedShipments}대 출하 예상", 19, 381, 334, 33, 16, aqua, 1);
            Pair(box, 418, "다음 출하", () => Delay(stats.NextShipment));
            Pair(box, 461, "키트 소진", () => Delay(stats.EmptyKits));
            Pair(box, 504, "대기대 만재", () => Delay(stats.FullBuffer));
            Button(box, "운영안 비교", 18, 562, 336, 52, () => app.Open(Page.Forecast), true, 17);
        }

        static string Delay(int ticks) => ticks < 0 ? "기간 내 없음" : ticks == 0 ? "현재" : $"{ticks * .1f:0.0}초 후";
    }
}
