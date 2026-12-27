using System;

namespace FactoryTwin.Simulation
{
    [Serializable]
    public sealed class Command
    {
        public const int Version = 1;
        public const int Port = 48761;
        public const string Endpoint = "ws://127.0.0.1:48761/plant";
        public int Protocol, Sequence, Value;
        public string Action;
    }

    [Serializable]
    public sealed class Telemetry
    {
        public int Protocol, Sequence, Speed;
        public string Session;
        public bool Accepted, Paused;
        public Plant State;

        public bool IsValid() => Protocol == Command.Version && !string.IsNullOrEmpty(Session)
            && (Speed == 1 || Speed == 2 || Speed == 4) && State != null &&
            State.Mode == Mode.Monitor && State.IsValid();
    }
}
