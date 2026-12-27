using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
        readonly List<float> intervals = new List<float>();
        readonly List<string> frames = new List<string>();

        public void Begin(FactoryApp owner, bool export)
        {
            app = owner;
            app.Touring = true;
            if (!export) return;
            Application.runInBackground = true;
            folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Captures", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            frames.Add("file,screen,tick,good,shipped,quality_percent,mode");
        }

        void Capture(string name)
        {
            if (folder == null) return;
            var pixels = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            try
            {
                RenderFrame(app.Camera, pixels);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
            }
            finally { Destroy(pixels); }
            var s = app.Visible;
            string quality = s.Good + s.Scrap == 0 ? "" : s.Quality.ToString(CultureInfo.InvariantCulture);
            frames.Add($"{name}.png,{app.Screen},{s.Tick},{s.Good},{s.Delivered},{quality},{s.Mode}");
        }

        // A hidden or occluded desktop window can have no readable swap chain. Render into
        // a separate colour target and submit the screen-space HUD to that same target.
        public static void RenderFrame(Camera camera, Texture2D pixels)
        {
            Canvas.ForceUpdateCanvases();
            var source = camera.targetTexture;
            var old = RenderTexture.active;
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            var data = camera.GetComponent<UniversalAdditionalCameraData>();
            var oldAA = data.antialiasing;
            float oldScale = pipeline.renderScale;
            var target = RenderTexture.GetTemporary(pixels.width, pixels.height, 24, RenderTextureFormat.ARGB32);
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
                // A second render within this frame must not reproject the live camera history.
                // Oversample the scene up to UHD. The overlay stays at the requested output size.
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                float scale = Mathf.Min(3840f / pixels.width, 2160f / pixels.height);
                pipeline.renderScale = Mathf.Clamp(scale, 1f, 2f);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            }
            finally
            {
                RenderPipelineManager.endCameraRendering -= Composite;
                data.antialiasing = oldAA;
                pipeline.renderScale = oldScale;
                camera.targetTexture = source;
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        void LateUpdate()
        {
            time += app.FrameDuration;
            if (time > .45f && folder == null && app.Rig.Intervened) { End(); return; }
            if (time > 4 && time < 58 && folder != null) intervals.Add(Time.unscaledDeltaTime);
            switch (cue)
            {
                case 0 when time > 1: Capture("01-title"); break;
                case 1 when time > 2: app.Launch(Mode.Career, 0); break;
                case 2 when time > 3: app.Apply(Order.Normal); app.SetSpeed(4); break;
                case 3 when time > 6: Capture("02-contract"); break;
                case 4 when time > 7: app.SetView(ViewMode.Overview); app.ToggleHud(); break;
                case 5 when time > 7.8f: Capture("03-floor"); break;
                case 6 when time > 8.4f: app.ToggleHud(); app.Show(Pane.Analysis); break;
                case 7 when time > 10.4f: Capture("04-analysis"); break;
                case 8 when time > 11: app.Select(Plant.Robot, true); break;
                case 9 when time > 12 && (app.Line.Robot.Phase > .43f && app.Line.Robot.Phase < .69f || time > 16):
                    Capture("05-robot"); break;
                case 10 when time > 16.8f: app.Select(Plant.CartA, true); app.SetSpeed(2); break;
                case 11 when time > 18 && (app.Current.Carts[0].Load > 0 || time > 20):
                    Capture("06-logistics"); break;
                case 12 when time > 20.5f: app.SetSpeed(4); app.SetView(ViewMode.ControlRoom); app.ToggleHud(); break;
                case 13 when time > 22: Capture("07-control"); break;
                case 14 when time > 23.5f: app.SetView(ViewMode.Overview); app.TraceProduct(1); break;
                case 15 when time > 25: Capture("08-trace"); break;
                case 16 when time > 26.5f: app.Back(); break;
                case 17 when time > 27.6f: app.Open(Page.History); app.ToggleReplay(); break;
                case 18 when time > 29: Capture("09-replay"); break;
                case 19 when time > 30.6f: app.Back(); app.SetView(ViewMode.Walk); break;
                case 20 when time > 33: Capture("10-aisle"); break;
                case 21 when time > 35.5f: app.Select(Plant.Tester, true); break;
                case 22 when app.Current.Scrap > 0 && app.Current.Tick >= app.Current.FindUnit(11).Inspected + 10 || time > 38.5f:
                    Capture("11-reject"); break;
                case 23 when time > 39: app.SetView(ViewMode.Overview); app.Show(Pane.Log); break;
                case 24 when time > 46:
                    Capture("12-result");
                    if (folder != null) File.WriteAllText(Path.Combine(folder, "products.csv"), app.Visible.ProductCsv());
                    break;
                case 25 when time > 47: app.Launch(Mode.Monitor); app.Apply(Order.FaultCell); app.Select(Plant.Driver, true); break;
                case 26 when time > 49: app.Show(Pane.Manage); break;
                case 27 when time > 49.6f: Capture("13-fault"); break;
                case 28 when time > 50: app.Open(Page.Forecast); break;
                case 29 when time > 52: Capture("14-forecast"); break;
                case 30 when time > 54: app.ChooseForecast(Order.Service); app.SetSpeed(4); break;
                case 31 when time > 56.5f: app.SetView(ViewMode.Overview); app.Show(Pane.Machines); break;
                case 32 when time > 58: Capture("15-recovery"); break;
                case 33 when time > 60: End(); return;
                default: return;
            }
            cue++;
        }

        public void End()
        {
            enabled = false;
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
                // A hidden player must keep ticking until Unity processes the quit request.
                // Returning to the menu or restoring focus-based pausing can strand it here.
                Debug.Log($"FactoryTwin export completed: {frames.Count - 1} images. Exiting.");
                Application.Quit(0);
                return;
            }
            app.Home();
            app.Touring = false;
            Destroy(this);
        }
    }
}
