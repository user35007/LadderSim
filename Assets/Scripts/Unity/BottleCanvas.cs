// BottleCanvas: bottling line scene (specs/bottle.md, BOT-MAIN 240x180).
// Main conveyor with live bottles, fill/cap stations, diverter, lower conveyor
// and the operator panel with the four amber quad displays.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression bodies).
using UnityEngine;
using LadderSim.Engine;
using LadderSim.Sim;

namespace LadderSim.Unity
{
    public class BottleCanvas
    {
        private const float ArtW = 240f;
        private const float ArtH = 180f;

        private Texture2D _static;
        private readonly SceneMap _m = new SceneMap();

        private static readonly Color32 Belt = new Color32(0x42, 0x84, 0x84, 0xFF);
        private static readonly Color32 BeltTrim = new Color32(0x31, 0x00, 0x31, 0xFF);
        private static readonly Color32 Roller = new Color32(0xFF, 0x63, 0x9C, 0xFF);
        private static readonly Color32 Empty = new Color32(0x63, 0xCE, 0xFF, 0xFF);
        private static readonly Color32 Empty2 = new Color32(0x9C, 0xFF, 0xFF, 0xFF);
        private static readonly Color32 Filled = new Color32(0xFF, 0x63, 0x63, 0xFF);
        private static readonly Color32 Capped = new Color32(0x31, 0x00, 0x63, 0xFF);
        private static readonly Color32 Cap = new Color32(0x00, 0x9C, 0x9C, 0xFF);
        private static readonly Color32 Crack = new Color32(0xFF, 0x00, 0x00, 0xFF);
        private static readonly Color32 Magenta = new Color32(0xCE, 0x00, 0xFF, 0xFF);
        private static readonly Color32 Lime = new Color32(0xCE, 0xFF, 0x31, 0xFF);
        private static readonly Color32 PanelGray = new Color32(0xDE, 0xDE, 0xDE, 0xFF);
        private static readonly Color32 Navy = new Color32(0x00, 0x31, 0x63, 0xFF);

        private void EnsureStatic()
        {
            if (_static != null) return;
            _static = new Texture2D((int)ArtW, (int)ArtH, TextureFormat.ARGB32, false);
            Color32[] px = new Color32[(int)ArtW * (int)ArtH];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;

            // main conveyor band + trims
            RectF(px, 0, 101, 240, 8, Belt);
            RectF(px, 0, 100, 240, 1, BeltTrim);
            RectF(px, 0, 109, 240, 1, BeltTrim);
            // rollers: pink crescents at 25px pitch
            for (int x = 6; x < 240; x += 25)
            {
                for (int y = 102; y < 108; y++)
                    for (int i = x; i < x + 10; i++)
                    {
                        int dx = i - (x + 5), dy = y - 105;
                        if (dx * dx + dy * dy <= 16 && dx * dx + dy * dy > 4) Set(px, i, y, Roller);
                    }
            }
            // lower conveyor
            RectF(px, 0, 138, 240, 8, Belt);
            RectF(px, 0, 137, 240, 1, BeltTrim);
            RectF(px, 0, 146, 240, 1, BeltTrim);
            // fill station: magazine + chambers
            RectF(px, 60, 64, 8, 7, Magenta);
            RectF(px, 62, 71, 4, 24, new Color32(0x00, 0x00, 0xFF, 0xFF));
            RectF(px, 70, 66, 18, 8, Filled);
            RectF(px, 70, 76, 18, 8, new Color32(0x31, 0x00, 0x31, 0xFF));
            RectF(px, 88, 64, 4, 22, Magenta);
            // capping station
            RectF(px, 122, 54, 6, 7, Magenta);
            RectF(px, 124, 61, 4, 12, new Color32(0x00, 0x00, 0xFF, 0xFF));
            RectF(px, 130, 54, 6, 24, Color.black);
            // sensor heads (lime exists, magenta large/broken)
            RectF(px, 48, 92, 7, 8, Lime);
            RectF(px, 76, 92, 12, 8, Magenta);
            RectF(px, 104, 92, 14, 8, Magenta);
            // operator panel
            RectF(px, 0, 155, 240, 22, PanelGray);
            RectF(px, 0, 154, 240, 1, new Color32(0xAD, 0xAD, 0x9C, 0xFF));
            RectF(px, 135, 158, 25, 8, SceneKit.LedBg);
            RectF(px, 135, 168, 25, 8, SceneKit.LedBg);
            RectF(px, 180, 158, 25, 8, SceneKit.LedBg);
            RectF(px, 180, 168, 25, 8, SceneKit.LedBg);
            RectF(px, 95, 158, 24, 18, Color.white);
            RectF(px, 31, 158, 12, 12, Color.black);

            _static.SetPixels32(px);
            _static.Apply();
            _static.filterMode = FilterMode.Point;
        }

