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
        public static readonly Color TitleTop = new Color32(0xCD, 0xDB, 0xE8, 0xFF);
        public static readonly Color TitleBottom = new Color32(0xA5, 0xB0, 0xBA, 0xFF);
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
                    float t = (float)y / (float)(height - 1);
                    Color c = Color.Lerp(TitleTop, TitleBottom, t);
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
    }
}