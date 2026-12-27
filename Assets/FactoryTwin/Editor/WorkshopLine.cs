using FactoryTwin.Simulation;
using UnityEngine;
using static FactoryTwin.Finish;

namespace FactoryTwin.Editor
{
    sealed partial class Workshop
    {
        void Line()
        {
            Box(Graphite, 0, .843f, 0, 20.18f, .12f, .91f);
            for (int i = 0; i < 146; i++)
                Post(Alloy, -9.92f + i * .137f, .88f, 0, .115f, .83f, 0, 90);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(Alloy, 0, .86f, s * .46f, 20.24f, .179f, .094f);
                Box(Steel, 0, .861f, s * .51f, 20.24f, .021f, .016f);
                Box(Steel, 0, .27f, s * .39f, 20f, .085f, .065f);
                if (s > 0) Box(Alloy, 0, 1.02f, .4f, 20.19f, .045f, .04f);
                else
                {
                    Box(Alloy, -4.36f, 1.02f, -.4f, 11.47f, .045f, .04f);
                    Box(Alloy, 6.16f, 1.02f, -.4f, 7.87f, .045f, .04f);
                }
                for (int j = 0; j < 18; j++)
                {
                    float x = -9.99f + j * 1.175f;
                    Box(Steel, x, .47f, s * .4f, .082f, .81f, .085f);
                    Box(Graphite, x, .95f, s * .47f, .05f, .2f, .055f);
                    Post(Rubber, x, .047f, s * .4f, .158f, .094f);
                    Post(Alloy, x, .15f, s * .4f, .061f, .19f);
                }
            }

            foreach (float x in new[] { -7.16f, -3.63f, 0, 3.56f, 7.19f })
            {
                Case(Petrol, x, .66f, -.57f, .44f, .31f, .22f);
                Post(Alloy, x, .67f, -.74f, .27f, .23f, 0, 90);
                Post(Graphite, x, .67f, -.89f, .2f, .09f, 0, 90);
                Post(Blue, x, .67f, -.96f, .13f, .075f, 0, 90);
                Box(Rubber, x + .44f, 1.03f, -.48f, .114f, .17f, .1f);
                Box(Teal, x + .44f, 1.13f, -.48f, .072f, .034f, .078f);
                Rod(Rubber, new Vector3(x + .44f, 1.02f, -.526f), new Vector3(x + .24f, .52f, -.526f), .025f);
            }
            Bake("05 Drive train");
            foreach (int id in new[] { PlantLayout.Warehouse, PlantLayout.Supply, PlantLayout.Packing, PlantLayout.Dock })
                TransferTable(PlantLayout.X[id]);
            Bake("05 Transfer tables");

            string[] labels = { "01 KIT", "02 ARM", "03 FIX", "04 TEST", "05 PACK", "06 OUT" };
            for (int i = 0; i < labels.Length; i++)
            {
                float x = PlantLayout.StationX(i);
                if (i == 1) RobotBay(x);
                else if (i == 0 || i == 5) EndOfLine(x, i == 0);
                else Portal(x, i);

                // Industrial controller and E-stop.
                float hmi = x + .9f;
                Box(Alloy, hmi, 1.17f, -1.04f, .065f, 2.12f, .088f);
                Box(Graphite, hmi, .09f, -1.04f, .31f, .18f, .36f);
                Case(Graphite, hmi, 1.33f, -1.08f, .54f, .47f, .147f);
                Box(Finish.Screen, hmi, 1.385f, -1.16f, .428f, .23f, .024f);
                Box(Graphite, hmi, 1.465f, -1.18f, .399f, .026f, .012f);
                for (int k = 0; k < 6; k++)
                    Box(k == 3 ? Amber : Teal, hmi + k * .031f - .17f, 1.342f, -1.18f, .018f, .03f + k * .013f, .012f);
                for (int k = 0; k < 3; k++)
                    Box(Alloy, hmi + .105f, 1.337f + k * .028f, -1.18f, .155f - k * .023f, .011f, .012f);
                Post(Yellow, hmi + .14f, 1.19f, -1.167f, .11f, .04f, 0, 90);
                Post(Red, hmi + .14f, 1.19f, -1.2f, .067f, .048f, 0, 90);
                Post(Rubber, hmi, 2.2f, -1.04f, .133f, .078f);
                Post(Steel, hmi, 2.41f, -1.04f, .055f, .4f);
                Post(Graphite, hmi, 2.59f, -1.04f, .114f, .056f);
                Box(Graphite, x, .51f, -.73f, 1.46f, .334f, .072f);
                Box(Yellow, x - .701f, .51f, -.77f, .052f, .334f, .021f);
                Label(labels[i], White, x + .036f, .51f, -.777f, .181f);
                Bake("06 Station " + (i + 1));
            }
        }

