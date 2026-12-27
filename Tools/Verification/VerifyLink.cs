using System;
using System.Threading.Tasks;
using FactoryTwin;
using FactoryTwin.Simulation;
using UnityEditor;
using UnityEngine;

// Use a fresh, disposable FactoryTwin simulator on this machine. Start, stop and relaunch it
// outside Unity between the three steps. This script never starts or kills a process.
public static class VerifyLink
{
    static FactoryApp Live()
    {
        var app = UnityEngine.Object.FindAnyObjectByType<FactoryApp>();
        if (!Application.isPlaying || !app || app.Touring) throw new InvalidOperationException("Start Play mode");
        return app;
    }

    static async Task Until(Func<bool> ready, string what, double timeout = 8)
    {
        double end = EditorApplication.timeSinceStartup + timeout;
        while (!ready())
        {
            if (!Application.isPlaying || EditorApplication.timeSinceStartup >= end)
                throw new TimeoutException(what);
            await Task.Yield();
        }
    }

    public static async Task<string> Run()
    {
        var app = Live();
        if (app.Screen != Page.Home) throw new InvalidOperationException("Start at the title");
        app.Launch(Mode.Monitor);
        app.ToggleLink();
        try
        {
            await Until(() => app.Online && app.Current.Tick >= 830, "Initial snapshot");
            if (app.Current.CellFault || app.Current.FindUnit(4).Shipped != 821 || app.Paused)
                throw new InvalidOperationException("A fresh test server is required");
            app.SetSpeed(0);
            await Until(() => app.Paused, "Pause");
            int tick = app.Current.Tick;
            app.Apply(Order.FaultCell);
            await Until(() => app.Current.CellFault, "Fault command");
            app.Apply(Order.Service);
            await Until(() => app.Current.RepairLeft == 80, "Service command");
            if (app.Current.Tick != tick) throw new InvalidOperationException("Clock moved while paused");
            app.SetSpeed(4);
            await Until(() => app.Speed == 4 && !app.Paused && !app.Current.CellFault, "Recovery");
            if (app.Current.Tick - tick < 80) throw new InvalidOperationException("Early recovery");
            return $"PASS {app.Session.Substring(0, 8)} | FT-0004 shipped 82.1 s | paused {tick} | repaired {app.Current.Tick} at 4x";
        }
        catch
        {
            app.Home();
            throw;
        }
    }

    public static async Task<string> Loss()
    {
        var app = Live();
        if (!app.External || app.Screen != Page.Live) throw new InvalidOperationException("Run VerifyLink.Run first");
        await Until(() => !app.Online, "Stop the simulator before running Loss");
        int tick = app.Current.Tick;
        double end = EditorApplication.timeSinceStartup + 1.5;
        await Until(() => EditorApplication.timeSinceStartup >= end, "Observe frozen clock");
        if (app.Online || !app.External || app.Current.Tick != tick)
            throw new InvalidOperationException("Snapshot drift during disconnection");
        return $"PASS {app.Session.Substring(0, 8)} | frozen at {tick} for 1.5 s";
    }

    public static async Task<string> Recover()
    {
        var app = Live();
        if (!app.External || app.Screen != Page.Live) throw new InvalidOperationException("Continue after Loss");
        try
        {
            await Until(() => app.Online && app.History.Count > 0, "Start a new simulator before Recover");
            if (app.Speed != 1 || app.History[0].Tick < 830 || app.History[0].Tick > 930)
                throw new InvalidOperationException("Expected a new session and a fresh history");
            app.Apply(Order.Fast);
            await Until(() => app.Current.Pace == Pace.Boost, "New command after reconnect");
            return $"PASS {app.Session.Substring(0, 8)} | first tick {app.History[0].Tick} | boost confirmed";
        }
        finally { app.Home(); }
    }
}
