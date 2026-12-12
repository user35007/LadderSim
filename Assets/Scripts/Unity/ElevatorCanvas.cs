// ElevatorCanvas: four-floor elevator scene (specs/elevator.md, ELEV-MAIN 240x180).
// Static shaft/panels bake into a texture; doors, car, encoder dial and readouts
// are live overlays. Hall/car buttons pulse the documented input bits.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression bodies).
using UnityEngine;
using LadderSim.Engine;
using LadderSim.Sim;

namespace LadderSim.Unity
{
    public class ElevatorCanvas
    {
        private const float ArtW = 240f;
        private const float ArtH = 180f;

        private Texture2D _static;
        private readonly SceneMap _m = new SceneMap();

        private static readonly Color32 Cream = new Color32(0xFF, 0xFF, 0xDE, 0xFF);
        private static readonly Color32 LightCream = new Color32(0xEF, 0xEF, 0xDE, 0xFF);
        private static readonly Color32 Maroon = new Color32(0x63, 0x31, 0x31, 0xFF);
        private static readonly Color32 Magenta = new Color32(0xCE, 0x31, 0x9C, 0xFF);
        private static readonly Color32 Cyan = new Color32(0x00, 0xFF, 0xFF, 0xFF);
        private static readonly Color32 Blue = new Color32(0x31, 0x31, 0xCE, 0xFF);
        private static readonly Color32 SlatLight = new Color32(0xBD, 0xBD, 0xBD, 0xFF);
        private static readonly Color32 SlatDark = new Color32(0x63, 0x63, 0x63, 0xFF);
        private static readonly Color32 Teal = new Color32(0x00, 0x9C, 0x9C, 0xFF);
        private static readonly Color32 TealDim = new Color32(0x00, 0x63, 0x63, 0xFF);

        // bay tops for floors 4,3,2,1
        private static readonly float[] BayTop = new float[] { 15f, 53f, 92f, 131f };
        private const float BayPitch = 38.67f;

        private void EnsureStatic()
        {
            if (_static != null) return;
            _static = new Texture2D((int)ArtW, (int)ArtH, TextureFormat.ARGB32, false);
            Color32[] px = new Color32[(int)ArtW * (int)ArtH];
            for (int i = 0; i < px.Length; i++) px[i] = Color.black;

            // shaft interior + edge
            RectF(px, 24, 0, 77, 180, Cream);
            VLine(px, 23, 0, 180, new Color32(0x84, 0x84, 0x84, 0xFF));
            // beams
            for (int b = 0; b < 5; b++) RectF(px, 29, (int)BayTop[0] - 3 + b * (int)BayPitch, 65, 3, Maroon);
            RectF(px, 29, 12, 65, 3, Maroon);
            RectF(px, 29, 50, 65, 3, Maroon);
            RectF(px, 29, 89, 65, 3, Maroon);
            RectF(px, 29, 128, 65, 3, Maroon);
            RectF(px, 29, 167, 65, 3, Maroon);
            // floor label boxes + pink underline
            for (int f = 0; f < 4; f++)
            {
                float top = BayTop[f];
                RectF(px, 33, (int)top, 30, 7, Color.white);
                RectF(px, 33, (int)(top + 7), 30, 1, new Color32(0xFF, 0x00, 0x84, 0xFF));
                // rocker switch body
                RectF(px, 78, (int)(top + 14), 6, 16, Color.white);
                RectF(px, 84, (int)(top + 14), 1, 16, SlatDark);
            }
            // WornVator panel
            RectF(px, 97, 31, 34, 49, LightCream);
            RectF(px, 97, 31, 34, 1, Color.black);
            RectF(px, 97, 79, 34, 1, Color.black);
            RectF(px, 97, 31, 1, 49, Color.black);
            RectF(px, 130, 31, 1, 49, Color.black);
            RectF(px, 100, 40, 8, 8, Color.white);
            RectF(px, 108, 40, 8, 8, Color.white);
            RectF(px, 100, 48, 8, 8, Color.white);
            RectF(px, 108, 48, 8, 8, Color.white);
            RectF(px, 100, 61, 12, 6, new Color32(0xFF, 0x00, 0x00, 0xFF));
            RectF(px, 100, 70, 12, 7, Color.white);
            RectF(px, 117, 64, 3, 10, SlatLight);
            // status mini-panel
            RectF(px, 142, 9, 74, 34, LightCream);
            for (int r = 0; r < 3; r++)
            {
                RectF(px, 150, 14 + r * 10, 22, 8, Color.black);
                RectF(px, 182, 14 + r * 10, 22, 8, Color.black);
            }
            // hoist motor + encoder bar
            RectF(px, 135, 62, 17, 18, Teal);
            RectF(px, 152, 66, 60, 10, SlatLight);
            RectF(px, 152, 69, 60, 1, new Color32(0x00, 0x00, 0x63, 0xFF));
            RectF(px, 200, 70, 8, 2, new Color32(0xCE, 0xFF, 0x31, 0xFF));
            // big cab frame
            RectF(px, 106, 86, 80, 4, Cyan);
            RectF(px, 106, 156, 80, 4, Cyan);
            RectF(px, 106, 86, 4, 74, Cyan);
            RectF(px, 182, 86, 4, 74, Cyan);
            RectF(px, 110, 90, 72, 66, Blue);
            RectF(px, 106, 153, 80, 5, new Color32(0xFF, 0x00, 0x9C, 0xFF));
            RectF(px, 106, 159, 80, 1, new Color32(0x84, 0x84, 0x84, 0xFF));
            RectF(px, 112, 120, 8, 20, new Color32(0x84, 0x84, 0x84, 0xFF));
            RectF(px, 114, 123, 4, 4, new Color32(0xFF, 0x00, 0x00, 0xFF));
            RectF(px, 114, 131, 4, 4, Color.white);
            // top strip: motor + dial rim + direction panels + digit box
            RectF(px, 24, 4, 23, 7, new Color32(0x9C, 0xCE, 0xCE, 0xFF));
            RectF(px, 62, 7, 0, 0, Teal);
            Disc(px, 62, 7, 9, new Color32(0x31, 0x63, 0x63, 0xFF));
            Disc(px, 62, 7, 7, Color.black);
            RectF(px, 86, 3, 7, 8, Teal);
            RectF(px, 93, 3, 7, 8, Teal);
            RectF(px, 101, 3, 14, 8, Color.white);

            _static.SetPixels32(px);
            _static.Apply();
            _static.filterMode = FilterMode.Point;
        }

