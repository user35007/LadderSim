// BatchCanvas: batch mixing scene (specs/batch.md, 240x180 window space).
// Cream dot-field scene with purple MDI sidebars, supply pipes, pumps, tank,
// heater, mixer, drain run and the Batch Mix Simulator control panel.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression bodies).
using UnityEngine;
using LadderSim.Engine;

namespace LadderSim.Unity
{
    public class BatchCanvas
    {
        private const float ArtW = 240f;
        private const float ArtH = 180f;

        private Texture2D _static;
        private readonly SceneMap _m = new SceneMap();

        private static readonly Color32 Cream = new Color32(0xFF, 0xFF, 0xF7, 0xFF);
        private static readonly Color32 Dot = new Color32(0xEF, 0xD6, 0xC6, 0xFF);
        private static readonly Color32 Purple = new Color32(0x42, 0x00, 0x42, 0xFF);
        private static readonly Color32 Pipe = new Color32(0x00, 0x00, 0x00, 0xFF);
        private static readonly Color32 PipeEdge = new Color32(0x00, 0x9C, 0x00, 0xFF);
        private static readonly Color32 Periwinkle = new Color32(0x63, 0x63, 0xFF, 0xFF);
        private static readonly Color32 HeaterRed = new Color32(0x9C, 0x00, 0x00, 0xFF);
        private static readonly Color32 Steel = new Color32(0x52, 0x52, 0x52, 0xFF);
        private static readonly Color32 CyanCap = new Color32(0x7F, 0xFF, 0xFF, 0xFF);

