// DoorCanvas: draws the original door process artwork (shipped doc GIF) plus the
// live overlays the original app paints on top: painted patches over the GIF's
// garbled baked text, crisp I/O labels, the control panel, lamp indicators, the
// sliding door, and the input/output word display.
// Artwork space is 240x180; overlays are positioned in that space and scaled.
// Coordinates measured from the original application capture.
using UnityEngine;
using LadderSim.Engine;
using LadderSim.Sim;

namespace LadderSim.Unity
{
    public class DoorCanvas
    {
        private const float ArtW = 240f;
        private const float ArtH = 180f;

        // Door opening in artwork space.
        private const float OpenL = 78f, OpenT = 45f, OpenR = 180f, OpenB = 126f;

        private static readonly Color Wall = new Color32(0xFF, 0xFF, 0xCC, 0xFF);
        private static readonly Color Tan = new Color32(0xAD, 0xA9, 0x90, 0xFF);
        private static readonly Color PanelBeige = new Color32(0xEF, 0xD6, 0xC6, 0xFF);
        private static readonly Color Road = new Color32(0xA8, 0xA8, 0xA8, 0xFF);

        private Texture2D _art;

        // 0 = Open, 1 = Close, 2 = Stop; fired on mouse-down over the button rows.
        public System.Action<int> OnButton;

        public void EnsureArt()
        {
            if (_art == null) _art = LpSkin.LoadPoint("sim/door");
        }

        public void Draw(Rect content, DoorSim sim, PlcMemory mem)
        {
            LpSkin.Fill(content, LpSkin.SimPurple);
            EnsureArt();

            float margin = 16f;
            float scale = Mathf.Min((content.width - margin * 2) / ArtW, (content.height - margin * 2) / ArtH);
            if (_art == null || scale <= 0) return;
            float dw = ArtW * scale, dh = ArtH * scale;
            // The original anchors the scene near the top of the child and hides the
            // GIF's fake title strip under the purple background. Anchor offsets
            // measured against the original capture (opening top/left alignment).
            float ox = content.x + (content.width - dw) / 2 + 6f;
            float oy = content.y + 34f;

            GUI.DrawTexture(new Rect(ox, oy, dw, dh), _art, ScaleMode.StretchToFill);
            Patch(ox, oy, scale, 0f, 0f, ArtW, 20f, LpSkin.SimPurple);

            // ---- sliding door (clipped to the opening) ----
            float pos = sim != null ? (float)sim.Position : 0f;
            Rect opening = new Rect(ox + OpenL * scale, oy + OpenT * scale, (OpenR - OpenL) * scale, (OpenB - OpenT) * scale);
            GUI.BeginGroup(opening);
            LpSkin.Fill(new Rect(0, 0, opening.width, opening.height), new Color32(0x20, 0x20, 0x20, 0xFF));
            float doorBottom = opening.height * (1f - pos);
            LpSkin.Fill(new Rect(0, 0, opening.width, doorBottom), new Color32(0x00, 0x80, 0x80, 0xFF));
            if (doorBottom > 1f) LpSkin.Fill(new Rect(0, doorBottom - 1f, opening.width, 1f), new Color32(0x00, 0xB0, 0xB0, 0xFF));
            GUI.EndGroup();

            // ---- painted patches over the GIF's garbled baked text ----
            // Coordinates calibrated against the original capture, teal opening at
            // art (78,45)-(180,126) as the reference frame.
            Patch(ox, oy, scale, 41f, 31f, 31f, 10f, Wall);     // LS1 row
            Patch(ox, oy, scale, 200f, 24f, 30f, 9f, Tan);      // MOTOR UP row
            Patch(ox, oy, scale, 200f, 33f, 30f, 7f, Wall);     // O:2/00 row
            Patch(ox, oy, scale, 200f, 55f, 30f, 14f, Wall);    // MOTOR DOWN rows
            Patch(ox, oy, scale, 41f, 125f, 28f, 10f, Road);    // LS2 row

            // ---- crisp labels ----
            Label(ox, oy, scale, 43f, 32f, "LS1  I:1/03");
            LabelR(ox, oy, scale, 226f, 26f, "MOTOR UP");
            LabelR(ox, oy, scale, 226f, 32.5f, "O:2/00");
            LabelR(ox, oy, scale, 226f, 57f, "MOTOR DOWN");
            LabelR(ox, oy, scale, 226f, 63.5f, "O:2/01");
            Label(ox, oy, scale, 43f, 126f, "LS2  I:1/04");

            // ---- control panel (painted over the garbled panel) ----
            Rect pb = new Rect(ox + 22f * scale, oy + 56f * scale, 44f * scale, 50f * scale);
            LpSkin.Fill(pb, PanelBeige);
            LpSkin.Fill(new Rect(pb.x, pb.y, pb.width, 1.5f * scale), new Color32(0x60, 0x60, 0x60, 0xFF));
            LpSkin.Fill(new Rect(pb.x, pb.y, 1.5f * scale, pb.height), new Color32(0x60, 0x60, 0x60, 0xFF));
            LpSkin.Fill(new Rect(pb.xMax - 3f * scale, pb.y, 3f * scale, pb.height), new Color32(0x80, 0x80, 0x80, 0xFF));

            Label(ox, oy, scale, 33f, 62f, "AJAR  O:2/02");
            Label(ox, oy, scale, 33f, 70f, "OPEN  O:2/03");
            Label(ox, oy, scale, 33f, 78f, "SHUT  O:2/04");
            LampDot(ox, oy, scale, 24f, 62f, mem.GetBit(SlcAddress.Parse("O:2/2")), new Color32(0xFF, 0xE0, 0x00, 0xFF));
            LampDot(ox, oy, scale, 24f, 70f, mem.GetBit(SlcAddress.Parse("O:2/3")), new Color32(0x00, 0xE0, 0x00, 0xFF));
            LampDot(ox, oy, scale, 24f, 78f, mem.GetBit(SlcAddress.Parse("O:2/4")), new Color32(0xFF, 0xE0, 0x00, 0xFF));

            // operator buttons: white column with ringed radios
            Rect bb = new Rect(ox + 26f * scale, oy + 86f * scale, 7f * scale, 20f * scale);
            LpSkin.Fill(bb, Color.white);
            LpSkin.Fill(new Rect(bb.x, bb.y, 1f * scale, bb.height), new Color32(0x80, 0x80, 0x80, 0xFF));
            LpSkin.Fill(new Rect(bb.xMax - 1f * scale, bb.y, 1f * scale, bb.height), new Color32(0x80, 0x80, 0x80, 0xFF));
            Label(ox, oy, scale, 33f, 86f, "OPEN  I:1/00");
            Label(ox, oy, scale, 33f, 92.5f, "CLOSE I:1/01");
            Label(ox, oy, scale, 33f, 99.5f, "STOP  I:1/02");
            RadioDot(ox, oy, scale, 27.5f, 86f, new Color32(0x00, 0x00, 0xC0, 0xFF), Color.black);
            RadioDot(ox, oy, scale, 27.5f, 92.5f, new Color32(0x00, 0x00, 0xC0, 0xFF), Color.black);
            RadioDot(ox, oy, scale, 27.5f, 99.5f, new Color32(0xC0, 0x00, 0x00, 0xFF), new Color32(0xC0, 0x00, 0x00, 0xFF));

            // ---- motor indicator flash ----
            if (mem.GetBit(SlcAddress.Parse("O:2/0")))
                LpSkin.Fill(new Rect(ox + 196f * scale, oy + 28f * scale, 7f * scale, 8f * scale), new Color(1f, 1f, 0f, 0.55f));
            if (mem.GetBit(SlcAddress.Parse("O:2/1")))
                LpSkin.Fill(new Rect(ox + 196f * scale, oy + 38f * scale, 7f * scale, 8f * scale), new Color(1f, 1f, 0f, 0.55f));

            // ---- input/output word display ----
            LabelWhite(ox, oy, scale, 196f, 77f, "Input");
            HexBox(ox, oy, scale, 214f, 75f, WordHex(mem, "I", 1));
            LabelWhite(ox, oy, scale, 196f, 87f, "Output");
            HexBox(ox, oy, scale, 214f, 85f, WordHex(mem, "O", 2));

            // operator buttons are clickable
            if (OnButton != null && Event.current.type == EventType.MouseDown)
            {
                Vector3 mp = Event.current.mousePosition;
                for (int b = 0; b < 3; b++)
                {
                    Rect br = new Rect(ox + 26f * scale, oy + (85f + b * 6.5f) * scale, 42f * scale, 7f * scale);
                    if (br.Contains(mp))
                    {
                        OnButton(b);
                        Event.current.Use();
                        break;
                    }
                }
            }
        }

