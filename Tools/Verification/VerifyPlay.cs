using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using FactoryTwin;
using FactoryTwin.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Run via Unity Pipeline in Play mode, from the title screen. No test code is shipped in the player.
public static class VerifyPlay
{
    static void Require(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException(description);
    }

    static void Press(string text)
    {
        var button = GameObject.Find(text)?.GetComponent<Button>();
        Require(button != null && button.isActiveAndEnabled && button.interactable, text);
        button.onClick.Invoke();
    }

    static void VerifyOverview(FactoryApp app)
    {
        var cam = app.Camera;
        var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var cameraData = cam.GetComponent<UniversalAdditionalCameraData>();
        var scale = pipeline.renderScale;
        var aa = cameraData.antialiasing;
        var live = cam.targetTexture;
        var image = new Texture2D(640, 360, TextureFormat.RGB24, false);
        try
        {
            foreach (float aspect in new[] { 16f / 9, 16f / 10, 4f / 3 })
            {
                cam.aspect = aspect;
                app.Rig.Tick(0, false, true);
                foreach (float x in new[] { -16.1f, 16.1f })
                {
                    var p = cam.WorldToViewportPoint(new Vector3(x, 4.5f, 0));
                    Require(p.z > 0 && p.x > .01f && p.x < .99f && p.y > .05f && p.y < .95f, "Dock framing " + aspect);
                }
            }
            cam.aspect = 16f / 9;
            app.Rig.Tick(0, false, true);
            Showcase.RenderFrame(cam, image);
            Require(cam.targetTexture == live && scale == pipeline.renderScale && cameraData.antialiasing == aa,
                "Capture changed camera or pipeline");
        }
        finally
        {
            cam.ResetAspect();
            UnityEngine.Object.Destroy(image);
        }
    }

