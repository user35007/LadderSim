// DoorCanvas: draws the original door process artwork (shipped doc GIF) plus the
// live overlays the original app paints on top: painted patches over the GIF's
// garbled baked text, crisp I/O labels, the control panel, lamp indicators, the
// sliding door, the machine row with the Input/Output word display, and the
// sliding door.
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
        private const float OpenL = 78f, OpenT = 44.25f, OpenR = 180f, OpenB = 124.1f;

        private static readonly Color Wall = new Color32(0xFF, 0xFF, 0xCC, 0xFF);
        private static readonly Color Tan = new Color32(0xAD, 0xA9, 0x90, 0xFF);
        private static readonly Color PanelBeige = new Color32(0xEF, 0xD6, 0xC6, 0xFF);
        private static readonly Color Road = new Color32(0xA0, 0xA0, 0xA4, 0xFF);
        private static readonly Color FrameGrey = new Color32(0x5A, 0x5A, 0x5A, 0xFF);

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

            // The original stretches the 240-wide GIF to 640 client px (8/3)
            // inside the 674px canvas; keep that exact size.
            float scale = Mathf.Min((content.width - 34f) / ArtW, (content.height - 32f) / ArtH);
            if (_art == null || scale <= 0) return;
            float dw = ArtW * scale, dh = ArtH * scale;
            // The original anchors the scene near the top of the child and hides the
            // GIF's fake title strip under the purple background. Anchor offsets
            // measured against the original capture (opening top/left alignment).
            float ox = content.x + (content.width - dw) / 2 + 6f;
            // The original anchors the scene 36px lower than a naive top anchor;
            // measured against the original capture (opening top y=319, machine top y=391).
            float oy = content.y + 24f;

            GUI.DrawTexture(new Rect(ox, oy, dw, dh), _art, ScaleMode.StretchToFill);
            // The GIF's fake title strip is hidden under the purple background.
            Patch(ox, oy, scale, 0f, 0f, ArtW, 11.4f, LpSkin.SimPurple);
            Patch(ox, oy, scale, 0f, 11.4f, ArtW, 4f, Tan);    // extend tan band over GIF menu gap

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
            Patch(ox, oy, scale, 44f, 34f, 28f, 7f, Wall);     // LS1 garble row
            Patch(ox, oy, scale, 193f, 24f, 42f, 10f, Tan);    // MOTOR UP band garble
            Patch(ox, oy, scale, 194f, 49f, 38f, 14f, Wall);   // MOTOR DOWN rows
            Patch(ox, oy, scale, 41f, 126f, 28f, 10f, Road);   // LS2 row
            Patch(ox, oy, scale, 31f, 113f, 26f, 9f, Wall);    // baked garble above LS2
            Patch(ox, oy, scale, 0f, 157f, 38f, 10f, Road);    // baked sign blob, bottom left
            Patch(ox, oy, scale, 193f, 79f, 42f, 22f, Wall);   // baked IN/TX block
            Patch(ox, oy, scale, 67.2f, 58f, 9f, 55f, Wall);   // garble right of panel
            Patch(ox, oy, scale, 2f, 113f, 50f, 13f, Wall);    // hide GIF worker/fire above road
            Patch(ox, oy, scale, 2f, 126f, 50f, 54f, Road);    // hide GIF worker/fire + baked strip on road
            Patch(ox, oy, scale, 0f, 33f, ArtW, 11f, Wall);    // hide baked band/lines between rule and opening
            Patch(ox, oy, scale, 214f, 125.5f, 24f, 4f, Road); // baked black bar right of door
            Patch(ox, oy, scale, 24f, 126f, 52.5f, 53f, Road); // baked slash A (redrawn solid below)
            Patch(ox, oy, scale, 143f, 126f, 36f, 53f, Road);  // baked slash B (redrawn solid below)

            // client-space rules measured off the original: black wall rule with
            // a navy shadow line under it (right of the opening only), and the
            // road top edge at y=501..502
            LpSkin.Fill(new Rect(ox, 254f, 666f - ox, 4f), Wall);
            LpSkin.Fill(new Rect(ox, 254f, 666f - ox, 1f), Color.black);
            LpSkin.Fill(new Rect(508f, 256f, 666f - 508f, 1f), new Color32(0x00, 0x00, 0x2D, 0xFF));
            // road cover strip over the GIF's baked wall/door bottom, then the
            // measured grey+black top edge
            Patch(ox, oy, scale, 0f, 124.9f, ArtW, 4.5f, Road);
            LpSkin.Fill(new Rect(ox, 500f, 666f - ox, 1f), new Color32(0x42, 0x42, 0x42, 0xFF));
            LpSkin.Fill(new Rect(ox, 501f, 666f - ox, 1f), Color.black);

            // door top edge + grey extrusion + side frames, painted by the app
            // over the artwork (rows measured off the original capture)
            float ol = ox + OpenL * scale, orr = ox + OpenR * scale;
            LpSkin.Fill(new Rect(ol - 4f, 273f, orr - ol + 8f, 4f), Color.black);
            LpSkin.Fill(new Rect(ol - 4f, 277f, orr - ol + 8f, 1f), Wall);
            LpSkin.Fill(new Rect(ol - 4f, 278f, orr - ol + 8f, 1f), new Color32(0x80, 0x80, 0x80, 0xFF));
            LpSkin.Fill(new Rect(ol - 4f, 279f, orr - ol + 8f, 2f), new Color32(0x55, 0x55, 0x55, 0xFF));
            LpSkin.Fill(new Rect(ol - 4f, 281f, orr - ol + 8f, 2f), new Color32(0x29, 0x29, 0x29, 0xFF));
            LpSkin.Fill(new Rect(ol - 4f, 283f, orr - ol + 8f, 3f), Color.black);
            LpSkin.Fill(new Rect(ol - 4f, 273f, 4f, 501f - 273f), Color.black);
            LpSkin.Fill(new Rect(orr, 273f, 4f, 501f - 273f), Color.black);

            // solid road slashes the app draws (the GIF's baked diagonals are patched out)
            SolidLine(235f, 502f, 96f, 643f);
            SolidLine(508f, 503f, 413f, 644f);

            // ---- limit switch symbols (app-drawn over the GIF's baked bars) ----
            LimitSwitch(ox, oy, scale, 67.2f, 39.8f);
            LimitSwitch(ox, oy, scale, 67.1f, 114.4f);

            // ---- motor direction indicator widget ----
            MotorWidget(ox, oy, scale, 185.4f, 35.6f);

            // ---- crisp labels ----
            Label(ox, oy, scale, 44f, 31.1f, "LS1  I:1/03");
            LabelC(ox, oy, scale, 215f, 30.7f, "MOTOR UP");
            LabelC(ox, oy, scale, 215f, 35f, "O:2/00");
            LabelC(ox, oy, scale, 215f, 50.8f, "MOTOR DOWN");
            LabelC(ox, oy, scale, 215f, 55.3f, "O:2/01");
            Label(ox, oy, scale, 43f, 125.5f, "LS2  I:1/04");

            // ---- control panel: beige face in a black frame with a grey extruded
            // right side. Measured off the original: black 2px left/top/bottom,
            // face x 90..200, then 1px black + 6px grey on the right. ----
            Rect po = new Rect(ox + 21.4f * scale, oy + 58.7f * scale, 45.5f * scale, 53.8f * scale);
            Rect pf = new Rect(ox + 22.2f * scale, oy + 61f * scale, 41.6f * scale, 49.6f * scale);
            LpSkin.Fill(po, Color.black);
            LpSkin.Fill(pf, PanelBeige);
            LpSkin.Fill(new Rect(ox + 64.2f * scale, oy + 61f * scale, 2.7f * scale, 49.6f * scale), new Color32(0x52, 0x52, 0x52, 0xFF));

            // lamp circles (off = black) + single-line name/address rows
            LampDot(ox, oy, scale, 24.75f, 63.25f, mem.GetBit(SlcAddress.Parse("O:2/2")), new Color32(0xFF, 0xE0, 0x00, 0xFF));
            LampDot(ox, oy, scale, 24.75f, 71.15f, mem.GetBit(SlcAddress.Parse("O:2/3")), new Color32(0x00, 0xE0, 0x00, 0xFF));
            LampDot(ox, oy, scale, 24.75f, 79.15f, mem.GetBit(SlcAddress.Parse("O:2/4")), new Color32(0xFF, 0xE0, 0x00, 0xFF));
            Label(ox, oy, scale, 33.9f, 61.3f, "AJAR O:2/02");
            Label(ox, oy, scale, 33.9f, 69.2f, "OPEN O:2/03");
            Label(ox, oy, scale, 33.9f, 77.2f, "SHUT O:2/04");

            // operator buttons: light column with ringed circles
            Rect bb = new Rect(ox + 23.3f * scale, oy + 89f * scale, 9.1f * scale, 21f * scale);
            LpSkin.Fill(bb, new Color32(0xF2, 0xF2, 0xF2, 0xFF));
            LpSkin.Fill(new Rect(bb.x, bb.y, 0.8f * scale, bb.height), new Color32(0x80, 0x80, 0x80, 0xFF));
            LpSkin.Fill(new Rect(bb.xMax - 0.8f * scale, bb.y, 0.8f * scale, bb.height), new Color32(0x80, 0x80, 0x80, 0xFF));
            RadioDot(ox, oy, scale, 25.35f, 90.65f, 5.5f, new Color32(0x00, 0x00, 0x80, 0xFF), Color.black);
            RadioDot(ox, oy, scale, 25.35f, 96.35f, 5.5f, new Color32(0x00, 0x00, 0x80, 0xFF), Color.black);
            RadioDot(ox, oy, scale, 25.35f, 102.65f, 5.5f, new Color32(0xC0, 0x00, 0x00, 0xFF), new Color32(0xC0, 0x00, 0x00, 0xFF));
            Label(ox, oy, scale, 33.9f, 88.6f, "OPEN I:1/00");
            Label(ox, oy, scale, 33.9f, 94.6f, "CLOSE I:1/01");
            Label(ox, oy, scale, 33.9f, 101.1f, "STOP I:1/02");

            // ---- machine row + Input/Output word display (child space, right) ----
            DrawMachineRow(ox, oy, scale);
            GUI.Label(new Rect(566f, 377f, 40f, 12f), "Input", LpUi.Art8White);
            HexBoxC(598f, 376f, WordHex(mem, "I", 1));
            GUI.Label(new Rect(551f, 400f, 46f, 12f), "Output", LpUi.Art8White);
            HexBoxC(598f, 398f, WordHex(mem, "O", 2));

            // ---- motor indicator flash ----
            if (mem.GetBit(SlcAddress.Parse("O:2/0")))
                LpSkin.Fill(new Rect(ox + 196f * scale, oy + 28f * scale, 7f * scale, 8f * scale), new Color(1f, 1f, 0f, 0.55f));
            if (mem.GetBit(SlcAddress.Parse("O:2/1")))
                LpSkin.Fill(new Rect(ox + 196f * scale, oy + 38f * scale, 7f * scale, 8f * scale), new Color(1f, 1f, 0f, 0.55f));

            // operator buttons are clickable
            if (OnButton != null && Event.current.type == EventType.MouseDown)
            {
                Vector3 mp = Event.current.mousePosition;
                for (int b = 0; b < 3; b++)
                {
                    Rect br = new Rect(ox + 23.3f * scale, oy + (90.5f + b * 6.4f) * scale, 20f * scale, 6.4f * scale);
                    if (br.Contains(mp))
                    {
                        OnButton(b);
                        Event.current.Use();
                        break;
                    }
                }
            }
        }

        // Machine assembly the original paints at the right of the door scene,
        // in client space (measured off the capture): cabinet at 528..553, six
        // modules to 635, terminal module to 654, dark top band with LEDs.
        private static readonly Color[] MachineBody = new Color[]
        {
            new Color32(0x73, 0x84, 0x9C, 0xFF), new Color32(0x94, 0xA5, 0xC6, 0xFF), new Color32(0xA5, 0xA5, 0xC6, 0xFF),
            new Color32(0xA5, 0xB5, 0xC6, 0xFF), new Color32(0xA5, 0xC6, 0xCE, 0xFF), new Color32(0xA5, 0xC6, 0xCE, 0xFF),
            new Color32(0xAD, 0xD6, 0xD6, 0xFF),
        };
        private static readonly float[] MachineX = new float[] { 554f, 567f, 581f, 595f, 608f, 622f, 636f };
        private static readonly float[] MachineW = new float[] { 13f, 14f, 14f, 13f, 14f, 14f, 19f };

        private void DrawMachineRow(float ox, float oy, float s)
        {
            float x0 = 528f, y0 = 358f, y1 = 425f;
            // cabinet column with dark display plates top and bottom
            LpSkin.Fill(new Rect(x0, y0, 26f, y1 - y0), new Color32(0x42, 0x52, 0x63, 0xFF));
            LpSkin.Fill(new Rect(x0 + 1f, y0 + 3f, 16f, 8f), new Color32(0x42, 0x52, 0x4A, 0xFF));
            LpSkin.Fill(new Rect(x0 + 3f, y0 + 56f, 16f, 8f), new Color32(0x31, 0x42, 0x42, 0xFF));
            // module bodies
            for (int i = 0; i < 7; i++)
                LpSkin.Fill(new Rect(MachineX[i], y0, MachineW[i], y1 - y0), MachineBody[i]);
            // dark top band with the three status LEDs
            LpSkin.Fill(new Rect(554f, y0 + 3f, 82f, 13f), new Color32(0x29, 0x29, 0x21, 0xFF));
            LpSkin.Fill(new Rect(598f, y0 + 8f, 5f, 5f), new Color32(0xC0, 0x00, 0x00, 0xFF));
            LpSkin.Fill(new Rect(625f, y0 + 8f, 5f, 5f), new Color32(0x00, 0xC0, 0x00, 0xFF));
            LpSkin.Fill(new Rect(648f, y0 + 6f, 5f, 5f), new Color32(0xC0, 0xC0, 0x00, 0xFF));
            // vertical seams
            for (int i = 0; i < 7; i++)
                LpSkin.Fill(new Rect(MachineX[i] - 1f, y0, 1f, y1 - y0), new Color32(0x29, 0x31, 0x31, 0xFF));
            LpSkin.Fill(new Rect(x0, y0, 1f, y1 - y0), new Color32(0x29, 0x31, 0x31, 0xFF));
            // terminals right of the hex fields
            LpSkin.Fill(new Rect(641f, 378f, 5f, 7f), new Color32(0x32, 0x42, 0x32, 0xFF));
            LpSkin.Fill(new Rect(641f, 399f, 5f, 7f), new Color32(0x52, 0x6B, 0x4A, 0xFF));
            // bottom edge
            LpSkin.Fill(new Rect(x0, y1 - 1f, 127f, 1f), new Color32(0x29, 0x31, 0x31, 0xFF));
        }

        // Motor indicator: black-framed box with red bar, teal up/down arrow
        // cells and a black disc with a green slash (measured off the original).
        private void MotorWidget(float ox, float oy, float s, float bx, float by)
        {
            LpSkin.Fill(new Rect(ox + bx * s, oy + by * s, 19f * s, 10f * s), Color.black);
            LpSkin.Fill(new Rect(ox + (bx + 1f) * s, oy + (by + 1f) * s, 2.5f * s, 8f * s), new Color32(0xA0, 0x00, 0x00, 0xFF));
            LpSkin.Fill(new Rect(ox + (bx + 3.5f) * s, oy + (by + 1f) * s, 5.5f * s, 8f * s), new Color32(0x00, 0x80, 0x80, 0xFF));
            LpSkin.Fill(new Rect(ox + (bx + 5.7f) * s, oy + (by + 3f) * s, 1f * s, 4f * s), Color.white);
            LpSkin.Fill(new Rect(ox + (bx + 5.2f) * s, oy + (by + 3f) * s, 2f * s, 1f * s), Color.white);
            LpSkin.Fill(new Rect(ox + (bx + 5.7f) * s, oy + (by + 2f) * s, 1f * s, 1f * s), Color.white);
            LpSkin.Fill(new Rect(ox + (bx + 9f) * s, oy + (by + 1f) * s, 5.5f * s, 8f * s), new Color32(0x60, 0x80, 0x80, 0xFF));
            LpSkin.Fill(new Rect(ox + (bx + 11.2f) * s, oy + (by + 3f) * s, 1f * s, 4f * s), Color.white);
            LpSkin.Fill(new Rect(ox + (bx + 10.7f) * s, oy + (by + 6f) * s, 2f * s, 1f * s), Color.white);
            LpSkin.Fill(new Rect(ox + (bx + 11.2f) * s, oy + (by + 7f) * s, 1f * s, 1f * s), Color.white);
            LpSkin.Fill(new Rect(ox + (bx + 14.5f) * s, oy + (by + 1f) * s, 3.5f * s, 8f * s), Color.black);
            for (int i = 0; i < 6; i++)
                LpSkin.Fill(new Rect(ox + (bx + 14.8f + i * 0.5f) * s, oy + (by + 7.5f - i * 1.2f) * s, 1f * s, 1.5f * s),
                    new Color32(0x00, 0xE0, 0x00, 0xFF));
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
            return v.ToString("X4") + "H";
        }

        private void Label(float ox, float oy, float s, float ax, float ay, string text)
        {
            GUI.Label(new Rect(ox + ax * s, oy + ay * s, 90f * s, 10f * s), text, LpUi.Art8);
        }

        private void LabelR(float ox, float oy, float s, float ax, float ay, string text)
        {
            GUI.Label(new Rect(ox + (ax - 60f) * s, oy + ay * s, 60f * s, 10f * s), text, LpUi.Art8Right);
        }

        private void LabelS(float ox, float oy, float s, float ax, float ay, string text)
        {
            GUI.Label(new Rect(ox + ax * s, oy + ay * s, 30f * s, 8f * s), text, LpUi.Art7);
        }

        private void LabelSW(float ox, float oy, float s, float ax, float ay, string text)
        {
            GUI.Label(new Rect(ox + ax * s, oy + ay * s, 30f * s, 8f * s), text, LpUi.Art8White);
        }

        private void LabelC(float ox, float oy, float s, float cx, float cy, string text)
        {
            GUI.Label(new Rect(ox + (cx - 40f) * s, oy + (cy - 5f) * s, 80f * s, 10f * s), text, LpUi.Art8Center);
        }

        // Client-space hex display box (42x10 white with black frame).
        private void HexBoxC(float x, float y, string hex)
        {
            Rect r = new Rect(x, y, 42f, 10f);
            LpSkin.Fill(r, Color.white);
            LpSkin.Fill(new Rect(r.x, r.y, r.width, 1f), Color.black);
            LpSkin.Fill(new Rect(r.x, r.yMax - 1f, r.width, 1f), Color.black);
            LpSkin.Fill(new Rect(r.x, r.y, 1f, r.height), Color.black);
            LpSkin.Fill(new Rect(r.xMax - 1f, r.y, 1f, r.height), Color.black);
            GUI.Label(new Rect(r.x + 2f, r.y, r.width - 3f, r.height), hex, LpUi.Art8);
        }

        private void LampDot(float ox, float oy, float s, float ax, float ay, bool on, Color onColor)
        {
            float d = 6.1f * s;
            int td = Mathf.Max(6, (int)(d * 2f));
            GUI.DrawTexture(new Rect(ox + ax * s, oy + ay * s, d, d), on ? LpSkin.Circle(td, onColor) : LpSkin.Circle(td, Color.black));
        }

        private void RadioDot(float ox, float oy, float s, float ax, float ay, float dArt, Color ring, Color dot)
        {
            float d = dArt * s;
            int td = Mathf.Max(6, (int)(d * 2f));
            float x = ox + ax * s, y = oy + ay * s;
            GUI.DrawTexture(new Rect(x, y, d, d), LpSkin.Ring(td, ring));
            GUI.DrawTexture(new Rect(x + d * 0.32f, y + d * 0.32f, d * 0.36f, d * 0.36f), LpSkin.Circle(Mathf.Max(3, (int)(d * 0.72f)), dot));
        }

        // Limit-switch glyph: black box, navy ring, maroon core, stepped right
        // lever ending in a roller. Measured off the original capture.
        private static readonly Color SwitchNavy = new Color32(0x20, 0x20, 0x90, 0xFF);
        private static readonly Color SwitchMaroon = new Color32(0x8C, 0x00, 0x00, 0xFF);

        private void LimitSwitch(float ox, float oy, float s, float bx, float by)
        {
            LpSkin.Fill(new Rect(ox + bx * s, oy + by * s, 5.7f * s, 11f * s), Color.black);
            LpSkin.Fill(new Rect(ox + (bx + 1.1f) * s, oy + (by + 1.1f) * s, 3.6f * s, 8.8f * s), SwitchNavy);
            LpSkin.Fill(new Rect(ox + (bx + 1.9f) * s, oy + (by + 1.9f) * s, 2.2f * s, 7.2f * s), SwitchMaroon);
            LpSkin.Fill(new Rect(ox + (bx + 5.7f) * s, oy + (by + 0.5f) * s, 1f * s, 5f * s), Color.black);
            LpSkin.Fill(new Rect(ox + (bx + 6.2f) * s, oy + (by + 3f) * s, 1.2f * s, 5f * s), Color.black);
            LpSkin.Fill(new Rect(ox + (bx + 6.2f) * s, oy + (by + 8.6f) * s, 1.8f * s, 1.8f * s), Color.black);
            LpSkin.Fill(new Rect(ox + (bx + 6.7f) * s, oy + (by + 9.1f) * s, 0.8f * s, 0.8f * s), Color.white);
        }

        // Solid client-space 1px line (road slash marks).
        private void SolidLine(float x0, float y0, float x1, float y1)
        {
            int steps = Mathf.Max(Mathf.Abs((int)(x1 - x0)), Mathf.Abs((int)(y1 - y0)));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                LpSkin.Fill(new Rect(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), 1.5f, 1.5f), Color.black);
            }
        }

        // 1px-ish diagonal accent (3D corner cuts on the panel frame).
        private void Diag(float ox, float oy, float s, float ax, float ay, float dx, float dy, Color c)
        {
            int steps = Mathf.Max(4, (int)(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 3f));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                LpSkin.Fill(new Rect(ox + (ax + dx * t) * s, oy + (ay + dy * t) * s, 1.4f * s, 1.4f * s), c);
            }
        }
    }
}