        void TransferTable(float x)
        {
            Case(Graphite, x, .289f, -1.391f, 1.14f, .45f, 1.25f);
            Box(Panel, x, .269f, -2.018f, .824f, .235f, .03f);
            Box(Rubber, x, .513f, -1.391f, 1.08f, .021f, 1.26f);
            for (int roller = 0; roller < 10; roller++)
                Post(Alloy, x, .525f, -1.954f + roller * .125f, .097f, 1.032f, 90);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(Steel, x + side * .554f, .524f, -1.39f, .069f, .109f, 1.288f);
                Box(Yellow, x + side * .554f, .586f, -1.39f, .073f, .03f, 1.273f);
                Box(Teal, x + side * .52f, .428f, -2.02f, .052f, .062f, .026f);
                Post(Rubber, x + side * .491f, .055f, -1.92f, .125f, .11f);
            }
        }

        void Base(float x)
        {
            Case(Charcoal, x, .43f, 0, 2.08f, .75f, 1.38f);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(Enamel, x + .49f * side, .435f, -.69f, .96f, .638f, .04f);
                Box(Steel, x + .94f * side, .61f, -.719f, .056f, .084f, .04f);
                for (int k = 0; k < 4; k++)
                    Box(Steel, x + .69f * side, .18f + k * .034f, -.719f, .35f, .014f, .022f);
                Post(Rubber, x + .92f * side, .05f, -.57f, .167f, .1f);
                Post(Rubber, x + .92f * side, .05f, .57f, .167f, .1f);
            }
        }

        void Portal(float x, int id)
        {
            Base(x);
            float top = id == 3 ? 2.13f : 2.51f;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int d = -1; d <= 1; d += 2)
                {
                    float u = x + s * .936f;
                    Box(Alloy, u, (top + .8f) / 2, d * .63f, .103f, top - .8f, .093f);
                    Box(Charcoal, u, (top + .8f) / 2, d * .681f, .037f, top - .8f, .012f);
                    Box(Graphite, u, top - .096f, d * .631f, .143f, .22f, .135f);
                    Box(Yellow, u, 1.11f, d * .631f, .114f, .31f, .114f);
                }
                float sill = id == 3 && s == -1 ? 1.54f : 1f;
                Box(Glass, x, (top + sill) / 2, s * .65f, 1.79f, top - sill, .022f);
                Box(Alloy, x, sill + .011f, s * .653f, 1.88f, .073f, .057f);
                Box(Graphite, x + s * .86f, 1.1f, -.69f, .048f, .064f, .08f);
            }

            Case(Enamel, x, top, 0, 2.18f, .34f, 1.58f);
            Box(Petrol, x, top - .086f, -.792f, 1.97f, .069f, .031f);
            Box(Lamp, x, top - .18f, -.5f, 1.5f, .04f, .06f);
            Label(id == 2 ? "TORQUE" : id == 3 ? "VISION" : "PACKING", Graphite, x, top + .047f, -.8f, .123f);
            if (id == 2)
            {
                Box(Steel, x, 2.25f, 0, 1.48f, .19f, .67f);
                for (int k = -1; k <= 1; k += 2)
                {
                    Post(Alloy, x + k * .25f, 2.073f, 0, .157f, .43f);
                    Post(Graphite, x + k * .25f, 1.899f, 0, .21f, .1f);
                    Case(Petrol, x + k * .25f, 2.8f, 0, .32f, .33f, .5f);
                }
            }
            if (id == 3)
            {
                Case(Graphite, x, 1.89f, 0, .39f, .208f, .39f);
                Post(Rubber, x, 1.74f, 0, .186f, .159f);
                Post(Teal, x, 1.66f, 0, .13f, .017f);
                Box(DarkGlass, x, 1.49f, .648f, 1.78f, .84f, .038f);
                // A dedicated reject chute keeps failed housings clear of the downstream packer.
                Box(Charcoal, x, .786f, -1.16f, .86f, .247f, 1.314f);
                for (int j = 0; j < 10; j++)
                    Post(Alloy, x, .892f, -.644f - j * .116f, .092f, .734f, 90);
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(Orange, x + s * .412f, .965f, -1.147f, .072f, .137f, 1.338f);
                    Box(Steel, x + s * .365f, .352f, -1.698f, .063f, .704f, .061f);
                }
                Box(Orange, x, .89f, -1.805f, .896f, .287f, .052f);
                Label("NG HOLD", Rubber, x, .899f, -1.836f, .114f);
            }
            if (id == 4)
            {
                Post(Pine, x + .49f, 2.9f, .06f, .67f, .52f, 0, 90);
                Post(Graphite, x + .49f, 2.9f, 0, .176f, .85f, 0, 90);
                Box(Steel, x + .49f, 2.79f, -.346f, .097f, .43f, .081f);
                Box(Enamel, x, 2.16f, 0, 1.64f, .4f, .84f);
                Post(Alloy, x, 1.935f, 0, .26f, .33f);
            }
        }

        void EndOfLine(float x, bool incoming)
        {
            Base(x);
            Box(Graphite, x, .46f, 1.19f, 2.44f, .83f, 1.23f);
            Box(Alloy, x, .88f, 1.19f, 2.5f, .12f, 1.24f);
            for (int k = -1; k <= 1; k += 2)
            {
                Box(Enamel, x + k * 1.19f, 1.02f, 1.12f, .1f, .24f, 1.42f);
                Box(Yellow, x + k * 1.14f, .53f, -.66f, .18f, 1.06f, .18f);
            }
            if (!incoming) return;
            Box(Alloy, x, 1.69f, 1.67f, 2.6f, .11f, .11f);
            for (int s = -1; s <= 1; s += 2)
                Box(Steel, x + s * 1.21f, 1.32f, 1.67f, .11f, .85f, .11f);
        }

        void RobotBay(float x)
        {
            Case(Charcoal, x, .27f, 1.45f, 1.06f, .54f, 1.09f);
            Post(Alloy, x, .555f, 1.45f, .98f, .15f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                Post(Graphite, x + Mathf.Cos(angle) * .42f, .654f, 1.45f + Mathf.Sin(angle) * .42f, .075f, .064f);
            }
            Case(Graphite, x + 1.14f, .46f, 1.41f, .71f, .9f, .72f);
            Case(Alloy, x + 1.14f, .934f, 1.41f, .74f, .077f, .74f);
            Post(Petrol, x + 1.14f, .994f, 1.41f, .55f, .056f);

            for (int i = -1; i <= 1; i++)
            {
                float u = x + i * 1.91f;
                Box(Yellow, u, 1.09f, 2.98f, .103f, 2.18f, .103f);
                Box(Rubber, u, .07f, 2.98f, .24f, .14f, .24f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float u = x + s * 1.91f;
                Box(Yellow, u, 1.09f, .55f, .103f, 2.18f, .103f);
                Box(Graphite, u, 1.16f, 1.77f, .02f, .02f, 2.37f);
                foreach (float y in new[] { .16f, 2.12f })
                {
                    Box(Yellow, u, y, 1.78f, .086f, .082f, 2.4f);
                    Box(Yellow, x, y, 2.98f, 3.82f, .082f, .086f);
                }
                for (int j = 0; j < 23; j++)
                    Box(Graphite, u, 1.13f, .66f + j * .1f, .016f, 1.95f, .012f);
            }
            for (int i = 0; i < 37; i++) Box(Graphite, x - 1.8f + i * .1f, 1.14f, 2.98f, .013f, 1.95f, .018f);
            for (int i = 0; i < 13; i++)
            {
                float y = .24f + i * .148f;
                Box(Graphite, x, y, 2.98f, 3.82f, .014f, .016f);
                Box(Graphite, x - 1.91f, y, 1.78f, .016f, .014f, 2.4f);
                Box(Graphite, x + 1.91f, y, 1.78f, .016f, .014f, 2.4f);
            }
            Box(Yellow, x - 1.23f, 1.44f, 2.94f, .96f, .36f, .035f);
            Label("CELL 02", Rubber, x - 1.23f, 1.44f, 2.91f, .134f);
        }
    }
}
