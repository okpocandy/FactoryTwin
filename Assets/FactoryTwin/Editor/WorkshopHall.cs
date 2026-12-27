using FactoryTwin.Simulation;
using UnityEngine;
using static FactoryTwin.Finish;

namespace FactoryTwin.Editor
{
    sealed partial class Workshop
    {
        void Floor()
        {
            for (int x = -5; x < 5; x++)
            for (int z = -3; z < 4; z++)
                Box(Concrete, x * 4 + 2, -.09f, z * 4 + 2, 3.994f, .18f, 3.994f);
            Box(Charcoal, 0, -.17f, 2, 40, .25f, 28);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(Stripe, 0, .004f, side * 1.6f + .19f, 21.7f, .008f, .088f);
                Box(Stripe, side * 10.81f, .004f, .19f, .08f, .008f, 3.26f);
                Box(White, side * 17, .005f, 0, .1f, .009f, 23);
                for (int i = 0; i < 11; i++)
                    Box(White, side * 17.93f, .004f, -4.5f + i * .42f, 1.42f, .009f, .22f);
                Box(Stripe, side * 13, .005f, .75f, 5.9f, .01f, .085f);
                Box(Stripe, side * 15.94f, .005f, 1.72f, .085f, .01f, 2f);
            }

            // Shared lanes are painted under the actual vehicle centres.
            for (int i = 0; i < PlantLayout.Lanes.Length; i++)
            foreach (int j in PlantLayout.Lanes[i])
            {
                var p = new Vector3(PlantLayout.X[i], .006f, PlantLayout.Z[i]);
                var q = new Vector3(PlantLayout.X[j], .006f, PlantLayout.Z[j]);
                var dir = (q - p).normalized;
                float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
                Box(Petrol, (p.x + q.x) / 2, .004f, (p.z + q.z) / 2, .126f, .008f, (p - q).magnitude, yaw);
                for (int s = -1; s <= 1; s += 2)
                {
                    var arrow = (p + q) / 2 + Vector3.Cross(dir, Vector3.up) * .119f * s;
                    Box(White, arrow.x, .011f, arrow.z, .086f, .006f, .44f, yaw + s * 36f);
                    int count = (int)((p - q).magnitude / 1.26f);
                    for (int k = 0; k < count; k++)
                    {
                        Vector3 m = p + dir * (1.05f + k * 1.24f) + Vector3.Cross(dir, Vector3.up) * (.97f * s);
                        Box(White, m.x, .006f, m.z, .067f, .01f, .63f, yaw);
                    }
                }
            }
            Label("AGV  01", White, -4.42f, .013f, -4.63f, .48f, true);
            Label("SLOW", White, -12, .014f, -4.65f, .42f, true);
            Label("SLOW", White, 12, .014f, -4.65f, .42f, true, 180);
            Label("A 01", White, 0, .011f, 3, .95f, true);
            for (int col = 0; col < 3; col++)
            {
                float x = -14 + 12 * col;
                for (int j = 0; j < 19; j++) Box(Stripe, x + j * .32f, .006f, 5, .16f, .008f, .68f, 30);
            }
        }

        void Chargers()
        {
            for (int j = 0; j < 2; j++)
            {
                float x = j == 0 ? -9 : 9;
                Box(Petrol, x, .006f, -9.47f, 2.2f, .012f, 2.65f);
                Label("CHG 0" + (j + 1), White, x, .02f, -8.6f, .26f, true);
                Case(Graphite, x, .57f, -10.72f, 1.23f, 1.14f, .55f);
                Case(Enamel, x, .74f, -10.68f, 1.09f, .66f, .63f);
                Case(Green, x, .91f, -10.35f, .7f, .04f, .02f);
                Case(Rubber, x, .47f, -10.3f, .54f, .28f, .25f);
            }
        }