        private void EnsureStatic()
        {
            if (_static != null) return;
            _static = new Texture2D((int)ArtW, (int)ArtH, TextureFormat.ARGB32, false);
            Color32[] px = new Color32[(int)ArtW * (int)ArtH];
            for (int i = 0; i < px.Length; i++) px[i] = Cream;
            // tan dot grid
            for (int y = 40; y < 168; y += 8)
                for (int x = 22 + (y / 8 % 2) * 4; x < 214; x += 8)
                    RectF(px, x, y, 2, 2, Dot);
            // MDI sidebars + scrollbar
            RectF(px, 0, 40, 22, 128, Purple);
            RectF(px, 214, 40, 14, 128, Purple);
            RectF(px, 228, 40, 12, 128, Color.white);
            for (int y = 40; y < 168; y += 4) RectF(px, 228, y, 6, 2, SceneKit.StripGray);
            // supply pipes P1 / P2
            RectF(px, 22, 53, 73, 4, Pipe);
            RectF(px, 22, 52, 73, 1, PipeEdge);
            RectF(px, 22, 57, 73, 1, PipeEdge);
            RectF(px, 93, 57, 4, 93, Pipe);
            RectF(px, 92, 57, 1, 93, PipeEdge);
            RectF(px, 97, 57, 1, 93, PipeEdge);
            RectF(px, 22, 68, 66, 4, Pipe);
            RectF(px, 22, 67, 66, 1, PipeEdge);
            RectF(px, 22, 72, 66, 1, PipeEdge);
            RectF(px, 86, 72, 4, 78, Pipe);
            RectF(px, 85, 72, 1, 78, PipeEdge);
            RectF(px, 90, 72, 1, 78, PipeEdge);
            // valves V1/V2
            RectF(px, 40, 50, 3, 4, SceneKit.StripGray);
            RectF(px, 38, 54, 8, 6, Steel);
            RectF(px, 40, 65, 3, 4, SceneKit.StripGray);
            RectF(px, 38, 69, 8, 6, Steel);
            // tank outline
            RectF(px, 83, 75, 89, 2, Periwinkle);
            RectF(px, 83, 150, 89, 2, Periwinkle);
            RectF(px, 83, 75, 2, 77, Periwinkle);
            RectF(px, 170, 75, 2, 77, Periwinkle);
            // heater + mixer shaft
            RectF(px, 124, 50, 12, 18, HeaterRed);
            RectF(px, 128, 68, 3, 75, Steel);
            // drain box + pipe + V3 + P3
            RectF(px, 104, 155, 20, 15, Color.black);
            RectF(px, 104, 155, 20, 3, HeaterRed);
            RectF(px, 104, 167, 20, 3, HeaterRed);
            RectF(px, 110, 170, 8, 6, Periwinkle);
            RectF(px, 140, 161, 74, 4, Pipe);
            RectF(px, 140, 160, 74, 1, PipeEdge);
            RectF(px, 140, 165, 74, 1, PipeEdge);
            RectF(px, 158, 158, 3, 4, SceneKit.StripGray);
            RectF(px, 156, 162, 8, 6, Steel);
            // right label blocks
            RectF(px, 178, 85, 28, 16, Cream);
            RectF(px, 178, 115, 20, 10, Cream);
            RectF(px, 178, 128, 20, 10, new Color32(0x00, 0x00, 0xFF, 0xFF));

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
            LpSkin.Fill(view, Cream);
            GUI.DrawTexture(_m.R(0, 0, ArtW, ArtH), _static, ScaleMode.StretchToFill, false);

            bool p1 = ctrl != null && ctrl.GetBit("O:2/1");
            bool p2 = ctrl != null && ctrl.GetBit("O:2/2");
            bool p3 = ctrl != null && ctrl.GetBit("O:2/3");
            bool mix = ctrl != null && ctrl.GetBit("O:2/0");
            bool heat = ctrl != null && ctrl.GetBit("O:2/4");

            Pump(67, 55, p1, ctrl != null ? ctrl.ScanCount : 0);
            Pump(67, 70, p2, ctrl != null ? ctrl.ScanCount : 0);
            Pump(183, 163, p3, ctrl != null ? ctrl.ScanCount : 0);
            if (heat) _m.Fill(124, 50, 12, 18, new Color32(0xFF, 0x63, 0x63, 0xFF));
            if (mix)
            {
                _m.Fill(118, 143, 26, 8, Steel);
                for (int i = 0; i < 4; i++) _m.Fill(120 + i * 6 + (ctrl.ScanCount % 6), 144, 2, 6, Color.white);
                _m.Fill(118, 143, 3, 8, CyanCap);
                _m.Fill(141, 143, 3, 8, CyanCap);
            }
            // tank level
            if (ctrl != null && ctrl.Batch != null)
            {
                float lv = (float)ctrl.Batch.TankLevel;
                _m.Fill(85, 148 - (int)(73 * lv), 85, (int)(73 * lv), new Color32(0x9C, 0xCE, 0xFF, 0x80));
            }

            Panel(ctrl);
            DrawHits(view, ctrl);
        }

        private void Pump(float cx, float cy, bool running, int tick)
        {
            DiscRect(cx, cy, 5.5f, Color.black);
            if (running)
            {
                float a = tick * 0.7f;
                for (int i = 0; i < 3; i++)
                {
                    float ang = a + i * 2.09f;
                    _m.Fill(cx + Mathf.Cos(ang) * 3 - 1, cy + Mathf.Sin(ang) * 3 - 1, 2, 2, PipeEdge);
                }
            }
        }

        private void DiscRect(float cx, float cy, float r, Color c)
        {
            Texture2D t = LpSkin.Circle((int)(r * 2), c);
            GUI.DrawTexture(_m.R(cx - r, cy - r, r * 2, r * 2), t, ScaleMode.StretchToFill, false);
        }

