using System;
using System.Collections.Generic;
using FactoryTwin.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace FactoryTwin
{
    public enum Page { Home, Contracts, Live, Hold, Forecast, History, Help, Summary }
    public enum Pane { None, Machines, Detail, Manage, Log }

    [DefaultExecutionOrder(100)]
    public sealed class FactoryApp : MonoBehaviour
    {
        [SerializeField] FactoryKit kit;
        [SerializeField] Camera inspection;
        CareerStore store;
        FactoryHud hud;
        readonly List<Plant> history = new List<Plant>(121);
        float accumulated, updateTime, noticeTime, replayTime;
        int lastSave;
        bool snap, playingHistory;
        Page returnPage;
        public Plant Current { get; private set; }
        public Plant Visible => Screen == Page.History && history.Count > 0 ? history[HistoryIndex] : Current;
        public LineView Line { get; private set; }
        public InspectionRig Rig { get; private set; }
        public Page Screen { get; private set; }
        public Pane Panel { get; private set; }
        public Career Profile { get; private set; }
        public int Selected { get; private set; } = Plant.Robot;
        public int Speed { get; private set; } = 1;
        public bool Paused { get; private set; }
        public bool Hidden { get; private set; }
        public string Notice { get; private set; }
        public int HistoryIndex { get; private set; }
        public bool PlayingHistory => playingHistory;
        public IReadOnlyList<Plant> History => history;
        public Camera Camera => inspection;
        public bool OnTitle => Screen == Page.Home || Screen == Page.Contracts || (Screen == Page.Help && returnPage == Page.Home);

        void Awake()
        {
            if (!kit || !inspection) throw new InvalidOperationException("Factory scene references are missing.");
            Application.targetFrameRate = 90;
            store = new CareerStore(Application.persistentDataPath);
            Profile = store.Load();
            Line = new LineView(kit, transform);
            Rig = new InspectionRig(kit, inspection, Line);
            var system = new GameObject("Factory input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.transform.SetParent(transform, false);
            system.GetComponent<EventSystem>().sendNavigationEvents = false;
            hud = new FactoryHud(this);
            Home();
        }

        public void Home()
        {
            SaveCareer();
            Current = Plant.Create(Mode.Monitor).Forecast(83);
            history.Clear();
            accumulated = 0;
            Speed = 1;
            Paused = false;
            Hidden = false;
            Rig.Title(0);
            Open(Page.Home);
        }

        public void Launch(Mode mode, int mission = 0)
        {
            if (mode == Mode.Career && (mission < 0 || mission >= Profile.Unlocked)) return;
            var plant = Plant.Create(mode, mission);
            if (mode != Mode.Career) plant = plant.Forecast(83);
            Begin(plant);
        }

        public void ResumeCareer()
        {
            if (Profile.HasRun) Begin(Profile.Saved.Copy());
        }

        void Begin(Plant plant)
        {
            Current = plant;
            Selected = Plant.Robot;
            Panel = plant.Mode == Mode.Career ? Pane.Manage : Pane.None;
            Speed = 1;
            Paused = Hidden = false;
            accumulated = 0;
            history.Clear();
            Record();
            Rig.Set(ViewMode.Overview, Selected);
            snap = true;
            Open(Page.Live);
            SaveCareer();
        }

        public void Open(Page page)
        {
            if (page == Page.Help) returnPage = Screen;
            if (page == Page.History)
            {
                HistoryIndex = Math.Max(0, history.Count - 16);
                playingHistory = false;
                replayTime = 0;
            }
            Screen = page;
            Hidden = false;
            Notice = null;
            if (page == Page.Hold || page == Page.Summary) SaveCareer();
            Redraw();
        }

        public void Back()
        {
            if (Hidden) { Hidden = false; Redraw(); return; }
            switch (Screen)
            {
                case Page.Home: break;
                case Page.Contracts: Open(Page.Home); break;
                case Page.Help: Open(returnPage); break;
                case Page.Summary: Home(); break;
                case Page.Live: Open(Page.Hold); break;
                default: Open(Page.Live); break;
            }
        }

        public void SetView(ViewMode mode)
        {
            Rig.Set(mode, Selected);
            if (mode == ViewMode.Walk || mode == ViewMode.Overview) Panel = Pane.None;
            Redraw();
        }

        public void Select(int id, bool track = false)
        {
            Selected = id;
            Rig.Select(id);
            if (track) Rig.Set(ViewMode.Track, id);
            Panel = Pane.Detail;
            Redraw();
        }

        public void Show(Pane pane)
        {
            Panel = Panel == pane ? Pane.None : pane;
            Redraw();
        }

        public void SetSpeed(int value)
        {
            if (Screen != Page.Live) return;
            if (value == 0) Paused = !Paused;
            else { Speed = value; Paused = false; }
            hud.Refresh();
        }

        public void Apply(Order order)
        {
            if (Screen != Page.Live) return;
            bool ok = Current.Issue(order);
            Toast(ok ? Plant.Describe(order) + " 적용" : "현재 조건에서는 적용할 수 없습니다");
            if (ok) Redraw();
        }

        public void ChooseForecast(Order choice)
        {
            Open(Page.Live);
            Apply(choice);
        }

        public void Seek(int second)
        {
            HistoryIndex = Mathf.Clamp(second, 0, history.Count - 1);
            if (HistoryIndex == history.Count - 1) playingHistory = false;
            hud.Refresh();
        }

        public void ToggleReplay()
        {
            if (HistoryIndex == history.Count - 1) Seek(0);
            playingHistory = !playingHistory;
            hud.Refresh();
        }

        void Toast(string message)
        {
            Notice = message;
            noticeTime = 2.1f;
            hud.Refresh();
        }

        void Redraw()
        {
            hud.Build();
            updateTime = .12f;
        }

        void Record()
        {
            if (history.Count == 121) history.RemoveAt(0);
            history.Add(Current.Copy());
        }

        void Advance(float elapsed)
        {
            accumulated += elapsed * Speed * Plant.Hz;
            while (accumulated >= 1)
            {
                Current.Step();
                accumulated -= 1;
                if (OnTitle) continue;
                if (Current.Tick % Plant.Hz == 0) Record();
                if (Current.Result != Result.Running)
                {
                    accumulated = 0;
                    Open(Page.Summary);
                    break;
                }
                if (Current.Tick - lastSave >= 100) SaveCareer();
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .25f);
            if (Rig.Escape.WasPressedThisFrame()) Back();
            else if (Rig.Confirm.WasPressedThisFrame())
            {
                if (Screen == Page.Home) Launch(Mode.Monitor);
                else if (Screen == Page.Summary) Launch(Current.Mode, Current.Mission);
                else if (Screen == Page.Hold) Open(Page.Live);
            }
            if (Screen == Page.Live)
            {
                if (Rig.Pause.WasPressedThisFrame()) SetSpeed(0);
                if (Rig.Clean.WasPressedThisFrame()) { Hidden = !Hidden; Redraw(); }
                if (Rig.Cycle.WasPressedThisFrame()) Select((Selected + 1) % 8, true);
            }
            if (OnTitle || (Screen == Page.Live && !Paused)) Advance(dt);
            if (Screen == Page.History && playingHistory)
            {
                replayTime += dt;
                if (replayTime >= .5f) { replayTime -= .5f; Seek(HistoryIndex + 1); }
            }

            Line.Show(Visible, Screen == Page.History ? 0 : accumulated, snap ? 0 : dt * Speed);
            if (OnTitle) Rig.Title(dt);
            else
            {
                int id = Rig.Tick(dt, Screen == Page.Live || Screen == Page.History, snap);
                if (id >= 0 && Screen == Page.Live && !Hidden) Select(id);
            }
            snap = false;
            if (noticeTime > 0 && (noticeTime -= dt) <= 0) Notice = null;
            if ((updateTime -= dt) <= 0)
            {
                updateTime = .12f;
                hud.Refresh();
            }
            hud.PositionLabels();
        }

        void SaveCareer()
        {
            if (Current == null) return;
            lastSave = Current.Tick;
            if (Current.Mode != Mode.Career) return;
            Profile.Capture(Current);
            if (!store.Save(Profile)) Toast("진행 저장 실패 · 폴더 권한을 확인하세요");
        }

        void OnApplicationPause(bool pause) { if (pause && Current != null) SaveCareer(); }
        void OnApplicationQuit() => SaveCareer();

        void OnDestroy()
        {
            Rig?.Dispose();
            hud?.Dispose();
        }
    }
}
