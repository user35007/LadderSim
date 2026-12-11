// SiloCanvas: draws the original silo process artwork (shipped doc GIF, cleaned)
// plus the live dynamics: moving/filling box, fill stream, panel lamps, prox flash, motor.
// Artwork space is 240x180; overlays are positioned in that space and scaled.
using UnityEngine;
using LadderSim.Engine;
using LadderSim.Sim;

namespace LadderSim.Unity
{
    public class SiloCanvas
    {
        private const float ArtW = 240f;
        private const float ArtH = 180f;

        private Texture2D _art;

        public double Time;

        public void EnsureArt()
        {
            if (_art == null) _art = LpSkin.LoadPoint("sim/silo");
        }

        public void Draw(Rect content, SiloSim sim, PlcMemory mem)
        {
            LpSkin.Fill(content, LpSkin.SimPurple);
            EnsureArt();

            float margin = 16f;
            float scale = Mathf.Min((content.width - margin * 2) / ArtW, (content.height - margin * 2) / ArtH);
            if (_art == null || scale <= 0) return;
            float dw = ArtW * scale, dh = ArtH * scale;
            float ox = content.x + (content.width - dw) / 2;
            float oy = content.y + (content.height - dh) / 2;

            GUI.DrawTexture(new Rect(ox, oy, dw, dh), _art, ScaleMode.StretchToFill);

            if (sim == null) return;

            // conveyor tread marks scroll with the belt while the motor runs
            float beltL = 14f, beltR = 232f, beltT = 123f, beltB = 132f;
            float spacing = 8f;
            float off = (float)(sim.BeltOffset * 218.0) % spacing;
            Color tread = new Color32(0x90, 0x10, 0x10, 0xFF);
            for (float tx = beltL + off; tx < beltR - 1f; tx += spacing)
            {
                LpSkin.Fill(new Rect(ox + tx * scale, oy + beltT * scale, 2f * scale, (beltB - beltT) * scale), tread);
            }

            // moving box on the conveyor (artwork coords)
            float boxLeft = 16f + (float)sim.BoxPosition * 190f;
            float boxTop = 108f;
            float boxW = 36f;
            float boxH = 24f;
            DrawBox(ox, oy, scale, boxLeft, boxTop, boxW, boxH, (float)sim.FillLevel);

            // animated fill stream from the nozzle while the valve is open over a box
            if (sim.ValveOn && sim.ProxSwitch)
            {
                float sx = ox + 137f * scale;
                float sy0 = oy + 100f * scale;
                float sy1 = oy + boxTop * scale;
                float phase = (float)(Time * 40.0) % 8f;
                for (float dy = phase - 8f; dy < sy1 - sy0; dy += 8f)
                {
                    float y = sy0 + dy;
                    float h = Mathf.Min(4f * scale, sy1 - y);
                    if (h > 0f) LpSkin.Fill(new Rect(sx, y, 2 * scale, h), new Color32(0xE8, 0xC8, 0x90, 0xFF));
                }
            }

            // panel lamps: RUN / FILL / FULL over the artwork's dark circles
            DrawLampDot(ox, oy, scale, 19f, 29f, mem.GetBit(SlcAddress.Parse("O:2/2")), new Color32(0x00, 0xE0, 0x00, 0xFF));
            DrawLampDot(ox, oy, scale, 19f, 39f, mem.GetBit(SlcAddress.Parse("O:2/3")), new Color32(0xFF, 0xE0, 0x00, 0xFF));
            DrawLampDot(ox, oy, scale, 19f, 49f, mem.GetBit(SlcAddress.Parse("O:2/4")), new Color32(0xFF, 0x20, 0x20, 0xFF));

            // prox sensor flash when a box sits in the fill area
            if (sim.ProxSwitch)
            {
                LpSkin.Fill(new Rect(ox + 155f * scale, oy + 145f * scale, 5f * scale, 10f * scale), new Color32(0xFF, 0xE0, 0x00, 0xFF));
            }

            // motor running dot
            if (mem.GetBit(SlcAddress.Parse("O:2/0")))
            {
                LpSkin.Fill(new Rect(ox + 206f * scale, oy + 158f * scale, 4f * scale, 4f * scale), Color.white);
            }
        }

        private void DrawBox(float ox, float oy, float scale, float x, float y, float w, float h, float fill)
        {
            float sx = ox + x * scale;
            float sy = oy + y * scale;
            float sw = w * scale;
            float sh = h * scale;
            // body
            LpSkin.Fill(new Rect(sx, sy, sw, sh), new Color32(0x00, 0xE0, 0x00, 0xFF));
            // left cyan edge
            LpSkin.Fill(new Rect(sx, sy, 2f * scale, sh), new Color32(0x00, 0xE0, 0xE0, 0xFF));
            // serrated yellow top
            for (int i = 0; i < 9; i++)
            {
                LpSkin.Fill(new Rect(sx + (i * 2) * scale, sy, 1f * scale, 2f * scale), new Color32(0xE0, 0xE0, 0x00, 0xFF));
            }
            // fill material from the bottom
            if (fill > 0.01f)
            {
                float fh = (sh - 2f * scale) * Mathf.Clamp01(fill);
                LpSkin.Fill(new Rect(sx + 2f * scale, sy + sh - fh, sw - 4f * scale, fh), new Color32(0xC8, 0x96, 0x32, 0xFF));
            }
        }

        private void DrawLampDot(float ox, float oy, float scale, float ax, float ay, bool on, Color onColor)
        {
            float sx = ox + ax * scale;
            float sy = oy + ay * scale;
            float d = 6f * scale;
            if (on)
            {
                LpSkin.Fill(new Rect(sx, sy, d, d), onColor);
            }
            else
            {
                LpSkin.Fill(new Rect(sx, sy, d, d), Color.black);
            }
        }
    }
}