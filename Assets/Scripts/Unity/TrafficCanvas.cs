// TrafficCanvas: isometric intersection scene (specs/traffic.md, 240x180 space).
// Static ground (grass speckle, roads, sidewalks, island, column) is baked once
// into a texture; lamps, signs, cars and labels are live overlays.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression bodies).
using UnityEngine;
using LadderSim.Engine;
using LadderSim.Sim;

namespace LadderSim.Unity
{
    public class TrafficCanvas
    {
        private const float ArtW = 240f;
        private const float ArtH = 180f;

        private Texture2D _ground;
        private readonly SceneMap _m = new SceneMap();

        private static readonly Color32 Yellow = new Color32(0xFF, 0xCC, 0x33, 0xFF);
        private static readonly Color32 LampOutline = new Color32(0x66, 0x66, 0xFF, 0xFF);
        private static readonly Color32 LitRed = new Color32(0x99, 0x00, 0x00, 0xFF);
        private static readonly Color32 LitAmber = new Color32(0xFF, 0xFF, 0x66, 0xFF);
        private static readonly Color32 LitGreen = new Color32(0x01, 0xAD, 0x00, 0xFF);
        private static readonly Color32 Unlit = new Color32(0x00, 0x00, 0x00, 0xFF);
        private static readonly Color32 SignGray = new Color32(0x55, 0x55, 0x55, 0xFF);
        private static readonly Color32 WalkInk = new Color32(0xCC, 0xFF, 0x00, 0xFF);
        private static readonly Color32 DontInk = new Color32(0xFF, 0x33, 0x00, 0xFF);
        private static readonly Color32 BtnRed = new Color32(0xCC, 0x00, 0x00, 0xFF);
        private static readonly Color32 CarBlue = new Color32(0x33, 0x00, 0xCC, 0xFF);
        private static readonly Color32 CarHi = new Color32(0x66, 0x66, 0xFF, 0xFF);
        private static readonly Color32 CarTrim = new Color32(0x80, 0x00, 0x00, 0xFF);

        private void EnsureGround()
        {
            if (_ground != null) return;
            _ground = new Texture2D((int)ArtW, (int)ArtH, TextureFormat.ARGB32, false);
            Color32[] px = new Color32[(int)ArtW * (int)ArtH];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;

            Color32[] grass = Pixels(SceneKit.GrassSpeckle());

            // north grass band
            for (int y = 15; y <= 56; y++)
                for (int x = 18; x <= 216; x++)
                {
                    // inside triangle between the two diagonals
                    float t = (y - 15) / 41f;
                    float lx = 29f + (96f - 29f) * t;
                    float rx = 216f + (140f - 216f) * t;
                    if (x >= lx && x <= rx) px[y * 240 + x] = grass[y * 240 + x];
                }
            // west triangle = points left of line (0,69)-(70,150)
            for (int y = 69; y <= 150; y++)
                for (int x = 0; x <= 70; x++)
                {
                    float lineX = 70f * (y - 69f) / 81f;
                    if (x <= lineX) px[y * 240 + x] = grass[y * 240 + x];
                }
            for (int y = 69; y <= 150; y++)
                for (int x = 169; x <= 239; x++)
                {
                    float lineX = 239f - 70f * (y - 69f) / 81f;
                    if (x >= lineX) px[y * 240 + x] = grass[y * 240 + x];
                }
            // sidewalk bands (gray) along the diagonals
            for (int y = 15; y <= 60; y++)
                for (int x = 18; x <= 216; x++)
                {
                    float t = (y - 15) / 41f;
                    float lx = 29f + (96f - 29f) * t;
                    float rx = 216f + (140f - 216f) * t;
                    if (x >= lx - 7 && x < lx) px[y * 240 + x] = new Color32(0xC0, 0xC0, 0xC0, 0xFF);
                    if (x > rx && x <= rx + 7) px[y * 240 + x] = new Color32(0xC0, 0xC0, 0xC0, 0xFF);
                }
            // south island: gray rim diamond + speckle interior
            for (int y = 140; y <= 179; y++)
                for (int x = 40; x <= 196; x++)
                {
                    float cx = 117f;
                    float halfW = (y - 147f) * 1.9f;
                    if (y >= 147 && halfW >= 0 && x >= cx - halfW && x <= cx + halfW)
                    {
                        float inner = halfW - 8f;
                        if (inner > 0 && x >= cx - inner && x <= cx + inner) px[y * 240 + x] = grass[y * 240 + x];
                        else px[y * 240 + x] = new Color32(0xC0, 0xC0, 0xC0, 0xFF);
                    }
                }
            // dashed guide lines
            for (int i = 0; i < 40; i++)
            {
                int x = 42 + i * 4; if (x > 200) break;
                if ((i & 3) != 0) continue;
                Set(px, x, 125 + (x - 60) / 6, new Color32(0xCB, 0xCB, 0xCB, 0xFF));
                Set(px, 240 - x, 125 + (x - 60) / 6, new Color32(0xCB, 0xCB, 0xCB, 0xFF));
            }
            // inset info panel top-left
            RectF(px, 7, 31, 30, 19, new Color32(0xC0, 0xC0, 0xC0, 0xFF));
            RectF(px, 7, 50, 31, 1, Color.black);
            RectF(px, 37, 31, 1, 20, Color.black);
            RectF(px, 17, 34, 10, 10, new Color32(0x99, 0x00, 0x00, 0xFF));
            RectF(px, 22, 34, 2, 10, Yellow);
            // column: top face + two faces + lamp outlines
            PolyTop(px, 117, 29, 98, 40, 135, 40, 117, 51, Yellow);
            PolyQuad(px, 98, 40, 117, 51, 117, 107, 98, 99, Yellow);
            PolyQuad(px, 117, 51, 135, 40, 135, 101, 117, 107, Yellow);
            LampBox(px, 101, 52, 11, 9);
            LampBox(px, 101, 72, 11, 7);
            LampBox(px, 101, 90, 11, 8);
            LampBox(px, 121, 47, 12, 11);
            LampBox(px, 120, 66, 14, 10);
            LampBox(px, 120, 85, 14, 11);

            _ground.SetPixels32(px);
            _ground.Apply();
            _ground.filterMode = FilterMode.Point;
        }

