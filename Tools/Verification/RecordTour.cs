using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using FactoryTwin;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Video;
using Object = UnityEngine.Object;

// Run from the title in Play mode with Unity Pipeline. No encoder code enters the player.
public static class RecordTour
{
    const int Fps = 30, Width = 1920, Height = 1080;
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    // Unity has no public API to select a built-in Game view resolution. Change only the current
    // selection and always put it back. Never add custom sizes or modify layout files.
    static int FullHdIndex()
    {
        var type = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes", true);
        var sizes = type.BaseType.GetProperty("instance", Flags).GetValue(null);
        var group = type.GetProperty("currentGroup", Flags).GetValue(sizes);
        var choices = (string[])group.GetType().GetMethod("GetDisplayTexts", Flags).Invoke(group, null);
        int index = Array.FindIndex(choices, s => s.Contains(Width + "x" + Height));
        if (index < 0) throw new InvalidOperationException("Full HD preset missing");
        return index;
    }

    static async Task NextFrame()
    {
        int last = Time.frameCount;
        do { await Task.Yield(); } while (Application.isPlaying && Time.frameCount == last);
        if (!Application.isPlaying) throw new OperationCanceledException("Play mode ended");
    }

    public static Task<string> Sample() => Encode(5, "Artifacts/Preview.mp4");
    public static Task<string> Run() => Encode(60, "Artifacts/FactoryTwin-Raw.mp4");
    public static Task<string> CheckSample() => Inspect(5, "Artifacts/Preview.mp4", new[] { 1, 4 });
    public static Task<string> Check() => Inspect(60, "Builds/FactoryTwin-Tour.mp4", new[] { 1, 6, 8, 10, 14, 19, 22, 25, 29, 33, 37, 41, 46, 49, 52, 58 });

    static async Task<string> Inspect(int length, string file, int[] seconds)
    {
        var player = new GameObject("Review encoded tour").AddComponent<VideoPlayer>();
        var target = RenderTexture.GetTemporary(640, 360, 0);
        var preview = new Texture2D(640, 360, TextureFormat.RGB24, false);
        string fault = null;
        try
        {
            player.playOnAwake = false;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = target;
            player.source = VideoSource.Url;
            player.url = Path.GetFullPath(file);
            player.errorReceived += (_, message) => fault = message;
            player.Prepare();
            double end = EditorApplication.timeSinceStartup + 12;
            while (!player.isPrepared && fault == null && EditorApplication.timeSinceStartup < end) await NextFrame();
            if (!player.isPrepared || fault != null) throw new IOException(fault ?? "Video could not be prepared");
            string info = $"{player.width}x{player.height} | {player.frameCount} frames | {player.frameRate} fps | " +
                $"{player.length:F3} s | {player.audioTrackCount} audio track(s)";
            if (player.width != Width || player.height != Height || Math.Abs(player.length - length) > .1 ||
                Math.Abs(player.frameRate - Fps) > .1 || player.audioTrackCount != 1) throw new IOException(info);
            player.Pause();
            string folder = Path.GetFullPath("Artifacts/Movie");
            Directory.CreateDirectory(folder);
            foreach (int second in seconds)
            {
                end = EditorApplication.timeSinceStartup + 6;
                player.frame = second * Fps;
                do { await NextFrame(); } while (Math.Abs(player.frame - second * Fps) > 1 && fault == null &&
                    EditorApplication.timeSinceStartup < end);
                if (fault != null || Math.Abs(player.frame - second * Fps) > 1) throw new IOException(fault ?? "Failed to seek to " + second);
                await NextFrame();
                var active = RenderTexture.active;
                try
                {
                    RenderTexture.active = target;
                    preview.ReadPixels(new Rect(0, 0, 640, 360), 0, 0, false);
                    File.WriteAllBytes(Path.Combine(folder, $"frame-{second:00}.png"), preview.EncodeToPNG());
                }
                finally { RenderTexture.active = active; }
            }
            return info + $" | checked {seconds.Length} frames";
        }
        finally
        {
            player.Stop();
            player.targetTexture = null;
            Object.Destroy(player.gameObject);
            Object.Destroy(preview);
            RenderTexture.ReleaseTemporary(target);
        }
    }