        void Envelope()
        {
            for (int wall = 0; wall < 4; wall++)
            {
                bool lateral = wall >= 2;
                float sign = wall % 2 == 0 ? 1 : -1;
                float width = lateral ? 28 : 40;
                float yaw = lateral ? 90f * sign : sign == 1 ? 0f : 180f;
                Vector3 origin = lateral ? new Vector3(sign * 20, 0, 2) : new Vector3(0, 0, sign == 1 ? 16 : -12);
                Quaternion q = Quaternion.Euler(0, yaw, 0);
                void Wall(Finish m, float u, float v, float d, float w, float h, float depth)
                {
                    Part(Shape.Box, m, origin + q * new Vector3(u, v, d), new Vector3(w, h, depth), q);
                }
                Wall(Panel, 0, 2.8f, 0, width, 5.6f, .2f);
                Wall(Charcoal, 0, .52f, -.15f, width, 1.04f, .18f);
                Wall(Petrol, 0, 1.23f, -.12f, width, .4f, .08f);
                Wall(Panel, 0, 9.6f, 0, width, 2.3f, .2f);
                Wall(Sky, 0, 7, .08f, width, 2.96f, .12f);
                for (int i = 0; i <= width; i += 2)
                {
                    float u = i - width / 2;
                    Wall(Steel, u, 7, -.09f, .063f, 3.12f, .14f);
                    if (i % 4 != 0) continue;
                    Wall(Enamel, u, 5.27f, -.18f, .29f, 10.55f, .45f);
                    Wall(Alloy, u, 5.27f, -.425f, .46f, 10.55f, .064f);
                    Wall(Yellow, u, .63f, -.48f, .52f, 1.26f, .15f);
                    Wall(Rubber, u, 1.04f, -.57f, .54f, .14f, .08f);
                }
                foreach (float y in new[] { 5.51f, 6.94f, 8.44f }) Wall(Steel, 0, y, -.12f, width, .12f, .11f);
                foreach (float y in new[] { 4.45f, 4.8f, 5.06f })
                    Wall(y > 5 ? Orange : Alloy, 0, y, -.55f, width, .092f, .12f);
                var panel = Bake("02 Wall " + wall, false);
                if (wall == 0) kit.back = panel;
                if (wall == 1) kit.front = panel;
                if (wall == 2) kit.right = panel;
                if (wall == 3) kit.left = panel;
            }

            // High-bay lighting and roof purlins are cut away only for overhead views.
            Box(Panel, 0, 10.74f, 2, 40, .2f, 28);
            for (int i = -3; i < 4; i++)
            {
                float z = 2 + i * 4;
                Box(Steel, 0, 10.17f, z, 40, .21f, .23f);
                Box(Steel, 0, 9.08f, z, 40, .19f, .23f);
                for (int x = -20; x < 20; x += 2)
                {
                    float y = x % 4 == 0 ? 9.07f : 10.17f;
                    Rod(Steel, new Vector3(x, y, z), new Vector3(x + 2, 19.24f - y, z), .135f, true);
                }
                for (int x = -16; x <= 16; x += 8)
                {
                    Box(Graphite, x, 8.78f, z, 3.16f, .22f, .48f);
                    Box(Lamp, x, 8.66f, z, 3, .056f, .39f);
                }
            }
            for (int x = -16; x <= 16; x += 8)
            {
                Box(Steel, x, 10.34f, 2, .18f, .22f, 28);
                Post(Alloy, x + 2, 9.38f, 2, .45f, 28, 0, 90);
                Post(Orange, x + 1.63f, 9.28f, 2, .102f, 28, 0, 90);
            }
            kit.roof = Bake("03 Truss", false);
        }

