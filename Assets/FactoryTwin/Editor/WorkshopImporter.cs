using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.AssetImporters;
using static FactoryTwin.Finish;
using Object = UnityEngine.Object;

namespace FactoryTwin.Editor
{
    // Importing one small source file builds static meshes without committing generated binary geometry.
    [ScriptedImporter(8, "workshop")]
    public sealed class WorkshopImporter : ScriptedImporter
    {
        const string LitPath = "Packages/com.unity.render-pipelines.universal/Shaders/Lit.shader";
        const string GlassPath = "Assets/FactoryTwin/Presentation/GuardGlass.shader";

        // Unity must import both shaders before this asset, even with an empty Library.
        static string[] GatherDependenciesFromSourceFile(string path) => new[] { LitPath, GlassPath };

        [Serializable]
        sealed class Palette
        {
            public string floor, enclosure, guide, safety, brand, hardware;
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var lit = AssetDatabase.LoadAssetAtPath<Shader>(LitPath);
            var glassShader = AssetDatabase.LoadAssetAtPath<Shader>(GlassPath);
            if (!lit || !glassShader)
            {
                ctx.LogImportError("Missing workshop shader: " + (!lit ? LitPath : GlassPath));
                return;
            }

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
            var floor = Store(Fabrication.ConcreteTexture(), "Ground aggregate");
            var grooves = Store(Fabrication.RibTexture(), "Louvres");
            kit.environment = Store(Fabrication.Softbox(), "High bay reflection");
            void Coat(Finish id, string hex, float metal = 0f, float polish = .36f, float glow = 0f,
                Texture texture = null)
            {
                var paint = Store(new Material(lit), id.ToString());
                if (!ColorUtility.TryParseHtmlString("#" + hex, out Color tint))
                    throw new InvalidDataException("Bad workshop colour " + hex);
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
                kit.finishes[(int)id] = paint;
            }

            Coat(Concrete, palette.floor, .05f, .38f, 0, floor);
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
            Coat(Crate, "CB9B63", 0, .21f, 0, Store(Fabrication.Kraft(), "Kraft liner"));
            Coat(Waybill, "FAFAF7", 0, .28f, 0, Store(Fabrication.Slip(), "Freight slip"));
            Coat(Blue, "316698", .09f);
            Coat(Pine, "DBB57E", .02f, .29f);
            Coat(Teal, "21C9C6", .15f, .42f, .3f);
            Coat(Red, "F43822", .1f, .38f, 1.3f);
            Coat(Green, "2AE99F", .05f, .4f, 1.25f);
            Coat(Amber, "FFAA26", .02f, .36f, 1.15f);
            Coat(Finish.Screen, "08262E", .14f, .63f, .13f);
            Coat(Lamp, "E2F6FF", 0, .28f, 4f);
            Coat(Sky, "B3D4ED", .08f, .5f, 1.85f);
            var glass = Store(new Material(glassShader), "Glass");
            glass.SetTexture("_Hall", kit.environment);
            kit.finishes[(int)Glass] = glass;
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
