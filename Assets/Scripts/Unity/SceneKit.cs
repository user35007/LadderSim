// SceneKit: shared drawing primitives for the process-sim canvases: art-space
// mapping, speckle/grass textures, seven-segment digits, quad displays and the
// Win9x widget faces used by the I/O and BCD panels.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression bodies).
using UnityEngine;

namespace LadderSim.Unity
{
    public sealed class SceneMap
    {
        public float Scale;
        public float Ox;
        public float Oy;

        public void Fit(Rect view, float artW, float artH)
        {
            Scale = Mathf.Min(view.width / artW, view.height / artH);
            if (Scale <= 0) Scale = 1;
            Ox = view.x + (view.width - artW * Scale) * 0.5f;
            Oy = view.y + (view.height - artH * Scale) * 0.5f;
        }

        public Rect R(float x, float y, float w, float h)
        {
            return new Rect(Ox + x * Scale, Oy + y * Scale, w * Scale, h * Scale);
        }

        public void Fill(float x, float y, float w, float h, Color c)
        {
            LpSkin.Fill(R(x, y, w, h), c);
        }

        // art-space point under a screen point (inverse map), or -1 outside
        public bool Hit(Rect view, Vector3 mouse, out float ax, out float ay)
        {
            ax = (mouse.x - Ox) / Scale;
            ay = (mouse.y - Oy) / Scale;
            return view.Contains(mouse);
        }
    }

    public static class SceneKit
    {
        public static readonly Color Navy = new Color32(0x00, 0x00, 0x80, 0xFF);
        public static readonly Color NavyBar = new Color32(0x00, 0x00, 0x7B, 0xFF);
        public static readonly Color Silver = new Color32(0xC0, 0xC0, 0xC0, 0xFF);
        public static readonly Color StripGray = new Color32(0xBD, 0xBD, 0xBD, 0xFF);
        public static readonly Color Black = Color.black;
        public static readonly Color White = Color.white;
        public static readonly Color YellowLamp = new Color32(0xFF, 0xFF, 0x00, 0xFF);
        public static readonly Color GreenLamp = new Color32(0x00, 0xFF, 0x00, 0xFF);
        public static readonly Color RedLamp = new Color32(0xFF, 0x00, 0x00, 0xFF);
        public static readonly Color PanelTan = new Color32(0xEF, 0xD6, 0xC6, 0xFF);
        public static readonly Color LedBg = new Color32(0x84, 0x42, 0x00, 0xFF);
        public static readonly Color Seg = new Color32(0xFF, 0xFF, 0x00, 0xFF);

        private static Texture2D _speckle;
        private static System.Random _rng = new System.Random(777);

        // Deterministic grass speckle (six speckle colors over gray), 240x180.
        public static Texture2D GrassSpeckle()
        {
            if (_speckle != null) return _speckle;
            _speckle = new Texture2D(240, 180, TextureFormat.ARGB32, false);
            Color32[] px = new Color32[240 * 180];
            for (int y = 0; y < 180; y++)
            {
                for (int x = 0; x < 240; x++)
                {
                    int v = _rng.Next(100);
                    Color32 c;
                    if (v < 38) c = new Color32(0x99, 0x33, 0x00, 0xFF);       // rust
                    else if (v < 60) c = new Color32(0x29, 0x29, 0x29, 0xFF);  // dark
                    else if (v < 72) c = new Color32(0x33, 0xCC, 0x33, 0xFF);  // green
                    else if (v < 78) c = new Color32(0x00, 0xFF, 0x99, 0xFF);  // teal
                    else if (v < 82) c = new Color32(0x99, 0x66, 0x33, 0xFF);  // tan
                    else c = new Color32(0xA0, 0xA0, 0xA4, 0xFF);              // base gray
                    px[y * 240 + x] = c;
                }
            }
            _speckle.SetPixels32(px);
            _speckle.Apply();
            _speckle.filterMode = FilterMode.Point;
            return _speckle;
        }

        // 5x7-ish pixel font label with black outline (canvas captions/labels).
        public static void OutlinedLabel(Rect r, string text, Color fill, GUIStyle style)
        {
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, LpUi.Art8WhiteShadow);
            GUI.Label(r, text, style);
        }