        private Color32[] Pixels(Texture2D t)
        {
            return t.GetPixels32();
        }

        private static void Set(Color32[] px, int x, int y, Color32 c)
        {
            if (x < 0 || x >= 240 || y < 0 || y >= 180) return;
            px[y * 240 + x] = c;
        }

        private static void RectF(Color32[] px, int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(px, i, j, c);
        }

        private static void LampBox(Color32[] px, int x, int y, int w, int h)
        {
            RectF(px, x - 1, y - 1, w + 2, h + 2, LampOutline);
            RectF(px, x, y, w, h, Unlit);
        }

        private static void PolyQuad(Color32[] px, int x0, int y0, int x1, int y1, int x2, int y2, int x3, int y3, Color32 c)
        {
            int ymin = Mathf.Min(y0, Mathf.Min(y1, Mathf.Min(y2, y3)));
            int ymax = Mathf.Max(y0, Mathf.Max(y1, Mathf.Max(y2, y3)));
            for (int y = ymin; y <= ymax; y++)
            {
                // horizontal span between the two edges (clamped, never MaxValue)
                float xa = EdgeY(x0, y0, x3, y3, y);
                float xb = EdgeY(x1, y1, x2, y2, y);
                float lo = Mathf.Min(xa, xb), hi = Mathf.Max(xa, xb);
                for (int x = Mathf.CeilToInt(lo); x <= hi; x++) Set(px, x, y, c);
            }
        }

        private static void PolyTop(Color32[] px, int ax, int ay, int bx, int by, int cx, int cy, int dx, int dy, Color32 c)
        {
            PolyQuad(px, bx, by, ax, ay, dx, dy, cx, cy, c);
        }

        private static float EdgeY(int x0, int y0, int x1, int y1, int y)
        {
            if (y1 == y0) return x0;
            // outside the edge's y-span, clamp to the nearest endpoint x
            // (never return an unbounded value: callers compare against it)
            if (y <= Mathf.Min(y0, y1)) return x0;
            if (y >= Mathf.Max(y0, y1)) return x1;
            float t = (y - (float)y0) / (y1 - y0);
            return x0 + (x1 - x0) * t;
        }

        public void Draw(Rect view, PlcController ctrl)
        {
            EnsureGround();
            _m.Fit(view, ArtW, ArtH);
            LpSkin.Fill(view, Color.white);
            GUI.DrawTexture(_m.R(0, 15, ArtW, ArtH - 15), _ground, ScaleMode.StretchToFill, false);

            if (ctrl.Traffic != null) DrawCars(ctrl.Traffic);
            DrawSigns(ctrl);
            DrawButtons(view, ctrl);
            DrawLamps(ctrl);
            DrawLabels();
        }

        private void DrawCars(TrafficSim sim)
        {
            for (int i = 0; i < 2; i++)
            {
                TrafficCar c = sim.Cars[i * 2];
                if (!c.Active) continue;
                float x, y;
                if (i == 0) { y = 170f - (float)c.Pos * 150f; x = 108f; }
                else { x = (float)c.Pos * 239f; y = 68f; }
                Car(x, y);
            }
            // second car per lane, offset
            for (int i = 0; i < 2; i++)
            {
                TrafficCar c = sim.Cars[i * 2 + 1];
                if (!c.Active) continue;
                float x, y;
                if (i == 0) { y = 170f - (float)c.Pos * 150f; x = 122f; }
                else { x = (float)c.Pos * 239f - 30f; y = 84f; }
                Car(x, y);
            }
        }

