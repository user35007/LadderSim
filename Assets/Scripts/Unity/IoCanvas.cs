// IoCanvas: I/O Simulator II panel (specs/io.md, 265x321 space). Two 16-point
// switch cards (I:1, I:3) and two 16-point lamp cards (O:2, O:4) on a black
// client with gray label strips. Left-click operates a switch (TOG flips,
// NOPB/NCPB momentary), right-click cycles the switch type.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression bodies).
using System.Collections.Generic;
using UnityEngine;
using LadderSim.Engine;

namespace LadderSim.Unity
{
    public class IoCanvas
    {
        private const float ArtW = 265f;
        private const float ArtH = 321f;
        private const float RowTop = 38f;
        private const float RowPitch = 17.2f;

        private readonly SceneMap _m = new SceneMap();
        private readonly Dictionary<string, int> _switchType = new Dictionary<string, int>();   // 0 TOG, 1 NOPB, 2 NCPB
        private string _pressedAddr;
        private int _pressedType;

        // column x-ranges: swA 8..40, stripI1 42..70, swB 76..108, stripI3 110..138,
        // lampA 142..166, stripO2 168..197, lampB 200..224, stripO4 226..255
        private void Col(float x0, float x1, int kind, string prefix, PlcController ctrl)
        {
            for (int r = 0; r < 16; r++)
            {
                float y = RowTop + r * RowPitch;
                if (kind == 0 || kind == 1)
                {
                    string addr = prefix + r.ToString("00");
                    SwitchGlyph(x0, y, x1 - x0, addr, ctrl);
                }
                else
                {
                    LampGlyph(x0, y, ctrl.GetBit(prefix + r.ToString("00")));
                }
            }
        }

        private void SwitchGlyph(float x, float y, float w, string addr, PlcController ctrl)
        {
            int type = 0;
            _switchType.TryGetValue(addr, out type);
            bool on = ctrl != null && ctrl.GetBit(addr);
            bool closed = type == 2 ? !on : on;

            // terminal dots
            float dy = y + 8;
            Color dotClosed = new Color32(0x9C, 0xC6, 0xC6, 0xFF);
            Color dotOpen = Color.white;
            Color dotRight = new Color32(0x7B, 0x7B, 0x7B, 0xFF);
            Disc(x + 4, dy, 1.5f, closed ? dotClosed : dotOpen);
            Disc(x + w - 6, dy, 1.5f, closed ? dotClosed : dotRight);
            // lever or button cap
            if (type == 0)
            {
                float x2 = closed ? x + w - 6 : x + w - 10;
                _m.Fill(Mathf.Min(x + 4, x2), dy - 1, Mathf.Abs(x2 - x - 4) + 1, 1, new Color32(0xDE, 0xDE, 0xDE, 0xFF));
            }
            else
            {
                Disc(x + w / 2 - 1, dy - 1, 3, new Color32(0x9C, 0x00, 0x00, 0xFF));
            }
        }

        private void LampGlyph(float x, float y, bool lit)
        {
            float cx = x + 12, cy = y + 8;
            if (lit) Disc(cx, cy, 5, SceneKit.YellowLamp);
            else
            {
                // dashed ring
                for (int i = 0; i < 8; i++)
                {
                    if ((i & 1) != 0) continue;
                    float a = i * 0.785f;
                    Disc(cx + Mathf.Cos(a) * 5, cy + Mathf.Sin(a) * 5, 1, new Color32(0xFF, 0xFF, 0x52, 0xFF));
                }
            }
        }

        private void Disc(float x, float y, float r, Color c)
        {
            Texture2D t = LpSkin.Circle((int)(r * 2), c);
            GUI.DrawTexture(_m.R(x - r, y - r, r * 2, r * 2), t, ScaleMode.StretchToFill, false);
        }

        public void Draw(Rect view, PlcController ctrl)
        {
            _m.Fit(view, ArtW, ArtH);
            LpSkin.Fill(view, Color.black);
            // window chrome
            LpSkin.Fill(_m.R(0, 0, ArtW, 15), SceneKit.NavyBar);
            GUI.Label(_m.R(0, 0, ArtW, 15), "I/O Simulator", LpUi.Art8WhiteCenter());
            LpSkin.Fill(_m.R(2, 1, 12, 12), Color.white);
            LpSkin.Sunken(_m.R(2, 1, 12, 12));
            LpSkin.Fill(_m.R(0, 0, ArtW, 1), new Color32(0x7B, 0x7B, 0x7B, 0xFF));
            LpSkin.Fill(_m.R(0, 14, ArtW, 1), Color.black);

            // label strips
            SceneKit.StripColumn(_m, 42, RowTop, RowPitch, "I:1", "I:1/");
            SceneKit.StripColumn(_m, 110, RowTop, RowPitch, "I:3", "I:3/");
            SceneKit.StripColumn(_m, 168, RowTop, RowPitch, "O:2", "O:2/");
            SceneKit.StripColumn(_m, 226, RowTop, RowPitch, "O:4", "O:4/");

            Col(8, 40, 0, "I:1/", ctrl);
            Col(76, 108, 0, "I:3/", ctrl);
            Col(142, 166, 2, "O:2/", ctrl);
            Col(200, 224, 2, "O:4/", ctrl);

            HandleMouse(view, ctrl);
        }

        private void HandleMouse(Rect view, PlcController ctrl)
        {
            if (ctrl == null) return;
            float ax, ay;
            bool inside = _m.Hit(view, Event.current.mousePosition, out ax, out ay);

            // momentary buttons return to rest on release
            if (Event.current.type == EventType.MouseUp && _pressedAddr != null)
            {
                ctrl.Memory.SetBit(SlcAddress.Parse(_pressedAddr), _pressedType == 1 ? false : true);
                _pressedAddr = null;
            }
            if (!inside) return;

            // which switch cell?
            string addr = null;
            if (ay >= RowTop && ay < RowTop + 16 * RowPitch)
            {
                int row = Mathf.FloorToInt((ay - RowTop) / RowPitch);
                if (ax >= 8 && ax <= 40) addr = "I:1/" + row.ToString("00");
                else if (ax >= 76 && ax <= 108) addr = "I:3/" + row.ToString("00");
            }
            if (addr == null) return;

            if (Event.current.type == EventType.MouseDown && Event.current.button == 1)
            {
                int t = 0;
                _switchType.TryGetValue(addr, out t);
                _switchType[addr] = (t + 1) % 3;
                Event.current.Use();
                return;
            }
            if (Event.current.type != EventType.MouseDown) return;

            int type = 0;
            _switchType.TryGetValue(addr, out type);
            if (type == 0)
            {
                bool on = ctrl.GetBit(addr);
                ctrl.Memory.SetBit(SlcAddress.Parse(addr), !on);
            }
            else if (type == 1)
            {
                ctrl.Memory.SetBit(SlcAddress.Parse(addr), true);
                _pressedAddr = addr; _pressedType = 1;
            }
            else
            {
                ctrl.Memory.SetBit(SlcAddress.Parse(addr), false);
                _pressedAddr = addr; _pressedType = 2;
            }
            Event.current.Use();
        }
    }
}
