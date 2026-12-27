using System;
using System.Collections.Generic;
using FactoryTwin.Simulation;
using UnityEngine;

namespace FactoryTwin
{
    // Procedural machinery sounds: filtered air, mains harmonics, a servo, a pneumatic clamp and contact clicks.
    public sealed class MachineAudio : IDisposable
    {
        const int SampleRate = 24000;
        const string Setting = "FactoryTwin.Foley";
        readonly List<AudioClip> clips = new List<AudioClip>();
        readonly AudioSource room, motor, servo, hatch, ui;
        readonly AudioClip latch, valve, alarm, click;
        int finished, shipped, oldTick;
        bool fault;
        float lastPhase;
        public int Level { get; private set; }

        public MachineAudio(Transform root)
        {
            AudioSource Create(string name, Vector3 position, float spatial)
            {
                var src = new GameObject(name).AddComponent<AudioSource>();
                src.transform.SetParent(root, false);
                src.transform.localPosition = position;
                src.spatialBlend = spatial;
                src.minDistance = 2.4f;
                src.maxDistance = 26;
                src.dopplerLevel = 0;
                src.playOnAwake = false;
                return src;
            }
            room = Create("Air handling", Vector3.zero, 0);
            motor = Create("Rollers", new Vector3(0, .8f, 0), .89f);
            servo = Create("Joint drives", new Vector3(ArmKinematics.BaseX, 2, 1), .74f);
            hatch = Create("Sealer", new Vector3(5.4f, 1.25f, 0), .68f);
            ui = Create("Operator", Vector3.zero, 0);
            Level = Mathf.Clamp(PlayerPrefs.GetInt(Setting, 2), 0, 3);
            Loop(room, Make("Ventilation", 6, (t, n, air) =>
                air * .74f + .026f * n + .067f * Wave(60, t) + .033f * Wave(118, t), true));
            Loop(motor, Make("Gear train", 4, (t, n, air) =>
                .081f * Wave(94, t) + .037f * Wave(188, t) + .022f * Wave(372, t) +
                (.028f * n + .095f * air) * (1f + .35f * Wave(6, t)), true));
            Loop(servo, Make("Motor drive", 2, (t, n, air) =>
                .11f * Wave(243, t) + .047f * Wave(487, t) + .018f * Wave(1215, t) + .11f * air, true));
            click = Make("Switch", .06f, (t, n, air) => (.26f * n + .24f * Wave(864, t)) * Mathf.Exp(-99f * t));
            latch = Make("Pallet stop", .37f, (t, n, air) => (.52f * air + .27f * Wave(124, t)) * Mathf.Exp(-17 * t)
                + .15f * n * Mathf.Exp(-89 * Mathf.Abs(t - .075f)));
            valve = Make("Air valve", .45f, (t, n, air) => .34f * (n - air) * Mathf.Exp(-11 * t)
                + .18f * Wave(183, t) * Mathf.Exp(-30 * Mathf.Abs(t - .22f)));
            alarm = Make("Warning", .47f, (t, n, air) => .26f * Wave(786, t) *
                Mathf.Clamp01(46f * (.081f - Mathf.Abs(t % .24f - .096f))));
        }

        static float Wave(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);

        AudioClip Make(string name, float duration, Func<float, float, float, float> synth, bool repeat = false)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            var random = new System.Random(count);
            float air = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / SampleRate;
                float n = (float)(2 * random.NextDouble() - 1);
                air = Mathf.Lerp(air, n, .062f);
                float envelope = Mathf.Min(1, Mathf.Min(i, count - i - 1) / (repeat ? 190f : 32f));
                data[i] = synth(t, n, air) * envelope;
            }
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            clips.Add(clip);
            return clip;
        }

        static void Loop(AudioSource source, AudioClip clip)
        {
            source.volume = 0;
            source.clip = clip;
            source.loop = true;
            source.Play();
        }

        float Gain => Level == 0 ? 0 : Level == 1 ? .18f : Level == 2 ? .40f : .83f;

        public void Cycle()
        {
            Level = (Level + 1) % 4;
            PlayerPrefs.SetInt(Setting, Level);
            PlayerPrefs.Save();
        }

        public void Click() => ui.PlayOneShot(click, Gain * .56f);

        public void Update(Plant state, bool running, float dt)
        {
            float alpha = 1 - Mathf.Exp(-11 * dt);
            float gain = Gain;
            float power = running ? gain : 0;
            room.volume = Mathf.Lerp(room.volume, gain * (running ? .33f : .085f), alpha);
            motor.pitch = Mathf.Lerp(motor.pitch, .81f + (int)state.Pace * .17f, alpha);
            motor.volume = Mathf.Lerp(motor.volume, power * (state.CellFault ? .1f : .62f), alpha);
            var cell = state.Cells[Plant.Robot];
            float phase = cell.Progress;
            float velocity = Mathf.Clamp01(Mathf.Abs(phase - lastPhase) * 6);
            bool moving = cell.Part != 0 && cell.Transit == 0 && phase < 1;
            servo.pitch = Mathf.Lerp(servo.pitch, .75f + Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 4)) * .51f + velocity, alpha);
            servo.volume = Mathf.Lerp(servo.volume, moving ? power * .45f : 0, alpha);
            bool alert = state.CellFault || state.CartFault;
            if (running && oldTick > 0 && state.Tick >= oldTick && state.Tick - oldTick < 30)
            {
                if (alert && !fault) ui.PlayOneShot(alarm, gain * .78f);
                if (state.Cells[Plant.Packer].Finished > finished) hatch.PlayOneShot(valve, gain * .79f);
                if (state.Delivered > shipped) ui.PlayOneShot(latch, gain * .66f);
            }
            oldTick = state.Tick;
            lastPhase = phase;
            fault = alert;
            shipped = state.Delivered;
            finished = state.Cells[Plant.Packer].Finished;
        }

        public void Dispose()
        {
            foreach (var clip in clips) UnityEngine.Object.Destroy(clip);
        }
    }
}