        private void Panel(PlcController ctrl)
        {
            // Batch Mix Simulator panel (33,88,40,48 scene space)
            _m.Fill(33, 88, 40, 48, SceneKit.PanelTan);
            LpSkin.Raised(_m.R(33, 88, 40, 48));
            GUI.Label(_m.R(34, 89, 38, 7), "Batch Mix Sim", LpUi.Art7);
            // thumbwheels
            for (int i = 0; i < 4; i++)
            {
                float x = 35 + i * 9;
                _m.Fill(x, 97, 7, 10, Color.white);
                GUI.Label(_m.R(x, 97, 7, 10), WheelDigit(ctrl, i), LpUi.Tag10);
                _m.Fill(x + 7, 97, 3, 5, SceneKit.StripGray);
                _m.Fill(x + 7, 102, 3, 5, SceneKit.StripGray);
            }
            // Enter ring + LED row
            DiscRect(68, 99, 3, new Color32(0x00, 0x00, 0x84, 0xFF));
            SceneKit.QuadDisplay(_m.R(35, 109, 30, 7), ctrl != null ? ctrl.GetWord("O:4") : (ushort)0, SceneKit.LedBg, SceneKit.Seg);
            // selector lever + ABC
            _m.Fill(60, 118, 4, 4, Color.white);
            GUI.Label(_m.R(65, 116, 6, 5), "A", LpUi.Art7);
            GUI.Label(_m.R(65, 121, 6, 5), "B", LpUi.Art7);
            GUI.Label(_m.R(65, 126, 6, 5), "C", LpUi.Art7);
            // lamps Run/Idle/Full
            LampDot(37, 119, ctrl != null && ctrl.GetBit("O:2/10"));
            LampDot(37, 126, ctrl != null && ctrl.GetBit("O:2/11"));
            LampDot(37, 133, ctrl != null && ctrl.GetBit("O:2/12"));
            GUI.Label(_m.R(42, 116, 20, 6), "Run", LpUi.Art7);
            GUI.Label(_m.R(42, 123, 20, 6), "Idle", LpUi.Art7);
            GUI.Label(_m.R(42, 130, 20, 6), "Full", LpUi.Art7);
            // Start/Stop plate
            _m.Fill(52, 118, 10, 17, SceneKit.StripGray);
            DiscRect(57, 122, 3, new Color32(0x00, 0x00, 0x84, 0xFF));
            DiscRect(57, 131, 3, new Color32(0x9C, 0x00, 0x00, 0xFF));
            GUI.Label(_m.R(62, 119, 12, 6), "Start", LpUi.Art7);
            GUI.Label(_m.R(62, 128, 12, 6), "Stop", LpUi.Art7);
        }

        private string WheelDigit(PlcController ctrl, int i)
        {
            if (ctrl == null) return "0";
            int d = 0;
            for (int b = 0; b < 4; b++) if (ctrl.GetBit("I:5/" + (12 - i * 4 + b))) d |= 1 << b;
            return d.ToString();
        }

        private void LampDot(float x, float y, bool lit)
        {
            DiscRect(x, y, 3, lit ? SceneKit.Seg : Color.black);
        }

        private void DrawHits(Rect view, PlcController ctrl)
        {
            if (ctrl == null || Event.current.type != EventType.MouseDown) return;
            float ax, ay;
            if (!_m.Hit(view, Event.current.mousePosition, out ax, out ay)) return;
            for (int i = 0; i < 4; i++)
            {
                float x = 35 + i * 9;
                if (ax >= x + 7 && ax <= x + 10 && ay >= 97 && ay <= 102) { SpinWheel(ctrl, i, +1); Event.current.Use(); return; }
                if (ax >= x + 7 && ax <= x + 10 && ay >= 102 && ay <= 107) { SpinWheel(ctrl, i, -1); Event.current.Use(); return; }
            }
            if (ax >= 54 && ax <= 60 && ay >= 119 && ay <= 125) ctrl.PressInput("I:1/0");
            else if (ax >= 54 && ax <= 60 && ay >= 128 && ay <= 134) ctrl.PressNCInput("I:1/1");
        }

        private void SpinWheel(PlcController ctrl, int i, int dir)
        {
            int d = 0;
            for (int b = 0; b < 4; b++) if (ctrl.GetBit("I:5/" + (12 - i * 4 + b))) d |= 1 << b;
            d = (d + dir + 10) % 10;
            for (int b = 0; b < 4; b++)
                ctrl.Memory.SetBit(SlcAddress.Parse("I:5/" + (12 - i * 4 + b)), (d & (1 << b)) != 0);
        }
    }
}