        private static void RectF(Color32[] px, int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(px, i, j, c);
        }

        private static void VLine(Color32[] px, int x, int y, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++) Set(px, x, j, c);
        }

        private static void Set(Color32[] px, int x, int y, Color32 c)
        {
            if (x < 0 || x >= 240 || y < 0 || y >= 180) return;
            px[y * 240 + x] = c;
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
            if (ctrl == null || ctrl.Elevator == null) { LpSkin.Fill(view, Color.black); return; }
            ElevatorSim el = ctrl.Elevator;
            _m.Fit(view, ArtW, ArtH);
            LpSkin.Fill(view, Color.black);
            GUI.DrawTexture(_m.R(0, 0, ArtW, ArtH), _static, ScaleMode.StretchToFill, false);

            // doors in the three non-car bays
            int carBay = Mathf.RoundToInt((float)el.CarPos);
            for (int f = 1; f <= 4; f++)
            {
                if (f == carBay) continue;
                SlatBay(15f + (4 - f) * BayPitch);
            }
            // car at its position
            float cabTop = 131f - (float)(el.CarPos - 1.0) * BayPitch;
            DrawCarBay(cabTop, el);

            DrawTopStrip(ctrl, el);
            DrawStatus(ctrl, el);
            DrawBigCab(el);
            DrawPanelLabels();
            DrawHits(view, ctrl);
        }

        private void SlatBay(float top)
        {
            _m.Fill(33, top, 3, 36, Magenta);
            _m.Fill(60, top, 3, 36, Magenta);
            for (float x = 36; x < 60; x += 2)
                _m.Fill(x, top, 1, 36, SlatLight);
            for (float x = 37; x < 60; x += 4)
                _m.Fill(x, top, 1, 36, SlatDark);
            _m.Fill(48, top, 2, 36, new Color32(0xFF, 0x00, 0x84, 0xFF));
        }

        private void DrawCarBay(float top, ElevatorSim el)
        {
            _m.Fill(34, top, 2, 36, Magenta);
            _m.Fill(60, top, 2, 36, Magenta);
            if (el.DoorOpen > 0.01)
            {
                // doors parting: cyan trim + blue interior
                _m.Fill(36, top, 24, 36, Blue);
                _m.Fill(36, top, 2, 36, Cyan);
                _m.Fill(58, top, 2, 36, Cyan);
                float half = 10f * (1f - (float)el.DoorOpen);
                _m.Fill(38, top, half, 36, SlatLight);
                _m.Fill(58 - half, top, half, 36, SlatLight);
            }
            else SlatBay(top);
        }

        private void DrawTopStrip(PlcController ctrl, ElevatorSim el)
        {
            // encoder needle
            float ang = (float)(el.CarPos - 1.0) / 3.0f * 2.2f - 1.1f;
            float cx = 62f, cy = 7f, r = 6f;
            float ex = cx + Mathf.Sin(ang) * r;
            float ey = cy - Mathf.Cos(ang) * r;
            _m.Fill(Mathf.Min(cx, ex), Mathf.Min(cy, ey), Mathf.Abs(ex - cx) + 1, Mathf.Abs(ey - cy) + 1, new Color32(0x00, 0xFF, 0x00, 0xFF));
            // direction arrows
            bool up = ctrl.GetBit("O:2/0");
            bool down = ctrl.GetBit("O:2/1");
            GUI.Label(_m.R(86, 2, 7, 9), "^", up ? LpUi.Art8WhiteCenter() : Dim());
            GUI.Label(_m.R(93, 2, 7, 9), "v", down ? LpUi.Art8WhiteCenter() : Dim());
            // floor digit
            GUI.Label(_m.R(101, 2, 14, 9), el.CarFloor.ToString(), LpUi.Black10);
        }

