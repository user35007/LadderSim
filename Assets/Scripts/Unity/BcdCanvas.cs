// BcdCanvas: BCD Simulator panel (specs/bcd.md, 300x321 space). Four thumbwheels
// drive word I:5 (bit-per-digit, digit 0 = I:5/12..15); the four-digit LED
// display shows word O:6 as BCD. Strips expose every bit like the I/O panel.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression bodies).
using UnityEngine;
using LadderSim.Engine;

namespace LadderSim.Unity
{
    public class BcdCanvas
    {
        private const float ArtW = 300f;
        private const float ArtH = 321f;
        private const float RowTop = 38f;
        private const float RowPitch = 17.2f;

        private readonly SceneMap _m = new SceneMap();

        public void Draw(Rect view, PlcController ctrl)
        {
            _m.Fit(view, ArtW, ArtH);
            LpSkin.Fill(view, Color.black);
            // window chrome
            LpSkin.Fill(_m.R(0, 0, ArtW, 15), SceneKit.NavyBar);
            GUI.Label(_m.R(0, 0, ArtW, 15), "BCD Simulator", LpUi.Art8WhiteCenter());
            LpSkin.Fill(_m.R(2, 1, 12, 12), Color.white);
            LpSkin.Sunken(_m.R(2, 1, 12, 12));
            LpSkin.Fill(_m.R(0, 0, ArtW, 1), new Color32(0x7B, 0x7B, 0x7B, 0xFF));
            LpSkin.Fill(_m.R(0, 14, ArtW, 1), Color.black);

            SceneKit.StripColumn(_m, 113, RowTop, RowPitch, "I:5", "I:5/");
            SceneKit.StripColumn(_m, 263, RowTop, RowPitch, "O:6", "O:6/");

            Wheels(ctrl);
            if (ctrl != null) SceneKit.QuadDisplay(_m.R(158, 44, 100, 28), ctrl.GetWord("O:6"), new Color32(0x7B, 0x00, 0x00, 0xFF), SceneKit.Seg);

            HandleMouse(view, ctrl);
        }

        private void Wheels(PlcController ctrl)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = 8 + i * 26;
                float y = 48;
                // body + digit window + arrows
                _m.Fill(x, y, 24, 26, SceneKit.StripGray);
                _m.Fill(x + 2, y + 2, 16, 22, Color.white);
                int d = Digit(ctrl, i);
                GUI.Label(_m.R(x + 2, y + 2, 16, 22), d.ToString(), LpUi.Black12);
                _m.Fill(x + 18, y + 2, 5, 11, SceneKit.StripGray);
                _m.Fill(x + 18, y + 13, 5, 11, SceneKit.StripGray);
                GUI.Label(_m.R(x + 18, y, 5, 12), "^", LpUi.Tag10);
                GUI.Label(_m.R(x + 18, y + 13, 5, 12), "v", LpUi.Tag10);
            }
        }

        private int Digit(PlcController ctrl, int i)
        {
            if (ctrl == null) return 0;
            int d = 0;
            for (int b = 0; b < 4; b++)
                if (ctrl.GetBit("I:5/" + (12 - i * 4 + b))) d |= 1 << b;
            return d;
        }

        private void HandleMouse(Rect view, PlcController ctrl)
        {
            if (ctrl == null || Event.current.type != EventType.MouseDown) return;
            float ax, ay;
            if (!_m.Hit(view, Event.current.mousePosition, out ax, out ay)) return;
            for (int i = 0; i < 4; i++)
            {
                float x = 8 + i * 26;
                if (ax >= x + 18 && ax <= x + 23)
                {
                    int d = Digit(ctrl, i);
                    if (ay >= 48 && ay <= 59) d = (d + 1) % 10;
                    else if (ay >= 61 && ay <= 72) d = (d + 9) % 10;
                    else return;
                    for (int b = 0; b < 4; b++)
                        ctrl.Memory.SetBit(SlcAddress.Parse("I:5/" + (12 - i * 4 + b)), (d & (1 << b)) != 0);
                    Event.current.Use();
                    return;
                }
            }
        }
    }
}
