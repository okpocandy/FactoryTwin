using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using FactoryTwin.Simulation;

namespace FactoryTwin
{
    // The same live application and contracts drive the unattended tour and portfolio export.
    [DefaultExecutionOrder(150)]
    public sealed class Showcase : MonoBehaviour
    {
        FactoryApp app;
        string folder;
        float time;
        int cue;
        bool background;
        readonly List<float> intervals = new List<float>();
        readonly List<string> frames = new List<string>();

        public void Begin(FactoryApp owner, bool export)
        {
            app = owner;
            app.Touring = true;
            background = Application.runInBackground;
            if (!export) return;
            Application.runInBackground = true;
            folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Captures", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            frames.Add("file,screen,tick,good,shipped,quality_percent,mode");
        }

        void Capture(string name)
        {
            if (folder == null) return;
            ExportFrame(app.Camera, Path.Combine(folder, name + ".png"));
            var s = app.Visible;
            frames.Add($"{name}.png,{app.Screen},{s.Tick},{s.Good},{s.Delivered},{s.Quality},{s.Mode}");
        }

        // A hidden or occluded desktop window can have no readable swap chain. Render into
        // a separate colour target and submit the screen-space HUD to that same target.
        static void ExportFrame(Camera camera, string path)
        {
            Canvas.ForceUpdateCanvases();
            var source = camera.targetTexture;
            var old = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            void Composite(ScriptableRenderContext context, Camera current)
            {
                if (camera != current) return;
                using (var commands = new CommandBuffer())
                {
                    commands.SetRenderTarget(target);
                    context.ExecuteCommandBuffer(commands);
                }
                context.DrawUIOverlay(current);
                context.Submit();
            }
            RenderPipelineManager.endCameraRendering += Composite;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderPipelineManager.endCameraRendering -= Composite;
                camera.targetTexture = source;
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(target);
                Destroy(pixels);
            }
        }

        void LateUpdate()
        {
            time += Mathf.Min(.25f, Time.unscaledDeltaTime);
            if (time > .45f && folder == null && app.Rig.Intervened) { End(); return; }
            if (time > 4 && time < 58 && folder != null) intervals.Add(Time.unscaledDeltaTime);
            switch (cue)
            {
                case 0 when time > 1: Capture("01-title"); break;
                case 1 when time > 2: app.Launch(Mode.Career, 0); break;
                case 2 when time > 3: app.Apply(Order.Normal); app.SetSpeed(4); break;
                case 3 when time > 6: Capture("02-contract"); break;
                case 4 when time > 8: app.SetView(ViewMode.Overview); app.Show(Pane.Analysis); break;
                case 5 when time > 10: Capture("03-floor"); break;
                case 6 when time > 11: app.Select(Plant.Robot, true); break;
                case 7 when time > 12 && (app.Line.Robot.Phase > .43f && app.Line.Robot.Phase < .69f || time > 16):
                    Capture("04-robot"); break;
                case 8 when time > 17: app.Select(Plant.CartA, true); break;
                case 9 when time > 19: Capture("05-logistics"); break;
                case 10 when time > 21: app.SetView(ViewMode.Overview); app.TraceProduct(1); break;
                case 11 when time > 22.5f: Capture("05b-trace"); break;
                case 12 when time > 24: app.Back(); break;
                case 13 when time > 27: app.Open(Page.History); app.ToggleReplay(); break;
                case 14 when time > 29: Capture("06-replay"); break;
                case 15 when time > 31: app.Back(); app.SetView(ViewMode.Walk); break;
                case 16 when time > 33: Capture("07-aisle"); break;
                case 17 when time > 35: app.SetView(ViewMode.Overview); app.Show(Pane.Log); break;
                case 18 when time > 46:
                    Capture("08-result");
                    if (folder != null) File.WriteAllText(Path.Combine(folder, "products.csv"), app.Visible.ProductCsv());
                    break;
                case 19 when time > 47: app.Launch(Mode.Monitor); app.Show(Pane.Manage); app.Apply(Order.FaultCell); break;
                case 20 when time > 49.5f: Capture("09-fault"); break;
                case 21 when time > 50: app.Open(Page.Forecast); break;
                case 22 when time > 52: Capture("10-forecast"); break;
                case 23 when time > 54: app.ChooseForecast(Order.Service); app.SetSpeed(4); break;
                case 24 when time > 56.5f: app.SetView(ViewMode.Overview); app.Show(Pane.Machines); break;
                case 25 when time > 58: Capture("11-recovery"); break;
                case 26 when time > 60: End(); return;
                default: return;
            }
            cue++;
        }

        void End()
        {
            app.Home();
            app.Touring = false;
            Application.runInBackground = background;
            if (folder != null)
            {
                File.WriteAllLines(Path.Combine(folder, "frames.csv"), frames);
                intervals.Sort();
                if (intervals.Count > 0)
                {
                    double sum = 0;
                    foreach (float sample in intervals) sum += sample;
                    float p95 = intervals[(intervals.Count - 1) * 95 / 100] * 1000;
                    string data = string.Format(CultureInfo.InvariantCulture,
                        "Unity {0} | {1} | {2}x{3} | {4} frames | {5:F2} s | mean {6:F1} fps | p95 {7:F2} ms | vsync {8} | target {9}",
                        Application.unityVersion, SystemInfo.graphicsDeviceName, Screen.width, Screen.height,
                        intervals.Count, sum, intervals.Count / sum, p95, QualitySettings.vSyncCount, Application.targetFrameRate);
                    File.WriteAllText(Path.Combine(folder, "performance.txt"), data);
                }
                Application.Quit();
            }
            Destroy(this);
        }
    }
}