        private GUIStyle _dim;
        private GUIStyle Dim()
        {
            if (_dim == null) { _dim = new GUIStyle(LpUi.Art8Center); _dim.normal.textColor = TealDim; }
            return _dim;
        }

        private void DrawStatus(PlcController ctrl, ElevatorSim el)
        {
            GUI.Label(_m.R(150, 14, 22, 8), el.EncoderValue.ToString("000"), LpUi.Art8WhiteCenter());
            GUI.Label(_m.R(150, 24, 22, 8), ctrl.GetBit("B3:0/4") ? "MOV" : "---", LpUi.Art8WhiteCenter());
            GUI.Label(_m.R(150, 34, 22, 8), ctrl.GetBit("B3:0/6") ? "OPN" : "---", LpUi.Art8WhiteCenter());
            GUI.Label(_m.R(182, 14, 22, 8), ctrl.GetBit("O:2/11") ? "4F*" : "---", LpUi.Art8WhiteCenter());
            GUI.Label(_m.R(182, 24, 22, 8), ctrl.GetBit("O:2/12") ? "1F*" : "---", LpUi.Art8WhiteCenter());
            GUI.Label(_m.R(182, 34, 22, 8), ctrl.GetBit("B3:0/5") ? "GO" : "---", LpUi.Art8WhiteCenter());
        }

        private void DrawBigCab(ElevatorSim el)
        {
            // cream door panel with big floor digit; panels part with DoorOpen
            _m.Fill(112, 92, 68, 58, Cream);
            float half = 34f * (1f - (float)el.DoorOpen);
            if (el.DoorOpen > 0.01)
            {
                _m.Fill(112, 92, 68, 58, Blue);
                _m.Fill(112, 92, half, 58, Cream);
                _m.Fill(180 - half, 92, half, 58, Cream);
            }
            GUI.Label(_m.R(150, 100, 30, 40), el.CarFloor.ToString(), LpUi.Black12);
        }

        private void DrawPanelLabels()
        {
            GUI.Label(_m.R(98, 32, 32, 8), "WornVator", LpUi.Art7);
            GUI.Label(_m.R(100, 39, 8, 9), "1", LpUi.Tag10);
            GUI.Label(_m.R(108, 39, 8, 9), "2", LpUi.Tag10);
            GUI.Label(_m.R(100, 47, 8, 9), "3", LpUi.Tag10);
            GUI.Label(_m.R(108, 47, 8, 9), "4", LpUi.Tag10);
            GUI.Label(_m.R(100, 60, 12, 8), "STOP", LpUi.Art7White);
            GUI.Label(_m.R(100, 69, 12, 8), "CALL", LpUi.Art7);
            GUI.Label(_m.R(117, 62, 4, 12), "A", LpUi.Art7);
            GUI.Label(_m.R(117, 68, 4, 12), "B", LpUi.Art7);
            GUI.Label(_m.R(117, 74, 4, 12), "C", LpUi.Art7);
            for (int f = 0; f < 4; f++)
            {
                float top = BayTop[f];
                GUI.Label(_m.R(34, top, 28, 7), "O:2/" + (12 + (3 - f)).ToString("00"), LpUi.Art7);
            }
            GUI.Label(_m.R(112, 76, 12, 8), "I:1/11", LpUi.Art7);
            GUI.Label(_m.R(36, 145, 12, 8), "I:1/6", LpUi.Art7);
        }

        private void DrawHits(Rect view, PlcController ctrl)
        {
            if (Event.current.type != EventType.MouseDown) return;
            float ax, ay;
            if (!_m.Hit(view, Event.current.mousePosition, out ax, out ay)) return;
            // hall rockers (floors 4..1 top to bottom)
            string[] hall = new string[] { "I:1/11", "I:1/7", "I:1/8", "I:1/6" };
            for (int f = 0; f < 4; f++)
            {
                float top = BayTop[f];
                if (ax >= 76 && ax <= 86 && ay >= top + 12 && ay <= top + 32) { ctrl.PressInput(hall[f]); return; }
            }
            // car buttons
            if (ay >= 40 && ay <= 48 && ax >= 100 && ax <= 108) ctrl.PressInput("I:1/1");
            else if (ay >= 40 && ay <= 48 && ax >= 108 && ax <= 116) ctrl.PressInput("I:1/2");
            else if (ay >= 48 && ay <= 56 && ax >= 100 && ax <= 108) ctrl.PressInput("I:1/3");
            else if (ay >= 48 && ay <= 56 && ax >= 108 && ax <= 116) ctrl.PressInput("I:1/4");
        }
    }
}
