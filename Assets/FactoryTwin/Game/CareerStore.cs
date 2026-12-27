using System;
using System.IO;
using FactoryTwin.Simulation;
using UnityEngine;

namespace FactoryTwin
{
    [Serializable]
    public sealed class Career
    {
        public int Version = 2;
        public int Unlocked = 1;
        public int[] Stars = new int[Contract.All.Length];
        public int[] Earnings = new int[Contract.All.Length];
        // One bit per contract. Existing version 1 saves start with no optional orders completed.
        public int CompletedExtras;
        public bool ExtraWon(int id) => (CompletedExtras & (1 << id)) != 0;
        // JsonUtility represents inline classes even when null, so resume has an explicit flag.
        public bool HasRun;
        public Plant Saved;

        public int Total
        {
            get
            {
                int sum = 0;
                foreach (int n in Earnings) sum += n;
                return sum;
            }
        }

        public void Capture(Plant current)
        {
            if (current.Mode != Mode.Career) return;
            HasRun = current.Result == Result.Running;
            Saved = HasRun ? current.Copy() : null;
            if (current.Result != Result.Won) return;
            int id = current.Mission;
            Unlocked = Math.Max(Unlocked, Math.Min(Stars.Length, id + 2));
            Stars[id] = Math.Max(Stars[id], current.StarCount);
            Earnings[id] = Math.Max(Earnings[id], current.NetIncome);
            if (current.HasExtra) CompletedExtras |= 1 << id;
        }

        public bool Valid()
        {
            if (Version != 2 || Unlocked < 1 || Unlocked > Contract.All.Length || Stars == null ||
                Stars.Length != Contract.All.Length || Earnings == null || Earnings.Length != Stars.Length) return false;
            return !HasRun || (Saved != null && Saved.IsValid() && Saved.Mode == Mode.Career &&
                               Saved.Mission < Unlocked && Saved.Result == Result.Running);
        }
    }

    public sealed class CareerStore
    {
        readonly string path;
        public CareerStore(string folder) => path = Path.Combine(folder, "factory-career.json");

        Career Read(string file)
        {
            try
            {
                if (!File.Exists(file)) return null;
                var state = JsonUtility.FromJson<Career>(File.ReadAllText(file));
                if (state != null && state.Version == 1)
                {
                    if (state.Saved != null) state.Saved.Traces = new UnitTrace[Plant.TraceCapacity];
                    state.Version = 2;
                }
                return state != null && state.Valid() ? state : null;
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public Career Load() => Read(path) ?? Read(path + ".bak") ?? new Career();

        public bool Save(Career state)
        {
            if (!state.Valid()) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                using (var stream = File.Create(temp))
                using (var writer = new StreamWriter(stream))
                {
                    writer.Write(JsonUtility.ToJson(state));
                    writer.Flush();
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(temp, path, Read(path) == null ? null : path + ".bak");
                else File.Move(temp, path);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
