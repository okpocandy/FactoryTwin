using System;

namespace FactoryTwin.Simulation
{
    // Coordinates use Unity's X/Z plane in metres. This graph also drives the painted floor route.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class PlantLayout
    {
        public const int Warehouse = 0, Supply = 1, Packing = 3, Dock = 4, ChargerA = 10, ChargerB = 11;
        public static readonly float[] X = { -14, -9, 0, 9, 14, -14, -9, 0, 9, 14, -9, 9, -14, 0 };
        public static readonly float[] Z = { -3.1f, -3.1f, -3.1f, -3.1f, -3.1f, -6.1f, -6.1f, -6.1f, -6.1f, -6.1f, -9, -9, -9, -9 };
        public static readonly int[][] Lanes = {
            new[] {1}, new[] {2,6}, new[] {3,7}, new[] {4}, new[] {9},
            new[] {0}, new[] {5,10}, new[] {6}, new[] {7,3,11}, new[] {8},
            new[] {12}, new[] {13}, new[] {5}, new[] {7}
        };

        public static float StationX(int index) => -9f + 3.6f * index;
        public static float Distance(int a, int b) => Math.Abs(X[a] - X[b]) + Math.Abs(Z[a] - Z[b]);

        // The layout is static. Cache A* next hops for each pair once, keeping per-tick movement allocation-free.
        static readonly int[,] Routes = BuildRoutes();

        public static int Next(int from, int target) => Routes[from, target];

        static int[,] BuildRoutes()
        {
            int count = X.Length;
            var table = new int[count, count];
            for (int start = 0; start < count; start++)
            for (int end = 0; end < count; end++)
            {
                var g = new float[count];
                var previous = new int[count];
                var closed = new bool[count];
                for (int i = 0; i < count; i++) g[i] = float.PositiveInfinity;
                g[start] = 0;
                while (true)
                {
                    float best = float.PositiveInfinity;
                    int node = -1;
                    for (int i = 0; i < count; i++)
                    {
                        if (closed[i]) continue;
                        float f = g[i] + Distance(i, end);
                        if (f >= best) continue;
                        best = f;
                        node = i;
                    }
                    if (node < 0) throw new InvalidOperationException("Disconnected lane graph");
                    if (node == end) break;
                    closed[node] = true;
                    foreach (int next in Lanes[node])
                    {
                        float candidate = g[node] + Distance(node, next);
                        if (candidate >= g[next]) continue;
                        previous[next] = node;
                        g[next] = candidate;
                    }
                }
                int hop = end;
                while (hop != start && previous[hop] != start) hop = previous[hop];
                table[start, end] = hop;
            }
            return table;
        }
    }
}