    static async Task<string> Encode(int seconds, string file)
    {
        var app = Object.FindAnyObjectByType<FactoryApp>();
        if (!Application.isPlaying || !app || app.Screen != Page.Home || app.Touring)
            throw new InvalidOperationException("Start at FactoryTwin's title");
        if (AudioSettings.speakerMode != AudioSpeakerMode.Stereo)
            throw new InvalidOperationException("Stereo output required");
        string output = Path.GetFullPath(file);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var type = typeof(Editor).Assembly.GetType("UnityEditor.GameView", true);
        var view = Resources.FindObjectsOfTypeAll(type).Cast<EditorWindow>().First();
        var size = type.GetProperty("selectedSizeIndex", Flags);
        object previous = size.GetValue(view);
        float initialDelta = Time.captureDeltaTime;
        Texture2D image = null;
        bool audio = false;
        float peak = 0;
        int written = 0, samples = 0, start = 0;
        try
        {
            size.SetValue(view, FullHdIndex());
            view.Repaint();
            Time.captureFramerate = Fps;
            for (int i = 0; i < 15; i++) await NextFrame();
            if (Screen.width != Width || Screen.height != Height)
                throw new InvalidOperationException($"Unexpected size {Screen.width} x {Screen.height}");
            image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var video = new VideoTrackEncoderAttributes(new H264EncoderAttributes
            {
                gopSize = 60, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High
            })
            {
                width = Width, height = Height, frameRate = new MediaRational(Fps), targetBitRate = 12500000
            };
            var sound = new AudioTrackAttributes
            {
                sampleRate = new MediaRational(AudioSettings.outputSampleRate), channelCount = 2
            };
            audio = AudioRenderer.Start();
            if (!audio) throw new InvalidOperationException("Cannot start audio capture");
            using (var encoder = new MediaEncoder(output, video, sound))
            {
                app.BeginTour();
                start = Time.frameCount;
                for (int frame = 0; frame < seconds * Fps; frame++)
                {
                    await NextFrame();
                    if (!app.Touring && frame < seconds * Fps - 2)
                        throw new InvalidOperationException("Tour stopped before frame " + frame);
                    if (frame == 4 * Fps && (app.Screen != Page.Live || app.Speed != 4))
                        throw new InvalidOperationException("Simulation clock drifted away from movie");
                    if (frame == 46 * Fps && app.Screen != Page.Summary)
                        throw new InvalidOperationException("Missing career result");
                    Showcase.RenderFrame(app.Camera, image);
                    if (!encoder.AddFrame(image)) throw new IOException("Video frame " + frame);
                    written++;
                    int count = AudioRenderer.GetSampleCountForCaptureFrame();
                    using (var buffer = new NativeArray<float>(count * 2, Allocator.Temp))
                    {
                        if (!AudioRenderer.Render(buffer) || !encoder.AddSamples(buffer))
                            throw new IOException("Audio frame " + frame);
                        for (int i = 0; i < buffer.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(buffer[i]));
                    }
                    samples += count;
                }
            }
            return $"Frames {written} / {Time.frameCount - start} | {samples} samples per channel | peak {peak:F4} | " +
                   $"{app.Screen} | {app.Current.Tick} ticks | {new FileInfo(output).Length} bytes | {file}";
        }
        finally
        {
            if (audio) AudioRenderer.Stop();
            if (image) Object.Destroy(image);
            Time.captureDeltaTime = initialDelta;
            size.SetValue(view, previous);
            view.Repaint();
            if (app && app.Touring) app.GetComponent<Showcase>().End();
        }
    }
}
