using FactoryTwin.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace FactoryTwin
{
    public sealed class ControlDesk
    {
        readonly TextMeshPro[] values = new TextMeshPro[3], status = new TextMeshPro[3];
        readonly Color aqua = new Color32(89, 247, 213, 255), amber = new Color32(255, 182, 73, 255);
        int lastTick = -1;
        bool fault;

        public ControlDesk(Transform parent)
        {
            string[] titles = { "LOGISTICS    /    AGV", "LINE A    /    OUTPUT", "QUALITY    /    QA" };
            for (int i = 0; i < 3; i++)
            {
                var x = (i - 1) * 1.59f;
                Readout(parent, x, 2.532f, 26).text = titles[i];
                values[i] = Readout(parent, x, 2.355f, 52);
                status[i] = Readout(parent, x, 2.156f, 28);
            }
        }

        TextMeshPro Readout(Transform parent, float x, float y, float size)
        {
            var label = new GameObject("Control desk • metric", typeof(RectTransform)).AddComponent<TextMeshPro>();
            var t = label.rectTransform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, 9.938f);
            t.localRotation = Quaternion.Euler(0, 180, 0);
            t.localScale = Vector3.one * .032f;
            t.sizeDelta = new Vector2(42, 6);
            label.font = TMP_Settings.defaultFontAsset;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Midline;
            label.fontSize = size;
            label.color = size > 40 ? Color.white : aqua;
            label.renderer.shadowCastingMode = ShadowCastingMode.Off;
            return label;
        }

        public void Show(Plant plant)
        {
            bool alert = plant.CellFault || plant.CartFault;
            if (plant.Tick == lastTick && alert == fault) return;
            lastTick = plant.Tick;
            fault = alert;
            values[0].text = $"{plant.Kits}  KITS";
            values[1].text = $"{plant.Delivered:0000}  PCS";
            values[2].text = plant.Good + plant.Scrap == 0 ? "--" : $"{plant.Quality}%";
            status[0].text = plant.CartFault ? "AGV 02 OFFLINE" : $"QUEUE  {plant.Packed} / {Plant.OutputCapacity}";
            status[1].text = plant.CellFault ? "DRIVER STOP" : $"OEE   {plant.Oee * 100:0.0}%";
            status[2].text = $"REJECTED   {plant.Scrap}";
            status[0].color = plant.CartFault ? amber : aqua;
            status[1].color = plant.CellFault ? amber : aqua;
        }
    }
}