        private void Patch(float ox, float oy, float s, float ax, float ay, float w, float h, Color c)
        {
            LpSkin.Fill(new Rect(ox + ax * s, oy + ay * s, w * s, h * s), c);
        }

        private string WordHex(PlcMemory mem, string file, int word)
        {
            int v = 0;
            for (int i = 15; i >= 0; i--)
            {
                if (mem.GetBit(SlcAddress.Parse(file + ":" + word + "/" + i))) v |= 1 << i;
            }
            return v.ToString("X4");
        }

        private void Label(float ox, float oy, float s, float ax, float ay, string text)
        {
            GUI.Label(new Rect(ox + ax * s, oy + ay * s, 90f * s, 10f * s), text, LpUi.Art8);
        }

        private void LabelR(float ox, float oy, float s, float ax, float ay, string text)
        {
            GUI.Label(new Rect(ox + (ax - 60f) * s, oy + ay * s, 60f * s, 10f * s), text, LpUi.Art8Right);
        }

        private void LabelWhite(float ox, float oy, float s, float ax, float ay, string text)
        {
            GUI.Label(new Rect(ox + ax * s, oy + ay * s, 60f * s, 10f * s), text, LpUi.Art8White);
        }

        private void HexBox(float ox, float oy, float s, float ax, float ay, string hex)
        {
            Rect r = new Rect(ox + ax * s, oy + ay * s, 17f * s, 8f * s);
            LpSkin.Fill(r, Color.white);
            GUI.Label(r, hex, LpUi.Art8Center);
        }

        private void LampDot(float ox, float oy, float s, float ax, float ay, bool on, Color onColor)
        {
            float d = 5f * s;
            if (on) LpSkin.Fill(new Rect(ox + ax * s, oy + ay * s, d, d), onColor);
            else LpSkin.Fill(new Rect(ox + ax * s, oy + ay * s, d, d), Color.black);
        }

        private void RadioDot(float ox, float oy, float s, float ax, float ay, Color ring, Color dot)
        {
            float d = 5f * s;
            float x = ox + ax * s, y = oy + ay * s;
            // ring
            LpSkin.Fill(new Rect(x, y, d, 1f * s), ring);
            LpSkin.Fill(new Rect(x, y + d - 1f * s, d, 1f * s), ring);
            LpSkin.Fill(new Rect(x, y, 1f * s, d), ring);
            LpSkin.Fill(new Rect(x + d - 1f * s, y, 1f * s, d), ring);
            // center dot
            LpSkin.Fill(new Rect(x + 1.5f * s, y + 1.5f * s, 2f * s, 2f * s), dot);
        }
    }
}