        void Storage()
        {
            // Picking and shipping portals.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = sign * 14;
                Box(Charcoal, x, 2.25f, 1.15f, 4.2f, 4.5f, 2.15f);
                Box(Graphite, x, 1.86f, .08f, 3.38f, 3.72f, .3f);
                Box(Panel, x, 1.76f, -.1f, 2.92f, 3.5f, .1f);
                Box(Enamel, x, 4.04f, -.04f, 3.86f, .61f, .15f);
                Label(sign < 0 ? "INBOUND 01" : "DISPATCH 02", Graphite, x, 4.04f, -.13f, .33f);
                Box(Steel, x, 4.49f, 1.15f, 4.27f, .119f, 2.29f);
                Box(Alloy, x, 4.375f, -.072f, 4.22f, .077f, .16f);
                Box(Rubber, x, 3.62f, -.135f, 3.39f, .139f, .31f);
                Box(Lamp, x, 3.567f, -.239f, 2.4f, .044f, .12f);
                Box(Petrol, x, .28f, -.18f, 2.95f, .4f, .12f);
                for (int j = -1; j <= 1; j++)
                {
                    Case(Rubber, x + j * .86f, 1.7f, -.159f, .795f, .412f, .091f);
                    Case(DarkGlass, x + j * .86f, 1.7f, -.16f, .72f, .34f, .11f);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float dx = x + side * 1.73f;
                    Box(Alloy, dx - side * .216f, 1.8f, -.158f, .08f, 3.57f, .14f);
                    Box(Steel, dx + side * .2f, 1.82f, .045f, .112f, 3.63f, .118f);
                    Box(Graphite, dx, 3.34f, -.087f, .263f, .45f, .088f);
                    for (int j = 0; j < 4; j++)
                        Box(Yellow, dx + side * .182f, .32f + j * .221f, -.046f, .255f, .107f, .035f, 0, side * 32);
                    Post(Yellow, dx, .57f, -.86f, .18f, 1.14f);
                    Post(Rubber, dx, .89f, -.86f, .19f, .16f);
                    Post(Steel, dx, .05f, -.86f, .33f, .1f);
                    Box(Green, dx, 3.35f, -.15f, .14f, .28f, .06f);
                }
            }

