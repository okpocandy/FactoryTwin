using FactoryTwin.Simulation;
using TMPro;
using UnityEngine;

namespace FactoryTwin
{
    public sealed partial class FactoryHud
    {
        void Title()
        {
            Block(root, Hex(0x04121D, .99f), 0, 0, w * .834f, h).sprite = fade;
            Block(root, Hex(0x04121D, .10f), 0, 0, w, h);
            Logo(root, 70, 53, 28);
            Text(root, "ASSEMBLY   /   A01", 120, 48, 360, 37, 18, bright, 2).characterSpacing = 4;
            float y = h * .5f - 304;
            Text(root, "FACTORY", 67, y, 625, 123, 116, bright, 2).characterSpacing = -2;
            Text(root, "TWIN", 67, y + 101, 600, 124, 116, aqua, 2).characterSpacing = -2;
            Text(root, "스마트팩토리 운영 시뮬레이터", 76, y + 247, 545, 43, 26, bright, 1);
            Block(root, aqua, 78, y + 314, 49, 3);
            Text(root, "부품 공급부터 출하까지, 한 교대의 흐름을 지휘하세요.", 76, y + 336, 680, 36, 19, grey);
            float top = y + 406;
            Button(root, "실시간 관제 시작     →", 77, top, 347, 63, () => app.Launch(Mode.Monitor), true, 21);
            Button(root, "커리어", 77, top + 74, 168, 57, () => app.Open(Page.Contracts), false, 19);
            Button(root, "샌드박스", 256, top + 74, 168, 57, () => app.Launch(Mode.Sandbox), false, 19);
            if (app.Profile.HasRun)
                Button(root, "교대 이어하기  /  " + app.Profile.Saved.Contract.Title, 77, top + 142, 347, 50, app.ResumeCareer, false, 16);
            Button(root, "조작 안내", 77, h - 86, 122, 43, () => app.Open(Page.Help), false, 16);
            AudioButton(root, 209, h - 86, 131, 43);
            Button(root, "종료", 350, h - 86, 74, 43, Quit, false, 16);
            Button(root, "자동 시연   60초", w - 248, 48, 193, 46, () => app.BeginTour());
            var live = Block(root, Hex(0x091824, .9f), w - 284, h - 85, 232, 43);
            Block(live.transform, aqua, 18, 18, 8, 8);
            Text(live.transform, "SIMULATION   /   LINE  A", 43, 0, 183, 42, 15, bright, 2);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Contracts()
        {
            var box = Modal(1040, 746, "CAREER    /    SHIFT CONTRACTS", "교대 계약 선택");
            Text(box, "계약별 예산으로 목표를 달성하면 다음 교대가 열립니다. 2번부터는 추가 주문도 받을 수 있습니다.", 32, 105, 946, 31, 17, grey);
            for (int i = 0; i < Contract.All.Length; i++)
            {
                int id = i;
                bool locked = i >= app.Profile.Unlocked;
                var contract = Contract.All[i];
                float y = 158 + i * 63;
                var row = Block(box, i % 2 == 0 ? rail : Hex(0x172C38), 32, y, 976, 57);
                Text(row.transform, $"{i + 1:00}", 16, 0, 62, 57, 21, locked ? dim : aqua, 2);
                Text(row.transform, contract.Title, 68, -1, 214, 57, 20, locked ? dim : bright, 1);
                if (app.Profile.ExtraWon(id))
                    Text(row.transform, "+ 납품", 210, 0, 74, 57, 15, aqua, 1);
                Text(row.transform, $"{contract.Goal}대  /  {Clock(contract.Seconds)}", 286, 0, 173, 57, 18, grey);
                Text(row.transform, $"보상  {contract.Reward:N0}만 원", 460, 0, 199, 57, 16, grey);
                if (app.Profile.Stars[i] > 0) Text(row.transform, $"등급  {app.Profile.Stars[i]} / 3", 683, 0, 118, 57, 16, orange, 1);
                Button(row.transform, locked ? "잠김" : "시작", 842, 7, 126, 43,
                    () => app.Launch(Mode.Career, id), !locked, 17, locked);
            }
            Text(box, $"최고 순수익 합계   {app.Profile.Total:N0}만 원", 33, 678, 430, 40, 18, aqua, 1);
            if (app.Profile.HasRun)
                Text(box, "새 계약을 시작하면 진행 중인 교대를 대체합니다.", 471, 678, 535, 40, 16, orange, 0, TextAlignmentOptions.MidlineRight);
        }

        void Help()
        {
            var box = Modal(840, 711, "OPERATOR GUIDE", "조작 안내");
            string[] keys = { "1 / 2 / 3 / 4 / 5", "W A S D", "마우스 우클릭 드래그", "휠  /  휠 드래그", "클릭  /  Tab", "Space  /  Esc", "H", "생산과 출하", "비교와 기록", "데이터 출처" };
            string[] desc =
            {
                "전체 조망, 자유 회전, 현장 보행, 설비 추적, 관제실",
                "공장 둘러보기 · 현장 시점에서는 지면을 따라 이동",
                "카메라 회전 · 현장 시점에서 고개 돌리기",
                "확대·축소  /  수평 이동",
                "설비·경보를 눌러 상세 보기  /  다음 장비 추적",
                "시간 정지·재개  /  메뉴 또는 뒤로 가기",
                "화면 정보 숨기기 · 다시 누르거나 Esc로 복구",
                "양품이 도크에 도착해야 계약 실적에 반영됩니다.",
                "분석은 45초 예측, 운영안 비교는 최대 90초 모의 운전입니다.",
                "가상 설비의 데이터입니다. 실물 장비는 제어하지 않습니다."
            };
            for (int i = 0; i < keys.Length; i++)
            {
                float y = 122 + i * 50;
                Block(box, edge, 32, y, 776, 1);
                Text(box, keys[i], 35, y, 205, 47, 17, aqua, 1);
                Text(box, desc[i], 244, y, 565, 47, 17, bright);
            }
            Button(box, "돌아가기", 32, 630, 776, 53, app.Back, true);
        }

        void Hold()
        {
            var box = Modal(512, 512, "SHIFT CONTROL", app.External ? "관제 메뉴" : "일시 정지");
            Button(box, "계속하기", 32, 118, 448, 57, app.Back, true, 20);
            Button(box, "조작 안내", 32, 187, 448, 52, () => app.Open(Page.Help));
            Button(box, "현재 교대 다시 시작", 32, 251, 448, 52, () => app.Launch(Live.Mode, Live.Mission));
            Button(box, "메인 메뉴", 32, 315, 448, 52, app.Home);
            AudioButton(box, 32, 379, 219, 52);
            Button(box, "종료", 261, 379, 219, 52, Quit);
            Text(box, app.External ? "메뉴 중에도 외부 서버는 독립적으로 작동합니다." :
                Live.Mode == Mode.Career ? "커리어는 자동 저장됩니다." : "현재 실험은 메뉴로 돌아가면 초기화됩니다.",
                32, 448, 448, 34, 16, grey, 0, TextAlignmentOptions.Midline);
        }

        void Summary()
        {
            var p = Live;
            bool won = p.Result == Result.Won;
            var box = Modal(706, 596, $"CONTRACT   /   {p.Mission + 1:00}", won ? "계약 달성" : "계약 미달");
            Button(box, "제품 추적", 480, 24, 122, 39, () => OpenProducts(), false, 15);
            Text(box, p.Contract.Title + (p.HasExtra ? "   /   추가 주문 포함" : ""), 32, 114, 460, 38, 23, bright, 1);
            Text(box, won ? $"등급  {p.StarCount} / 3" : "재도전 가능", 463, 115, 202, 38, 20, won ? aqua : red, 1, TextAlignmentOptions.MidlineRight);
            string[] names = { "도크 출하량", "양품률", "소비 전력량", "운영 시간", "보상에서 투자·정비비를 뺀 수익" };
            string[] metrics = { $"{p.Delivered} / {p.Target} 대", QualityLabel(p) + " %", $"{p.EnergyWh:0} Wh", Clock(p.Tick / 10), $"{p.NetIncome:N0}만 원" };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 164 + i * 47;
                Block(box, edge, 32, y, 642, 1);
                Text(box, names[i], 32, y, 394, 45, 17, grey);
                Text(box, metrics[i], 420, y, 251, 45, 19, bright, 1, TextAlignmentOptions.MidlineRight);
            }
            string tip = won ? "남은 시간 12.5% 이상과 양품률 95% 이상이면 최고 등급입니다." :
                p.Contract.EnergyLimit > 0 && p.EnergyWh > p.Contract.EnergyLimit ? "전력량 제한을 넘었습니다. 절전으로 전환해 보세요." :
                p.Quality < p.Contract.Yield ? "품질 조건 미달입니다. 정밀 공정을 일찍 켜 보세요." :
                p.CellFault || p.CartFault ? "고장 경보를 확인하고 운영 탭에서 복구하세요." :
                p.HasExtra && p.Delivered >= p.Contract.Goal ? "추가 물량 미달입니다. 수락 전 예상 출하량을 확인해 보세요." : p.Contract.Brief;
            Text(box, tip, 32, 419, 640, 47, 17, won ? aqua : orange);
            Button(box, "메인 메뉴", 32, 499, 185, 58, app.Home);
            Button(box, "다시 시작", 227, 499, 186, 58, () => app.Launch(Mode.Career, p.Mission), !won);
            if (won && p.Mission < Contract.All.Length - 1)
                Button(box, "다음 교대    →", 423, 499, 251, 58, () => app.Launch(Mode.Career, p.Mission + 1), true);
            else Button(box, "계약 목록", 423, 499, 251, 58, () => { app.Home(); app.Open(Page.Contracts); }, won);
        }
    }
}
