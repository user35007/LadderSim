// CompressorCanvas: dual-compressor machine row (specs/compressors.md, 384x174).
// Brick wall, floor, storage tank, two flywheel compressors with belts, PSI /
// %FLOW readouts, PE tags and the Start/Stop plate. Flywheels spin with the
// motor bits; PSI digits follow the sim pressure.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression bodies).
using UnityEngine;
using LadderSim.Engine;

namespace LadderSim.Unity
{
    public class CompressorCanvas
    {
        private const float ArtW = 384f;
        private const float ArtH = 174f;

        private Texture2D _static;
        private readonly SceneMap _m = new SceneMap();

        private static readonly Color32 Brick = new Color32(0xDE, 0xDE, 0xDE, 0xFF);
        private static readonly Color32 BrickHi = new Color32(0xEF, 0xE7, 0xEF, 0xFF);
        private static readonly Color32 Mortar = new Color32(0xB5, 0xAD, 0xAD, 0xFF);
        private static readonly Color32 Floor = new Color32(0x9C, 0x94, 0xA5, 0xFF);
        private static readonly Color32 Tank = new Color32(0xC6, 0xBD, 0xBD, 0xFF);
        private static readonly Color32 Orange = new Color32(0xEF, 0xAD, 0x42, 0xFF);
        private static readonly Color32 Rim = new Color32(0x39, 0x73, 0x73, 0xFF);
        private static readonly Color32 Hub = new Color32(0x52, 0x5A, 0x63, 0xFF);
        private static readonly Color32 Belt = new Color32(0x31, 0x7B, 0x84, 0xFF);
        private static readonly Color32 PeTag = new Color32(0x84, 0x84, 0xFF, 0xFF);
        private static readonly Color32 TealFeet = new Color32(0x31, 0x7B, 0x84, 0xFF);

        private void EnsureStatic()
        {
            if (_static != null) return;
            _static = new Texture2D((int)ArtW, (int)ArtH, TextureFormat.ARGB32, false);
            Color32[] px = new Color32[(int)ArtW * (int)ArtH];
            for (int i = 0; i < px.Length; i++) px[i] = Brick;
            // brick courses
            for (int y = 0; y < 121; y += 7)
            {
                RectF(px, 0, y, 384, 1, Mortar);
                int off = (y / 7 % 2) * 12;
                for (int x = off; x < 384; x += 24) RectF(px, x, y, 1, 7, Mortar);
            }
            RectF(px, 0, 121, 384, 53, Floor);
            // floor seams
            for (int i = 0; i < 40; i++) Set(px, 95 + i, 174 - 1 - i, new Color32(0x42, 0x42, 0x42, 0xFF));
            for (int i = 0; i < 40; i++) Set(px, 170 - i, 174 - 1 - i, new Color32(0x42, 0x42, 0x42, 0xFF));
            // tank body + domes + rail + feet
            RectF(px, 53, 78, 287, 74, Tank);
            Disc(px, 53, 115, 20, Tank);
            Disc(px, 340, 115, 20, Tank);
            RectF(px, 53, 78, 287, 3, Rim);
            RectF(px, 60, 152, 8, 4, TealFeet);
            RectF(px, 320, 152, 8, 4, TealFeet);
            // PE tags
            RectF(px, 10, 75, 26, 14, PeTag);
            RectF(px, 355, 75, 26, 14, PeTag);
            // readout faces
            RectF(px, 103, 99, 40, 12, Color.white);
            RectF(px, 200, 99, 28, 12, Color.white);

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
            if (x < 0 || x >= 384 || y < 0 || y >= 174) return;
            px[y * 384 + x] = c;
        }

        private static void Disc(Color32[] px, int cx, int cy, int r, Color32 c)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Set(px, x, y, c);
        }

