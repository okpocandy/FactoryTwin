using System;
using System.Collections.Generic;
using FactoryTwin.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace FactoryTwin
{
    public enum Page { Home, Contracts, Live, Hold, Forecast, History, Help, Summary, Products }
    public enum Pane { None, Machines, Detail, Manage, Log, Analysis }

    [DefaultExecutionOrder(100)]
    public sealed class FactoryApp : MonoBehaviour
    {
        [SerializeField] FactoryKit kit;
        [SerializeField] Camera inspection;
        CareerStore store;
        FactoryHud hud;
        DeviceLink link;
        MotionGuides paths;
        string session;
        int acknowledged;
        bool online;
        readonly List<Plant> history = new List<Plant>(121);
        float accumulated, updateTime, noticeTime, replayTime;
        int lastSave;
        bool snap, playingHistory;
        public bool Touring { get; internal set; }
        // Offline recording can be faster or slower than wall time. Use the encoder cadence for both clocks.
        public float FrameDuration => Touring && Time.captureDeltaTime > 0
            ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, .25f);
        public bool ShowPaths { get; set; } = true;
        Page returnPage;
        public Plant Current { get; private set; }
        public Plant Visible => Screen == Page.History && history.Count > 0 ? history[HistoryIndex] : Current;
        public LineView Line { get; private set; }
        public MachineAudio Audio { get; private set; }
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
        public bool External => link != null;
        public bool Online => online;
        public string Session => session;
        public bool OnTitle => Screen == Page.Home || Screen == Page.Contracts || (Screen == Page.Help && returnPage == Page.Home);

        void Awake()
        {
            if (!kit || !inspection) throw new InvalidOperationException("Factory scene references are missing.");
            Application.targetFrameRate = 90;
            store = new CareerStore(Application.persistentDataPath);
            Profile = store.Load();
            Line = new LineView(kit, transform);
            paths = new MotionGuides(kit, Line.Movables);
            Rig = new InspectionRig(kit, inspection, Line);
            Audio = new MachineAudio(transform);
            var system = new GameObject("Factory input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.transform.SetParent(transform, false);
            system.GetComponent<EventSystem>().sendNavigationEvents = false;
            hud = new FactoryHud(this);
            Home();
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-factoryTour") >= 0 || Array.IndexOf(args, "-exportPortfolio") >= 0)
                BeginTour(Array.IndexOf(args, "-exportPortfolio") >= 0);
        }

        public void Home()
        {
            Detach();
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
            Detach();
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
            if (page == Page.Help || page == Page.Products) returnPage = Screen;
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
                case Page.Help: case Page.Products: Open(returnPage); break;
                case Page.Summary: Home(); break;
                case Page.Live: Open(Page.Hold); break;
                default: Open(Page.Live); break;
            }
        }

        public void SetView(ViewMode mode)
        {
            Rig.Set(mode, Selected);
            if (mode == ViewMode.Walk || mode == ViewMode.Overview || mode == ViewMode.ControlRoom) Panel = Pane.None;
            Redraw();
        }

        public void BeginTour(bool export = false)
        {
            if (GetComponent<Showcase>()) return;
            gameObject.AddComponent<Showcase>().Begin(this, export);
        }

        public void TraceProduct(int id) => hud.OpenProducts(id);
        public void ToggleHud()
        {
            Hidden = !Hidden;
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
            if (External)
            {
                Request(value == 0 ? "pause" : "speed", value == 0 ? (Paused ? 0 : 1) : value);
                return;
            }
            if (value == 0) Paused = !Paused;
            else { Speed = value; Paused = false; }
            hud.Refresh();
        }

        public void Apply(Order order)
        {
            if (Screen != Page.Live) return;
            if (External) { Request("order", (int)order); return; }
            bool ok = Current.Issue(order);
            Toast(ok ? Plant.Describe(order) + " 적용" : "현재 조건에서는 적용할 수 없습니다");
            if (ok && (order == Order.AcceptExtra || order == Order.DeclineExtra)) SaveCareer();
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

        void Detach()
        {
            link?.Dispose();
            link = null;
            online = false;
            session = null;
            acknowledged = 0;
        }

        public void ToggleLink()
        {
            if (Current.Mode != Mode.Monitor || Screen != Page.Live) return;
            if (External)
            {
                Detach();
                Paused = false;
                Speed = 1;
                Toast("로컬 모의 운전으로 전환");
            }
            else
            {
                link = new DeviceLink();
                Toast("로컬 서버 연결 중  ·  127.0.0.1");
            }
            accumulated = 0;
            Redraw();
        }

        void Request(string kind, int value)
        {
            if (!online) { Toast("서버 재연결 대기 중"); return; }
            if (link.Sent > acknowledged || !link.Request(kind, value)) Toast("이전 명령 응답을 기다립니다");
            else Toast("운영 명령 전송");
        }

        void Receive(float dt)
        {
            bool live = link.Connected;
            if (!live && online)
            {
                online = false;
                acknowledged = link.Sent;
                Toast("수신 중단 · 마지막 상태 유지");
            }
            if (Screen != Page.Live) return;
            var data = link.Read();
            if (!live || data == null)
            {
                if (online && !Paused) accumulated = Mathf.Min(.999f, accumulated + dt * Speed * Plant.Hz);
                return;
            }
            bool reset = session != data.Session;
            if (reset)
            {
                history.Clear();
                acknowledged = link.Sent;
            }
            int last = Current.Tick;
            Current = data.State;
            session = data.Session;
            Speed = data.Speed;
            Paused = data.Paused;
            accumulated = 0;
            if (reset || last / Plant.Hz != Current.Tick / Plant.Hz) Record();
            if (!online)
            {
                online = true;
                Toast("가상 설비 서버 동기화 완료");
            }
            if (data.Sequence > acknowledged)
            {
                acknowledged = data.Sequence;
                Toast(data.Accepted ? "서버에서 적용 확인" : "서버가 명령을 거절했습니다");
            }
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
            float dt = FrameDuration;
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
                if (Rig.Clean.WasPressedThisFrame()) ToggleHud();
                if (Rig.Cycle.WasPressedThisFrame()) Select((Selected + 1) % 8, true);
            }
            if (External) Receive(dt);
            else if (OnTitle || (Screen == Page.Live && !Paused)) Advance(dt);
            if (Screen == Page.History && playingHistory)
            {
                replayTime += dt;
                if (replayTime >= .5f) { replayTime -= .5f; Seek(HistoryIndex + 1); }
            }

            Line.Show(Visible, Screen == Page.History ? 0 : accumulated, snap ? 0 : dt * Speed);
            bool guides = Screen == Page.Live && !Hidden && ShowPaths;
            paths.Show(Visible, Line, guides && Panel == Pane.Detail ? Selected : -1, guides && Panel == Pane.Analysis);
            Audio.Update(Visible, OnTitle || (Screen == Page.Live && !Paused && (!External || Online)), dt);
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
            if (Touring || Current.Mode != Mode.Career) return;
            Profile.Capture(Current);
            if (!store.Save(Profile)) Toast("진행 저장 실패 · 폴더 권한을 확인하세요");
        }

        void OnApplicationPause(bool pause) { if (pause && Current != null) SaveCareer(); }
        void OnApplicationQuit() => SaveCareer();

        void OnDestroy()
        {
            Detach();
            Audio?.Dispose();
            Rig?.Dispose();
            hud?.Dispose();
        }
    }
}