    public static async Task<string> Run()
    {
        var app = UnityEngine.Object.FindAnyObjectByType<FactoryApp>();
        Require(Application.isPlaying && app && app.Screen == Page.Home, "Start at the title");
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var field = typeof(FactoryApp).GetField("store", flags);
        var profile = typeof(FactoryApp).GetProperty("Profile");
        var original = field.GetValue(app);
        var previous = app.Profile;
        var path = Path.GetFullPath("Artifacts/profile-check");
        var store = new CareerStore(path);
        field.SetValue(app, store);
        profile.SetValue(app, new Career());
        float maxError = 0;
        try
        {
            Press("실시간 관제 시작     →");
            app.SetSpeed(0);
            Require(app.Screen == Page.Live && app.Current.Mode == Mode.Monitor, "Monitor start");
            foreach (ViewMode mode in Enum.GetValues(typeof(ViewMode)))
            {
                app.SetView(mode);
                app.Rig.Tick(.02f, true, true);
                Require(app.Rig.Mode == mode && app.Camera.transform.position.sqrMagnitude > 1, "Camera " + mode);
            }
            Require(app.Camera.transform.position.z > 10 && app.Camera.transform.forward.z < -.8f, "Control booth view");
            app.SetView(ViewMode.Overview);
            VerifyOverview(app);
            Press("제품 추적");
            Require(app.Screen == Page.Products && app.Current.FindUnit(1).Shipped > 0, "Trace window");
            Press("출하 완료");
            Press("FT-0001");
            Press("공정·운송");
            Press("현재 위치 보기");
            Require(app.Screen == Page.Live && app.Panel == Pane.Detail, "Locate unit");
            for (int i = 0; i <= 1000; i++)
            {
                app.Line.Robot.Evaluate(i / 1000f, true);
                Require(app.Line.Robot.Reachable, "Unreachable pose");
                maxError = Mathf.Max(maxError, app.Line.Robot.ErrorMm);
            }
            Require(maxError < .01f, "Transform mismatch");
            var data = app.Current;
            app.Apply(Order.FaultCell);
            Press("Focus event");
            Require(app.Selected == Plant.Driver && app.Panel == Pane.Detail, "Alarm focus");
            Press("기록");
            Press("Event 0");
            Require(app.Selected == Plant.Driver && app.Rig.Mode == ViewMode.Track, "Event focus");
            Press("분석");
            Require(app.Panel == Pane.Analysis, "Analysis pane");
            int tick = data.Tick;
            Press("운영안 비교");
            Require(data.Tick == tick && data.RepairLeft == 0, "Forecast leaked into live state");
            app.ChooseForecast(Order.Service);
            Require(data.RepairLeft == 80, "Apply forecast");
            app.Home();
            app.Launch(Mode.Career);
            Press("표준");
            for (int i = 0; i < 416; i++) app.Current.Step();
            app.Open(Page.Hold);
            var saved = store.Load();
            Require(saved.HasRun && saved.Saved.Tick == 416, "Save");
            app.Home();
            app.ResumeCareer();
            Require(app.Current.Tick == 416 && app.Current.Pace == Pace.Normal, "Resume");
            for (int i = 0; i < 1800; i++) app.Current.Step();
            for (int i = 0; i < 80 && app.Screen != Page.Summary; i++) await Task.Yield();
            Require(app.Screen == Page.Summary && app.Current.Result == Result.Won && app.Profile.Unlocked == 2, "Win");
            Press("제품 추적");
            Press("불량 격리");
            Press("FT-0011");
            Require(app.Current.FindUnit(11).Rejected && app.Current.FindUnit(11).Shipped == 0, "Reject trace");
            app.Back();
            Require(app.Screen == Page.Summary, "Return to summary");
            Press("다시 시작");
            Require(app.Current.Tick == 0 && app.Current.Delivered == 0 && app.Current.Pace == Pace.Economy, "Restart");
            for (int i = 0; i < 1800; i++) app.Current.Step();
            for (int i = 0; i < 80 && app.Screen != Page.Summary; i++) await Task.Yield();
            Require(app.Screen == Page.Summary && app.Current.Result == Result.Lost, "Fail");
            app.Home();
            app.Launch(Mode.Career, 1);
            app.SetSpeed(0);
            app.Apply(Order.Fast);
            app.Apply(Order.TogglePrecision);
            for (int i = 0; i < 600; i++)
            {
                app.Current.Step();
                if (app.Current.CellFault && app.Current.RepairLeft == 0) app.Current.Issue(Order.Service);
            }
            app.Show(Pane.Analysis);
            Press("추가 주문 수락");
            Require(app.Current.HasExtra && app.Current.Target == 17 && store.Load().Saved.HasExtra, "Offer save");
            app.Home();
            app.ResumeCareer();
            Require(app.Current.HasExtra && !app.Current.CanDecide && app.Current.Tick == 600, "Offer resume");
            for (int i = 0; i < 1800; i++) app.Current.Step();
            for (int i = 0; i < 80 && app.Screen != Page.Summary; i++) await Task.Yield();
            Require(app.Screen == Page.Summary && app.Profile.ExtraWon(1) && app.Profile.Earnings[1] == 1020,
                "Extra order payout");
            app.Home();
            app.Launch(Mode.Sandbox);
            app.Apply(Order.UpgradeFleet);
            app.Apply(Order.FaultCart);
            Require(app.Current.Payload == 5 && app.Current.CartFault, "Sandbox");
            app.Apply(Order.RestoreFleet);
            var repaired = app.Current.Forecast(6);
            Require(!repaired.CartFault && app.Current.CartFault, "Independent simulation");
            Require(store.Save(app.Profile), "Backup write");
            File.WriteAllText(Path.Combine(path, "factory-career.json"), "{broken");
            Require(store.Load().Unlocked == 3 && store.Load().ExtraWon(1), "Backup recovery");
            var old = new Career { Version = 1, HasRun = true, Saved = Plant.Create(Mode.Career).Forecast(35) };
            old.Saved.Traces = null;
            File.WriteAllText(Path.Combine(path, "factory-career.json"), JsonUtility.ToJson(old));
            var migrated = store.Load();
            Require(migrated.Version == 2 && migrated.HasRun && migrated.Saved.Tick == 350 && migrated.Saved.FindUnit(1).Id == 0,
                "Migrate older save without inventing timestamps");
            var later = migrated.Saved.Forecast(60);
            Require(later.IsValid() && later.FindUnit(later.Started).Id == later.Started, "Trace after migration");
            return "PASS | 5 cameras, 3 aspects, capture, alarms, analysis, trace, forecast, career, restart, extra order, backup, migration, sandbox, 1001 poses | max " + maxError + " mm";
        }
        finally
        {
            app.Home();
            profile.SetValue(app, previous);
            field.SetValue(app, original);
            app.Home();
        }
    }
}