        private void Car(float x, float y)
        {
            _m.Fill(x, y, 16, 6, CarBlue);
            _m.Fill(x + 2, y + 1, 4, 2, CarHi);
            _m.Fill(x, y + 6, 16, 4, Color.white);
            _m.Fill(x, y + 10, 16, 3, CarTrim);
        }

        private void DrawSigns(PlcController ctrl)
        {
            bool westWalk = ctrl != null && ctrl.GetBit("O:2/3");
            bool eastWalk = ctrl != null && ctrl.GetBit("O:2/7");
            _m.Fill(44, 88, 16, 13, SignGray);
            _m.Fill(52, 101, 2, 11, Color.black);
            GUI.Label(_m.R(45, 91, 16, 8), westWalk ? "WALK" : "DON'T", LpUi.Art7White);
            _m.Fill(136, 33, 14, 22, SignGray);
            _m.Fill(144, 55, 2, 13, Color.black);
            GUI.Label(_m.R(136, 40, 14, 8), eastWalk ? "WALK" : "DON'T", LpUi.Art7White);
        }

        private void DrawButtons(Rect view, PlcController ctrl)
        {
            Disc(94, 158, 4, BtnRed);
            Disc(141, 158, 4, BtnRed);
            _m.Fill(88, 150, 2, 8, BtnRed);
            _m.Fill(146, 150, 2, 8, BtnRed);
            if (ctrl == null || Event.current.type != EventType.MouseDown) return;
            float ax, ay;
            if (!_m.Hit(view, Event.current.mousePosition, out ax, out ay)) return;
            if (ax > 88 && ax < 100 && ay > 152 && ay < 164) ctrl.PressInput("I:1/00");
            else if (ax > 135 && ax < 147 && ay > 152 && ay < 164) ctrl.PressInput("I:1/01");
        }

        private void Disc(float x, float y, float r, Color c)
        {
            Texture2D t = LpSkin.Circle((int)(r * 2), c);
            GUI.DrawTexture(_m.R(x - r, y - r, r * 2, r * 2), t, ScaleMode.StretchToFill, false);
        }

        private void DrawLamps(PlcController ctrl)
        {
            if (ctrl == null) return;
            Lamp(ctrl, "O:2/0", 101, 52, 11, 9, LitRed);
            Lamp(ctrl, "O:2/1", 101, 72, 11, 7, LitAmber);
            Lamp(ctrl, "O:2/2", 101, 90, 11, 8, LitGreen);
            Lamp(ctrl, "O:2/4", 121, 47, 12, 11, LitRed);
            Lamp(ctrl, "O:2/5", 120, 66, 14, 10, LitAmber);
            Lamp(ctrl, "O:2/6", 120, 85, 14, 11, LitGreen);
        }

        private void Lamp(PlcController ctrl, string addr, float x, float y, float w, float h, Color lit)
        {
            bool on = ctrl.GetBit(addr);
            _m.Fill(x - 1, y - 1, w + 2, h + 2, LampOutline);
            _m.Fill(x, y, w, h, on ? lit : (Color)Unlit);
        }

        private void DrawLabels()
        {
            GUI.Label(_m.R(78, 49, 40, 8), "O:2/00", LpUi.Art7White);
            GUI.Label(_m.R(78, 67, 40, 8), "O:2/01", LpUi.Art7White);
            GUI.Label(_m.R(78, 86, 40, 8), "O:2/02", LpUi.Art7White);
            GUI.Label(_m.R(139, 54, 40, 8), "O:2/04", LpUi.Art7White);
            GUI.Label(_m.R(139, 73, 40, 8), "O:2/05", LpUi.Art7White);
            GUI.Label(_m.R(139, 90, 40, 8), "O:2/06", LpUi.Art7White);
            GUI.Label(_m.R(70, 158, 30, 8), "I:1/00", LpUi.Art7White);
            GUI.Label(_m.R(132, 158, 30, 8), "I:1/01", LpUi.Art7White);
            GUI.Label(_m.R(36, 158, 30, 8), "I:1/02", LpUi.Art7White);
            GUI.Label(_m.R(178, 158, 30, 8), "I:1/03", LpUi.Art7White);
            GUI.Label(_m.R(128, 16, 90, 9), "Traffic Light Simulation", LpUi.Art8WhiteShadow);
        }
    }
}