        // Seven-segment digit. on = lit segment color, off = background color.
        public static void SevenSeg(Rect r, int digit, Color on, Color off)
        {
            float w = r.width, h = r.height;
            float t = Mathf.Max(1f, w * 0.16f);
            Color bg = off;
            LpSkin.Fill(r, bg);
            // segments: a top, b top-right, c bottom-right, d bottom, e bottom-left, f top-left, g middle
            bool[] s = Segments(digit);
            if (s[0]) LpSkin.Fill(new Rect(r.x + t, r.y, w - 2 * t, t), on);
            if (s[1]) LpSkin.Fill(new Rect(r.xMax - t, r.y + t, t, h / 2 - t), on);
            if (s[2]) LpSkin.Fill(new Rect(r.xMax - t, r.y + h / 2, t, h / 2 - t), on);
            if (s[3]) LpSkin.Fill(new Rect(r.x + t, r.yMax - t, w - 2 * t, t), on);
            if (s[4]) LpSkin.Fill(new Rect(r.x, r.y + h / 2, t, h / 2 - t), on);
            if (s[5]) LpSkin.Fill(new Rect(r.x, r.y + t, t, h / 2 - t), on);
            if (s[6]) LpSkin.Fill(new Rect(r.x + t, r.y + h / 2 - t / 2, w - 2 * t, t), on);
        }

        private static readonly bool[][] _segTable = new bool[][]
        {
            new bool[] { true, true, true, true, true, true, false },   // 0
            new bool[] { false, true, true, false, false, false, false }, // 1
            new bool[] { true, true, false, true, true, false, true },   // 2
            new bool[] { true, true, true, true, false, false, true },   // 3
            new bool[] { false, true, true, false, false, true, true },   // 4
            new bool[] { true, false, true, true, false, true, true },   // 5
            new bool[] { true, false, true, true, true, true, true },    // 6
            new bool[] { true, true, true, false, false, false, false }, // 7
            new bool[] { true, true, true, true, true, true, true },     // 8
            new bool[] { true, true, true, true, false, true, true },    // 9
        };

        private static bool[] Segments(int d)
        {
            if (d < 0 || d > 9) return new bool[7];
            return _segTable[d];
        }

        // 4-digit BCD quad display on the maroon/brown LED field.
        public static void QuadDisplay(Rect r, ushort word, Color bg, Color fg)
        {
            LpSkin.Fill(r, bg);
            LpSkin.Sunken(r);
            float dw = r.width / 4f;
            for (int i = 0; i < 4; i++)
            {
                int shift = 12 - i * 4;
                int nib = (word >> shift) & 0xF;
                Rect dr = new Rect(r.x + i * dw + dw * 0.15f, r.y + r.height * 0.12f, dw * 0.7f, r.height * 0.76f);
                SevenSeg(dr, nib > 9 ? -1 : nib, fg, bg);
                if (i > 0) LpSkin.VLine(r.x + i * dw, r.y + 1, r.height - 2, new Color32(0xBD, 0xBD, 0xBD, 0xFF));
            }
        }

        // Win9x child title bar inside a scene (navy, white centered caption).
        public static void ChildTitle(Rect r, string caption)
        {
            LpSkin.Fill(r, NavyBar);
            GUI.Label(r, caption, LpUi.Art8WhiteCenter());
        }

        // Number-box strip column (black boxes, white digits) used by I/O + BCD.
        public static void StripColumn(SceneMap m, float x, float y0, float pitch, string header, string prefix)
        {
            m.Fill(x, 20, 29, 17, StripGray);
            GUI.Label(m.R(x, 20, 29, 17), header, LpUi.Art8WhiteCenter());
            m.Fill(x, 37, 29, 16 * pitch, StripGray);
            for (int i = 0; i < 16; i++)
            {
                float y = y0 + i * pitch;
                m.Fill(x + 4.5f, y, 20, 11, Black);
                GUI.Label(m.R(x + 4.5f, y, 20, 11), prefix + i.ToString("00"), LpUi.Art8WhiteCenter());
            }
        }
    }
}
