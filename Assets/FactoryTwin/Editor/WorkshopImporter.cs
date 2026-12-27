using System;
using System.IO;
using UnityEngine;
using UnityEditor.AssetImporters;
using UnityEngine.Rendering;
using static FactoryTwin.Finish;
using Object = UnityEngine.Object;

namespace FactoryTwin.Editor
{
    // Importing one small source file builds static meshes without committing generated binary geometry.
    [ScriptedImporter(3, "workshop")]
    public sealed class WorkshopImporter : ScriptedImporter
    {
        [Serializable]
        sealed class Palette
        {
            public string floor, enclosure, guide, safety, brand, hardware;
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var palette = JsonUtility.FromJson<Palette>(File.ReadAllText(ctx.assetPath));
            var root = new GameObject("A01 • Air assembly");
            var kit = root.AddComponent<FactoryKit>();
            ctx.AddObjectToAsset("Workshop", root);

            T Store<T>(T asset, string name) where T : Object
            {
                asset.name = name;
                ctx.AddObjectToAsset(name, asset);
                return asset;
            }

            kit.shapes = new[]
            {
                Store(Fabrication.Block(0), "Flat"), Store(Fabrication.Block(0.046f), "Chamfer"),
                Store(Fabrication.Turn(32), "Turned"), Store(Fabrication.Turn(10), "Rod"),
                Store(Fabrication.Ball(), "Bearing")
            };
            kit.finishes = new Material[Enum.GetValues(typeof(Finish)).Length];
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var floor = Store(Fabrication.ConcreteTexture(), "Ground aggregate");
            var grooves = Store(Fabrication.RibTexture(), "Louvres");
            kit.environment = Store(Fabrication.Softbox(), "High bay reflection");
            void Coat(Finish id, string hex, float metal = 0f, float polish = .36f, float glow = 0f,
                Texture texture = null, float opacity = 1f)
            {
                var paint = Store(new Material(lit), id.ToString());
                if (!ColorUtility.TryParseHtmlString("#" + hex, out Color tint))
                    throw new InvalidDataException("Bad workshop colour " + hex);
                tint.a = opacity;
                paint.SetColor("_BaseColor", tint);
                paint.SetFloat("_Metallic", metal);
                paint.SetFloat("_Smoothness", polish);
                paint.enableInstancing = true;
                if (texture) paint.SetTexture("_BaseMap", texture);
                if (glow > 0)
                {
                    paint.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
                    paint.EnableKeyword("_EMISSION");
                    paint.SetColor("_EmissionColor", tint.linear * glow);
                }
                if (opacity < 1f)
                {
                    paint.SetFloat("_Surface", 1f);
                    paint.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    paint.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    paint.SetFloat("_SrcBlendAlpha", 1f);
                    paint.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                    paint.SetFloat("_ZWrite", 0);
                    paint.SetOverrideTag("RenderType", "Transparent");
                    paint.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    paint.renderQueue = (int)RenderQueue.Transparent;
                    paint.SetShaderPassEnabled("ShadowCaster", false);
                }
                kit.finishes[(int)id] = paint;
            }

            Coat(Concrete, palette.floor, .05f, .31f, 0, floor);
            Coat(Enamel, palette.enclosure, .12f, .46f);
            Coat(Alloy, "BBC7CE", .7f, .5f);
            Coat(Steel, "647585", .68f, .48f);
            Coat(Graphite, palette.hardware, .26f, .42f);
            Coat(Rubber, "182129", .01f, .24f);
            Coat(Yellow, palette.safety, .12f, .39f);
            Coat(Orange, "ED6525", .1f);
            Coat(Petrol, palette.brand, .18f);
            Coat(White, "EFF3F0", .07f);
            Coat(Stripe, palette.guide, 0, .28f);
            Coat(Crate, "B88955", 0, .19f);
            Coat(Blue, "316698", .09f);
            Coat(Pine, "D9AE76", .02f, .21f);
            Coat(Teal, "21C9C6", .15f, .42f, .3f);
            Coat(Red, "F43822", .1f, .38f, 1.3f);
            Coat(Green, "2AE99F", .05f, .4f, 1.25f);
            Coat(Amber, "FFAA26", .02f, .36f, 1.15f);
            Coat(Finish.Screen, "08262E", .14f, .63f, .13f);
            Coat(Lamp, "E2F6FF", 0, .28f, 4f);
            Coat(Sky, "B3D4ED", .08f, .5f, 1.85f);
            Coat(Glass, "6194A4", .3f, .86f, 0, null, .18f);
            Coat(Panel, "B3BEC4", .16f, .4f, 0, grooves);
            Coat(Tread, "48515A", .2f, .22f, 0, grooves);
            Coat(DarkGlass, "213B49", .39f, .77f);
            Coat(Charcoal, "394C58", .12f, .29f);
            var hall = new Workshop(kit, ctx);
            hall.Build();
            ctx.SetMainObject(root);
        }
    }
}