        private static void RectF(Color32[] px, int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(px, i, j, c);
        }

        private static void Set(Color32[] px, int x, int y, Color32 c)
        {
            if (x < 0 || x >= 240 || y < 0 || y >= 180) return;
            px[y * 240 + x] = c;
        }

        public void Draw(Rect view, PlcController ctrl)
        {
            EnsureStatic();
            _m.Fit(view, ArtW, ArtH);
            LpSkin.Fill(view, Color.white);
            GUI.DrawTexture(_m.R(0, 0, ArtW, ArtH), _static, ScaleMode.StretchToFill, false);

            GUI.Label(_m.R(8, 40, 90, 12), "Bottling Simulation", LpUi.Art8WhiteShadow);

            if (ctrl != null && ctrl.Bottle != null)
            {
                foreach (Bottle b in ctrl.Bottle.Bottles) DrawBottle(b);
                foreach (Bottle b in ctrl.Bottle.Lower)
                {
                    float x = (float)b.LowX * 239f;
                    DrawBottleAt(x, 128f, b);
                }
            }
            DrawStationBits(ctrl);
            DrawPanel(ctrl);
            DrawButtons(view, ctrl);
        }

        private void DrawBottle(Bottle b)
        {
            float x = (float)b.X * 239f;
            DrawBottleAt(x, 91f, b);
        }

        private void DrawBottleAt(float x, float y, Bottle b)
        {
            float w = b.Size == 1 ? 9f : 7f;
            float h = b.Size == 1 ? 10f : 9f;
            Color32 body = b.Capped ? Capped : (b.Filled ? Filled : Empty);
            _m.Fill(x, y, w, h, body);
            _m.Fill(x + w * 0.3f, y - 2, w * 0.4f, 2, body);
            if (b.Capped) _m.Fill(x + w * 0.3f, y - 3, w * 0.4f, 1, Cap);
            if (b.Broken)
            {
                _m.Fill(x + w * 0.4f, y + 1, 1, 2, Crack);
                _m.Fill(x + w * 0.55f, y + 3, 1, 2, Crack);
                _m.Fill(x + w * 0.4f, y + 5, 1, 2, Crack);
            }
        }

        private void DrawStationBits(PlcController ctrl)
        {
            if (ctrl == null) return;
            // fill tube extended
            if (ctrl.GetBit("O:2/6")) _m.Fill(70, 74, 18, 2, new Color32(0xFF, 0xFF, 0x00, 0xFF));
            // cap ram down
            if (ctrl.GetBit("O:2/9")) _m.Fill(130, 78, 6, 6, Color.black);
            // pusher extended
            if (ctrl.GetBit("O:2/5")) _m.Fill(214, 96, 10, 6, new Color32(0xFF, 0xFF, 0x00, 0xFF));
        }

        private void DrawPanel(PlcController ctrl)
        {
            if (ctrl == null || ctrl.Bottle == null) return;
            BottleSim s = ctrl.Bottle;
            SceneKit.QuadDisplay(_m.R(135, 158, 25, 8), (ushort)(s.CountSmall % 10000), SceneKit.LedBg, SceneKit.Seg);
            SceneKit.QuadDisplay(_m.R(135, 168, 25, 8), (ushort)(s.CountLarge % 10000), SceneKit.LedBg, SceneKit.Seg);
            SceneKit.QuadDisplay(_m.R(180, 158, 25, 8), (ushort)(s.CountScrap % 10000), SceneKit.LedBg, SceneKit.Seg);
            SceneKit.QuadDisplay(_m.R(180, 168, 25, 8), (ushort)(s.CountBoxes % 10000), SceneKit.LedBg, SceneKit.Seg);
            GUI.Label(_m.R(161, 158, 30, 8), "Small", LpUi.Art7);
            GUI.Label(_m.R(161, 168, 30, 8), "Large", LpUi.Art7);
            GUI.Label(_m.R(206, 158, 30, 8), "Scrap", LpUi.Art7);
            GUI.Label(_m.R(206, 168, 30, 8), "Boxes", LpUi.Art7);
        }

        private void DrawButtons(Rect view, PlcController ctrl)
        {
            if (ctrl == null || Event.current.type != EventType.MouseDown) return;
            float ax, ay;
            if (!_m.Hit(view, Event.current.mousePosition, out ax, out ay)) return;
            if (ax >= 31 && ax <= 43 && ay >= 158 && ay <= 170) ctrl.PressInput("I:1/0");
            else if (ax >= 47 && ax <= 55 && ay >= 158 && ay <= 170) ctrl.PressNCInput("I:1/1");
        }
    }
}
