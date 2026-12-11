// LpSkin: palette + pixel-art drawing helpers for the LogixPro-look replica.
// All colors sampled from the original TLP LogixPro Simulator UI.
using UnityEngine;

namespace LadderSim.Unity
{
    public static class LpSkin
    {
        public static readonly Color Chrome = new Color32(0xF0, 0xF0, 0xF0, 0xFF);
        public static readonly Color MenuBar = Color.white;
        public static readonly Color MdiBack = new Color32(0x4C, 0x4C, 0x4C, 0xFF);
        // Measured off the original: dark at top (191,205,219) ramping light
        // downward to (215,228,242).
        public static readonly Color TitleTop = new Color32(0xBF, 0xCD, 0xDB, 0xFF);
        public static readonly Color TitleBottom = new Color32(0xD7, 0xE4, 0xF2, 0xFF);
        public static readonly Color SimPurple = new Color32(0x40, 0x00, 0x40, 0xFF);
        public static readonly Color LadderWhite = Color.white;
        public static readonly Color LogicBlue = new Color32(0x00, 0x00, 0xFF, 0xFF);
        public static readonly Color TagTan = new Color32(0xFF, 0xBD, 0x7B, 0xFF);
        public static readonly Color Black = Color.black;
        public static readonly Color FaceGray = new Color32(0xC0, 0xC0, 0xC0, 0xFF);
        public static readonly Color DarkGray = new Color32(0x80, 0x80, 0x80, 0xFF);
        public static readonly Color LightEdge = Color.white;
        public static readonly Color DarkEdge = new Color32(0x40, 0x40, 0x40, 0xFF);

        private static Texture2D _white;
        private static Texture2D _gradient;

        public static Texture2D White()
        {
            if (_white == null)
            {
                _white = new Texture2D(1, 1);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
                _white.hideFlags = HideFlags.DontSave;
            }
            return _white;
        }

        // Vertical gradient strip (1 x n) for child title bars.
        public static Texture2D TitleGradient(int height)
        {
            if (_gradient == null || _gradient.height != height)
            {
                if (_gradient != null) Object.DestroyImmediate(_gradient);
                _gradient = new Texture2D(1, height);
                for (int y = 0; y < height; y++)
                {
                    // texture row 0 lands at the BOTTOM of the drawn rect
                    float t = (float)y / (float)(height - 1);
                    Color c = Color.Lerp(TitleBottom, TitleTop, t);
                    _gradient.SetPixel(0, y, c);
                }
                _gradient.Apply();
                _gradient.hideFlags = HideFlags.DontSave;
            }
            return _gradient;
        }

        public static void Fill(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White(), ScaleMode.StretchToFill);
            GUI.color = prev;
        }

        // Sunken Win9x-style box (field / combo / button face).
        public static void Sunken(Rect r)
        {
            Fill(r, Chrome);
            Fill(new Rect(r.x, r.y, r.width, 1), DarkEdge);
            Fill(new Rect(r.x, r.y, 1, r.height), DarkEdge);
            Fill(new Rect(r.x, r.y + r.height - 1, r.width, 1), LightEdge);
            Fill(new Rect(r.x + r.width - 1, r.y, 1, r.height), LightEdge);
        }

        // Raised Win9x-style box (buttons, tabs).
        public static void Raised(Rect r)
        {
            Fill(r, Chrome);
            Fill(new Rect(r.x, r.y, r.width, 1), LightEdge);
            Fill(new Rect(r.x, r.y, 1, r.height), LightEdge);
            Fill(new Rect(r.x, r.y + r.height - 1, r.width, 1), DarkGray);
            Fill(new Rect(r.x + r.width - 1, r.y, 1, r.height), DarkGray);
        }

        public static void HLine(float x, float y, float w, Color c)
        {
            Fill(new Rect(x, y, w, 1f), c);
        }

        public static void VLine(float x, float y, float h, Color c)
        {
            Fill(new Rect(x, y, 1f, h), c);
        }

        public static Texture2D LoadPoint(string name)
        {
            Texture2D t = Resources.Load(name) as Texture2D;
            if (t != null) t.filterMode = FilterMode.Point;
            return t;
        }

        // Cached filled-circle / ring textures for lamp dots and radio buttons.
        private static readonly System.Collections.Generic.Dictionary<string, Texture2D> _dots =
            new System.Collections.Generic.Dictionary<string, Texture2D>();

        public static Texture2D Circle(int d, Color c)
        {
            return Dot(d + ":" + c.ToString(), d, c, false);
        }

        public static Texture2D Ring(int d, Color c)
        {
            return Dot(d + ":" + c.ToString(), d, c, true);
        }

        private static Texture2D Dot(string key, int d, Color c, bool ring)
        {
            Texture2D t;
            if (_dots.TryGetValue(key, out t)) return t;
            t = new Texture2D(d * 2, d * 2, TextureFormat.ARGB32, false);
            float r = d;
            for (int y = 0; y < d * 2; y++)
            {
                for (int x = 0; x < d * 2; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    bool inside = dist <= r - 1f;
                    bool outline = dist <= r - 1f && dist > r - 2f;
                    t.SetPixel(x, y, (inside && !ring) || (ring && outline) ? c : new Color(0, 0, 0, 0));
                }
            }
            t.filterMode = FilterMode.Bilinear;
            t.Apply();
            t.hideFlags = HideFlags.DontSave;
            _dots[key] = t;
            return t;
        }
    }
}