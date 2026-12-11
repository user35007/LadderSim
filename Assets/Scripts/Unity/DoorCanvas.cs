// DoorCanvas: the door process at 1:1 parity. The static scene (artwork, labels,
// panel, machine row, road, truck) is stamped 1:1 from a bitmap captured off
// the original app; only the sliding door, the hex word display, the lamp
// glows and the motor flash are drawn live on top.
using UnityEngine;
using LadderSim.Engine;
using LadderSim.Sim;

namespace LadderSim.Unity
{
    public class DoorCanvas
    {
        // Static scene stamp (client space): the whole view body of the original.
        private Texture2D _scene;

        // Door opening in client space (measured off the original capture).
        private const float OpenX = 238f, OpenY = 288f, OpenW = 271f, OpenH = 210f;

        // 0 = Open, 1 = Close, 2 = Stop; fired on mouse-down over the button rows.
        public System.Action<int> OnButton;

        // The scene stamp carries the startup hex words pixel-exact. Unity's
        // font can't reproduce the blocky display glyphs, so the live overlay
        // only takes over once the operator interacts (startup stays 1:1).
        private bool _interacted;

        public void EnsureArt()
        {
            if (_scene == null)
            {
                // Decode from embedded base64 at runtime: the texture importer
                // block-compresses NPOT textures, which displaces 1px lines
                // and garbled-glyph colors inside 4x4 blocks.
                _scene = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                _scene.LoadImage(System.Convert.FromBase64String(SceneStampData.B64));
                _scene.filterMode = FilterMode.Point;
                _scene.hideFlags = HideFlags.DontSave;
            }
        }

        public void Draw(Rect content, DoorSim sim, PlcMemory mem)
        {
            LpSkin.Fill(content, LpSkin.SimPurple);
            EnsureArt();
            if (_scene == null) return;

            // view.x is already the extraction origin (child x8 + 3px frame = 11)
            GUI.DrawTexture(new Rect(content.x, content.y, _scene.width, _scene.height), _scene, ScaleMode.StretchToFill);

            // ---- sliding door (clipped to the opening); closed door comes
            // from the stamp, so the slide only paints while moving ----
            float pos = sim != null ? (float)sim.Position : 0f;
            if (pos > 0.001f)
            {
                Rect opening = new Rect(OpenX, OpenY, OpenW, OpenH);
                GUI.BeginGroup(opening);
                LpSkin.Fill(new Rect(0, 0, opening.width, opening.height), new Color32(0x20, 0x20, 0x20, 0xFF));
                float doorBottom = opening.height * (1f - pos);
                LpSkin.Fill(new Rect(0, 0, opening.width, doorBottom), new Color32(0x00, 0x80, 0x80, 0xFF));
                if (doorBottom > 1f) LpSkin.Fill(new Rect(0, doorBottom - 1f, opening.width, 1f), new Color32(0x00, 0xB0, 0xB0, 0xFF));
                GUI.EndGroup();
            }

            // ---- live hex word display over the stamped boxes ----
            // The stamp carries the startup words pixel-exact; the live overlay
            // (Unity font) only takes over once the operator interacts.
            if (_interacted)
            {
                HexLive(mem, "I", 1, 599f, 377f);
                HexLive(mem, "O", 2, 599f, 399f);
            }

            // ---- lamp glows over the stamped panel circles ----
            LampGlow(92f, 336f, mem.GetBit(SlcAddress.Parse("O:2/2")), new Color32(0xFF, 0xE0, 0x00, 0xFF));
            LampGlow(92f, 357f, mem.GetBit(SlcAddress.Parse("O:2/3")), new Color32(0x00, 0xE0, 0x00, 0xFF));
            LampGlow(92f, 378f, mem.GetBit(SlcAddress.Parse("O:2/4")), new Color32(0xFF, 0xE0, 0x00, 0xFF));

            // ---- motor indicator flash ----
            if (mem.GetBit(SlcAddress.Parse("O:2/0")))
                LpSkin.Fill(new Rect(554f, 268f, 18f, 20f), new Color(1f, 1f, 0f, 0.55f));
            if (mem.GetBit(SlcAddress.Parse("O:2/1")))
                LpSkin.Fill(new Rect(554f, 288f, 18f, 20f), new Color(1f, 1f, 0f, 0.55f));

            // operator buttons are clickable
            if (OnButton != null && Event.current.type == EventType.MouseDown)
            {
                Vector3 mp = Event.current.mousePosition;
                for (int b = 0; b < 3; b++)
                {
                    Rect br = new Rect(90f, 411f + b * 16f, 22f, 15f);
                    if (br.Contains(mp))
                    {
                        _interacted = true;
                        OnButton(b);
                        Event.current.Use();
                        break;
                    }
                }
            }
        }

        // White field + live hex word inside the stamped display box. The field
        // covers the whole stamped box (bevel included) so a dynamic repaint
        // doesn't ghost the baked glyphs underneath.
        private void HexLive(PlcMemory mem, string file, int word, float x, float y)
        {
            LpSkin.Fill(new Rect(x, y - 1f, 41f, 17f), Color.white);
            GUI.Label(new Rect(x + 2f, y + 3f, 38f, 12f), WordHex(mem, file, word), LpUi.Art8);
        }

        private static int WordValue(PlcMemory mem, string file, int word)
        {
            int v = 0;
            for (int i = 15; i >= 0; i--)
            {
                if (mem.GetBit(SlcAddress.Parse(file + ":" + word + "/" + i))) v |= 1 << i;
            }
            return v;
        }

        private string WordHex(PlcMemory mem, string file, int word)
        {
            return WordValue(mem, file, word).ToString("X4") + "H";
        }

        private void LampGlow(float x, float y, bool on, Color onColor)
        {
            if (!on) return;
            GUI.DrawTexture(new Rect(x, y, 17f, 17f), LpSkin.Circle(34, onColor));
        }
    }
}