            // Two banks of orange beam shelving with timber skids and mixed totes.
            var rng = new System.Random(9);
            for (int bank = 0; bank < 2; bank++)
            for (int side = -1; side <= 1; side += 2)
            for (int bay = 0; bay < 4; bay++)
            {
                float x = side * (6.6f + bay * 2.83f), z = 7.1f + bank * 5.5f;
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    float u = x + edge * 1.37f;
                    foreach (float d in new[] { -.78f, .78f })
                    {
                        Box(Petrol, u, 2.83f, z + d, .103f, 5.66f, .105f);
                        Box(Yellow, u, .34f, z + d, .19f, .68f, .19f);
                    }
                    for (int j = 0; j < 3; j++)
                        Rod(Steel, new Vector3(u, .35f + 1.69f * j, z - .75f), new Vector3(u, 1.94f + 1.69f * j, z + .75f), .056f, true);
                }
                for (int row = 0; row < 4; row++)
                {
                    float y = .13f + row * 1.44f;
                    Box(Steel, x, y, z, 2.68f, .08f, 1.48f);
                    Box(Orange, x, y, z - .8f, 2.72f, .148f, .1f);
                    Box(Waybill, x, y, z - .86f, .283f, .117f, .012f);
                    for (int slot = -1; slot <= 1; slot += 2)
                    {
                        if (rng.Next(10) == 0) continue;
                        float center = x + slot * .66f;
                        Box(Pine, center, y + .064f, z, 1.18f, .042f, 1.25f);
                        for (int k = -1; k <= 1; k++)
                            Box(Pine, center + k * .51f, y + .121f, z, .123f, .08f, 1.23f);
                        Box(Pine, center, y + .18f, z, 1.18f, .04f, 1.25f);
                        int layers = rng.Next(1, 3);
                        var paint = rng.Next(5) == 0 ? Blue : Crate;
                        for (int l = 0; l < layers; l++)
                        {
                            float top = y + .47f + l * .56f;
                            int pieces = paint == Blue || (bay + row + l + bank) % 3 == 0 ? 2 : 1;
                            float width = 1.13f / pieces;
                            for (int k = 0; k < pieces; k++)
                            {
                                float cx = center + (k - (pieces - 1) * .5f) * width;
                                Case(paint, cx, top, z, width - .016f, .54f, 1.17f);
                                Box(paint == Blue ? Petrol : Pine, cx, top + .212f, z, width, .055f, 1.186f);
                                Box(Waybill, cx - width * .183f, top, z - .591f, .252f, .144f, .015f);
                                Box(Graphite, cx + width * .252f, top, z - .598f, .025f, .54f, .013f);
                                Box(Graphite, cx + width * .252f, top + .274f, z, .025f, .009f, 1.186f);
                            }
                        }
                    }
                }
            }
            ControlRoom();
        }

        void ControlRoom()
        {
            // Elevated control booth. The operator sees the real line and the same live KPIs.
            Box(Graphite, 0, .537f, 11.45f, 8.6f, 1.074f, 5);
            Box(Tread, 0, 1.08f, 11.45f, 8.37f, .05f, 4.85f);
            Box(Enamel, 0, 4.72f, 11.45f, 8.6f, .20f, 5);
            Box(Enamel, 0, 2.88f, 13.93f, 8.6f, 3.68f, .16f);
            Box(Enamel, 0, 4.48f, 9.05f, 8.6f, .68f, .24f);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(Enamel, s * 4.21f, 2.86f, 11.45f, .18f, 3.78f, 5);
                Box(Petrol, s * 4.1f, 2.35f, 11.51f, .041f, .194f, 4.69f);
                Case(Graphite, s * 3.69f, 2.26f, 13.14f, .74f, 2.31f, 1.17f);
                Box(Panel, s * 3.69f, 2.41f, 12.53f, .602f, 1.61f, .04f);
                Box(Teal, s * 3.69f, 3.28f, 12.51f, .413f, .044f, .024f);
                Box(Lamp, s * 1.86f, 4.59f, 11.45f, .24f, .044f, 3.16f);
            }
            Box(Petrol, 0, 4.46f, 8.86f, 8.67f, .91f, .34f);
            Label("FACTORY / TWIN", White, 0, 4.46f, 8.67f, .45f);
            Box(Glass, 0, 2.67f, 8.89f, 8.34f, 2.86f, .035f);
            Box(Enamel, 0, 1.17f, 8.92f, 8.6f, .29f, .26f);
            for (int i = 0; i <= 5; i++)
                Box(Alloy, -4.11f + i * 1.644f, 2.67f, 8.86f, .051f, 2.82f, .121f);
            Box(Charcoal, 0, .58f, 8.85f, 8.64f, 1.16f, .3f);
            Box(Lamp, 0, 4.008f, 8.62f, 8.16f, .045f, .06f);
            Case(Charcoal, 0, 1.875f, 9.876f, 5.96f, .11f, 1.21f);
            Box(Alloy, 0, 1.872f, 10.483f, 5.82f, .049f, .022f);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 1.59f;
                Box(Enamel, x - .721f, 1.468f, 9.866f, .081f, .726f, .94f);
                Case(Graphite, x, 1.959f, 9.788f, .512f, .055f, .327f);
                Box(Steel, x, 2.061f, 9.727f, .113f, .271f, .069f);
                Case(Rubber, x, 2.347f, 9.844f, 1.474f, .672f, .116f);
                Box(Finish.Screen, x, 2.35f, 9.907f, 1.414f, .596f, .018f);
                Box(Teal, x, 2.607f, 9.921f, 1.305f, .013f, .01f);
                Box(Green, x - .62f, 2.036f, 9.91f, .044f, .008f, .008f);
                Case(Rubber, x, 1.954f, 10.26f, .565f, .037f, .181f);
                for (int key = -6; key <= 6; key++)
                    for (int row = -1; row <= 1; row++)
                        Box(row == 1 ? Steel : Charcoal, x + key * .04f, 1.978f, 10.26f + row * .049f, .034f, .013f, .042f);
                Case(Graphite, x - .44f, 1.968f, 10.23f, .096f, .036f, .14f);
            }
            Box(Enamel, 2.313f, 1.468f, 9.866f, .081f, .726f, .94f);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 1.62f;
                Case(Graphite, x, .86f, 6.57f, 1.58f, 1.72f, .86f);
                Box(Panel, x, .55f, 6.12f, 1.4f, .77f, .065f);
                Box(Petrol, x, 1.48f, 6.12f, 1.38f, .28f, .055f);
                Box(Green, x - .5f, 1.49f, 6.07f, .093f, .13f, .06f);
            }
        }
    }
}
