using System;
using System.Collections.Generic;
using FactoryTwin.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FactoryTwin
{
    public sealed partial class FactoryHud : IDisposable
    {
        readonly FactoryApp app;
        readonly RectTransform canvas;
        readonly TMP_FontAsset regular, bold, display;
        readonly Sprite fade;
        readonly List<Action> updates = new List<Action>();
        readonly RectTransform[] labels = new RectTransform[8];
        RectTransform root;
        float w, h;
        int width, height;
        bool names;
        bool detailOnRight;
        readonly Color ink = Hex(0x0B161F), panel = Hex(0x10212D, .966f), rail = Hex(0x1C303D);
        readonly Color edge = Hex(0x34505F), bright = Hex(0xF3F7F8), grey = Hex(0xADC3CE), dim = Hex(0x84A3B5);
        readonly Color aqua = Hex(0x54E0CE), orange = Hex(0xFFBC59), red = Hex(0xFF8166);
        readonly string[] devices = { "키트 공급", "조립 로봇", "자동 체결", "비전 검사", "자동 포장", "출하 대기", "운반차 01", "운반차 02" };
        readonly string[] states = { "대기", "이동", "작업", "정체", "고장", "정비", "오프라인", "충전" };
        readonly string[] views = { "전체", "자유", "현장", "추적", "관제실" };
        readonly string[] modes = { "실시간 관제", "커리어", "샌드박스" };
        Plant Live => app.Visible;
        static Color Hex(int n, float a = 1) => new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, (byte)(a * 255));

        public FactoryHud(FactoryApp controller)
        {
            app = controller;
            var go = new GameObject("Operator • UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = (RectTransform)go.transform;
            canvas.SetParent(app.transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = go.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1600, 900);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            regular = Font("Malgun Gothic", "Regular", 54);
            bold = Font("Malgun Gothic", "Bold", 62);
            display = Font("Bahnschrift", "Bold", 92);
            var tex = new Texture2D(256, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 256; i++)
            {
                var color = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(53, 255, i)));
                tex.SetPixel(i, 0, color);
                tex.SetPixel(i, 1, color);
            }
            tex.Apply(false, true);
            fade = Sprite.Create(tex, new Rect(0, 0, 256, 2), Vector2.zero, 100, 0, SpriteMeshType.FullRect);
        }

        static TMP_FontAsset Font(string family, string style, int size)
        {
            var font = TMP_FontAsset.CreateFontAsset(family, style, size);
            if (!font) font = TMP_FontAsset.CreateFontAsset("Arial Unicode MS", "Regular", size);
            if (!font) font = TMP_Settings.defaultFontAsset;
            return font;
        }

        public void Dispose()
        {
            foreach (var font in new[] { regular, bold, display })
            {
                if (!font || font == TMP_Settings.defaultFontAsset) continue;
                foreach (var tex in font.atlasTextures) if (tex) Object.Destroy(tex);
                Object.Destroy(font.material);
                Object.Destroy(font);
            }
            if (fade) { Object.Destroy(fade.texture); Object.Destroy(fade); }
        }

        RectTransform RectAt(Transform parent, string name, float x, float y, float width, float height)
        {
            var t = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            t.SetParent(parent, false);
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(0, 1);
            t.anchoredPosition = new Vector2(x, -y);
            t.sizeDelta = new Vector2(width, height);
            return t;
        }

        Image Block(Transform parent, Color color, float x, float y, float width, float height, bool hit = false)
        {
            var image = RectAt(parent, "Surface", x, y, width, height).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = hit;
            return image;
        }

        RectTransform Surface(Transform parent, float x, float y, float width, float height)
        {
            var surface = Block(parent, panel, x, y, width, height, true);
            Block(surface.transform, edge, 0, 0, width, 1);
            return surface.rectTransform;
        }

        TextMeshProUGUI Text(Transform parent, string value, float x, float y, float width, float height,
            float size, Color color, int face = 0, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var t = RectAt(parent, value.Length == 0 ? "Value" : value, x, y, width, height);
            var label = t.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = face == 0 ? regular : face == 1 ? bold : display;
            label.fontSize = size;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        TextMeshProUGUI Value(Transform parent, Func<string> get, float x, float y, float width, float height,
            float size, Color color, int face = 0, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var label = Text(parent, "", x, y, width, height, size, color, face, align);
            updates.Add(() => label.text = get());
            return label;
        }

        Button Button(Transform parent, string name, float x, float y, float width, float height,
            Action action, bool accent = false, float size = 17, bool inactive = false)
        {
            var bg = Block(parent, Color.white, x, y, width, height, true);
            bg.name = name;
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = accent ? aqua : rail;
            colors.highlightedColor = accent ? Hex(0x8AF6E6) : Hex(0x335566);
            colors.pressedColor = accent ? Hex(0x28BBA7) : edge;
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = Hex(0x1A2A33);
            colors.fadeDuration = .08f;
            btn.colors = colors;
            btn.interactable = !inactive;
            btn.onClick.AddListener(() => { app.Audio.Click(); action(); });
            Text(bg.transform, name, 4, -1, width - 8, height, size, inactive ? dim : accent ? ink : bright, 1, TextAlignmentOptions.Midline);
            return btn;
        }

        void Active(Button button, Func<bool> active)
        {
            var bar = Block(button.transform, aqua, 0, button.GetComponent<RectTransform>().sizeDelta.y - 3,
                button.GetComponent<RectTransform>().sizeDelta.x, 3);
            var t = button.GetComponentInChildren<TextMeshProUGUI>();
            updates.Add(() =>
            {
                bool on = active();
                bar.enabled = on;
                t.color = on ? aqua : grey;
            });
        }

        void Meter(Transform parent, float x, float y, float width, Func<float> value, Color color, float height = 5)
        {
            var bg = Block(parent, edge, x, y, width, height);
            var fill = Block(bg.transform, color, 0, 0, width, height);
            updates.Add(() => fill.rectTransform.localScale = new Vector3(Mathf.Clamp01(value()), 1, 1));
        }

        void Logo(Transform parent, float x, float y, float size)
        {
            for (int i = 0; i < 3; i++)
            {
                var bar = Block(parent, i == 2 ? bright : aqua, x + size * (.26f + i * .305f), y, size * .202f, size);
                bar.rectTransform.localRotation = Quaternion.Euler(0, 0, -16);
            }
        }

        void Frame(Transform parent, string eyebrow, string title)
        {
            Text(parent, eyebrow, 32, 24, 530, 22, 16, aqua, 2).characterSpacing = 3;
            Text(parent, title, 30, 53, 580, 45, 32, bright, 1);
        }

        RectTransform Modal(float width, float height, string label, string title)
        {
            Block(root, Hex(0x020B13, .69f), 0, 0, w, h, true);
            var box = Surface(root, (w - width) / 2, (h - height) / 2, width, height);
            Block(box, aqua, 0, 0, 96, 4);
            Frame(box, label, title);
            Button(box, "닫기", width - 94, 24, 65, 39, app.Back, false, 15);
            return box;
        }

        static string Clock(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
        Color StateColor(Condition s)
        {
            if (s == Condition.Fault || s == Condition.Offline) return red;
            if (s == Condition.Blocked || s == Condition.Service) return orange;
            return s == Condition.Waiting ? grey : aqua;
        }

        public void Build()
        {
            updates.Clear();
            Array.Clear(labels, 0, labels.Length);
            if (root)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            width = Screen.width;
            height = Screen.height;
            float scale = Mathf.Max(.01f, Mathf.Min(width / 1600f, height / 900f));
            w = Mathf.Round(width / scale);
            h = Mathf.Round(height / scale);
            root = RectAt(canvas, app.Screen.ToString(), 0, 0, w, h);
            if (app.Hidden) return;
            switch (app.Screen)
            {
                case Page.Home: Title(); break;
                case Page.Contracts: Contracts(); break;
                case Page.Live: Dashboard(); break;
                case Page.Hold: Hold(); break;
                case Page.Summary: Summary(); break;
                case Page.Forecast: Forecast(); break;
                case Page.History: Playback(); break;
                case Page.Help: Help(); break;
                case Page.Products: Products(); break;
            }
            Refresh();
        }

        public void Refresh()
        {
            if (width != Screen.width || height != Screen.height) { Build(); return; }
            foreach (var fn in updates) fn();
        }

        void AudioButton(Transform parent, float x, float y, float width, float height)
        {
            var button = Button(parent, "효과음", x, y, width, height, () => { app.Audio.Cycle(); Refresh(); }, false, 16);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            updates.Add(() => text.text = app.Audio.Level == 0 ? "효과음 꺼짐" : $"효과음   {app.Audio.Level} / 3");
        }
    }
}