        public void Draw(Rect view, PlcController ctrl)
        {
            EnsureStatic();
            _m.Fit(view, ArtW, ArtH);
            LpSkin.Fill(view, Brick);
            GUI.DrawTexture(_m.R(0, 0, ArtW, ArtH), _static, ScaleMode.StretchToFill, false);

            Motor(132, 55, ctrl != null && ctrl.GetBit("O:2/0"), ctrl != null ? ctrl.Compressor.Spin1 : 0);
            Motor(252, 55, ctrl != null && ctrl.GetBit("O:2/1"), ctrl != null ? ctrl.Compressor.Spin2 : 0);

            GUI.Label(_m.R(20, 22, 60, 10), "MOTOR", LpUi.Black10);
            GUI.Label(_m.R(20, 34, 60, 10), "O:2/00", LpUi.Black10);
            GUI.Label(_m.R(296, 22, 70, 10), "MOTOR #2", LpUi.Black10);
            GUI.Label(_m.R(296, 34, 70, 10), "O:2/01", LpUi.Black10);
            GUI.Label(_m.R(12, 76, 24, 12), "PE1", LpUi.Art8WhiteCenter());
            GUI.Label(_m.R(357, 76, 24, 12), "PE2", LpUi.Art8WhiteCenter());

            if (ctrl != null && ctrl.Compressor != null)
            {
                GUI.Label(_m.R(105, 100, 36, 10), ctrl.Compressor.Pressure.ToString("00.0"), LpUi.Black10);
                GUI.Label(_m.R(146, 101, 24, 10), "PSI", LpUi.Black10);
                GUI.Label(_m.R(202, 100, 24, 10), ((int)(ctrl.Compressor.FlowFrac * 100)).ToString(), LpUi.Black10);
                GUI.Label(_m.R(232, 101, 44, 10), "%FLOW", LpUi.Black10);
            }
            // spinner arrows next to %FLOW
            _m.Fill(186, 97, 6, 7, SceneKit.PanelTan);
            _m.Fill(186, 104, 6, 7, SceneKit.PanelTan);
            GUI.Label(_m.R(186, 96, 6, 7), "^", LpUi.Tag10);
            GUI.Label(_m.R(186, 104, 6, 7), "v", LpUi.Tag10);
            // Ticking checkbox
            _m.Fill(152, 125, 6, 6, Color.white);
            LpSkin.Sunken(_m.R(152, 125, 6, 6));
            GUI.Label(_m.R(160, 124, 40, 9), "Ticking", LpUi.Black10);

            // PE setpoint widgets
            PeWidget(12, 118, "120", "20", "I:1/02");
            PeWidget(348, 118, "120", "22", "I:1/03");

            // Start/Stop plate (c21 detail)
            _m.Fill(4, 4, 45, 40, SceneKit.PanelTan);
            LpSkin.Raised(_m.R(4, 4, 45, 40));
            Disc(_m.R(8, 8, 10, 10), new Color32(0x00, 0x00, 0x84, 0xFF));
            GUI.Label(_m.R(20, 8, 28, 10), "Start", LpUi.Black10);
            Disc(_m.R(8, 25, 10, 10), new Color32(0x9C, 0x00, 0x00, 0xFF));
            GUI.Label(_m.R(20, 25, 28, 10), "Stop", LpUi.Black10);

            DrawHits(view, ctrl);
        }

        private void Motor(float cx, float cy, bool running, double spin)
        {
            // crank housing
            _m.Fill(cx - 14, cy - 10, 28, 20, Orange);
            // flywheel rim + face
            DiscRect(cx, cy, 22, Rim);
            DiscRect(cx, cy, 18, new Color32(0x9C, 0xCE, 0xCE, 0xFF));
            // hub bar at spin angle
            float a = (float)spin;
            float dx = Mathf.Cos(a) * 14f, dy = Mathf.Sin(a) * 14f;
            _m.Fill(cx + Mathf.Min(0, dx), cy + Mathf.Min(0, dy), Mathf.Abs(dx) * 2, 3, Hub);
            // pulley + belt
            DiscRect(cx - 49, cy + 8, 6, Hub);
            _m.Fill(cx - 49, cy + 6, 49, 2, Belt);
            _m.Fill(cx - 49, cy + 10, 49, 2, Belt);
            if (running) _m.Fill(cx - 4, cy - 4, 8, 8, new Color32(0xCE, 0xFF, 0x31, 0xFF));
        }

        private void DiscRect(float cx, float cy, float r, Color c)
        {
            Texture2D t = LpSkin.Circle((int)(r * 2), c);
            GUI.DrawTexture(_m.R(cx - r, cy - r, r * 2, r * 2), t, ScaleMode.StretchToFill, false);
        }

        private void Disc(Rect r, Color c)
        {
            Texture2D t = LpSkin.Circle((int)r.width, c);
            GUI.DrawTexture(r, t, ScaleMode.StretchToFill, false);
        }

        private void PeWidget(float x, float y, string hi, string lo, string label)
        {
            _m.Fill(x, y, 28, 40, new Color32(0xEF, 0xEF, 0xDE, 0xFF));
            LpSkin.Sunken(_m.R(x, y, 28, 40));
            _m.Fill(x + 2, y + 2, 24, 14, new Color32(0x00, 0x00, 0xFF, 0xFF));
            GUI.Label(_m.R(x + 2, y + 2, 24, 14), hi, LpUi.Art8WhiteCenter());
            _m.Fill(x + 2, y + 18, 24, 14, Color.white);
            GUI.Label(_m.R(x + 2, y + 18, 24, 14), lo, LpUi.Black10);
            GUI.Label(_m.R(x - 4, y - 12, 40, 10), label, LpUi.Black10);
        }

        private void DrawHits(Rect view, PlcController ctrl)
        {
            if (ctrl == null || Event.current.type != EventType.MouseDown) return;
            float ax, ay;
            if (!_m.Hit(view, Event.current.mousePosition, out ax, out ay)) return;
            if (ax >= 8 && ax <= 18 && ay >= 8 && ay <= 18) ctrl.PressInput("I:1/0");
            else if (ax >= 8 && ax <= 18 && ay >= 25 && ay <= 35) ctrl.PressNCInput("I:1/1");
            else if (ax >= 186 && ax <= 192 && ay >= 97 && ay <= 104)
            {
                if (ctrl.Compressor != null)
                {
                    ctrl.Compressor.FlowFrac = Mathf.Clamp01((float)(ctrl.Compressor.FlowFrac + 0.1));
                    Event.current.Use();
                }
            }
            else if (ax >= 186 && ax <= 192 && ay >= 104 && ay <= 111)
            {
                if (ctrl.Compressor != null)
                {
                    ctrl.Compressor.FlowFrac = Mathf.Clamp01((float)(ctrl.Compressor.FlowFrac - 0.1));
                    Event.current.Use();
                }
            }
        }
    }
}
