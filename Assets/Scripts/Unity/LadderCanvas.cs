// LadderCanvas: graphical ladder-logic renderer in LogixPro style.
// White canvas, pure-blue logic lines, ] [ contacts with address above,
// tan symbol tags below, lens coils, branch rails, D3 rung numbers, <END> at right rail.
using System.Collections.Generic;
using UnityEngine;
using LadderSim.Engine;

namespace LadderSim.Unity
{
    public class LadderCanvas
    {
        public const int RungH = 56;
        public const int BranchDrop = 30;
        // measured off the original: rails at canvas-relative 49 and width-10,
        // wire 21 rows into the 56-row rung slot
        private const float RailX = 49f;
        private const int WireOff = 21;

        private Texture2D _s000;
        private Texture2D _sEnd;

        public void EnsureStamps()
        {
            if (_s000 == null)
            {
                _s000 = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                _s000.LoadImage(System.Convert.FromBase64String(RungStampData.B64_000));
                _s000.filterMode = FilterMode.Point;
                _s000.hideFlags = HideFlags.DontSave;
                _sEnd = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                _sEnd.LoadImage(System.Convert.FromBase64String(RungStampData.B64_END));
                _sEnd.filterMode = FilterMode.Point;
                _sEnd.hideFlags = HideFlags.DontSave;
            }
        }

        private class BranchFrame
        {
            public float NodeX;
            public float Row;
            public float Cursor;
            public bool HorizontalDrawn;
        }

        public float ScrollY;

        // ---- editor support ----
        // element hit boxes recorded during each draw pass (canvas-space);
        // MainApp hit-tests clicks against them the same/next frame.
        public class HitRect
        {
            public Rect R;
            public int Rung;
            public int Instr;
        }

        public List<HitRect> Hits = new List<HitRect>();
        public int SelRung = -1;
        public int SelInstr = -1;

        public float ContentHeight(LadderFile f)
        {
            if (f == null) return RungH;
            return f.Rungs.Count * RungH;
        }

        public void Draw(Rect content, LadderFile file, PlcMemory mem, SymbolTable sym)
        {
            LpSkin.Fill(content, LpSkin.LadderWhite);
            Hits.Clear();
            if (file == null) return;
            EnsureStamps();

            // clamp scroll to real content extent
            float maxScroll = Mathf.Max(0f, file.Rungs.Count * RungH - content.height);
            if (ScrollY > maxScroll) ScrollY = maxScroll;
            if (ScrollY < 0f) ScrollY = 0f;

            float rightRail = content.width - 10f;

            for (int i = 0; i < file.Rungs.Count; i++)
            {
                float slotTop = -ScrollY + i * RungH;
                if (slotTop + RungH < 0 || slotTop > content.height) continue;

                LadderRung rung = file.Rungs[i];
                float wireY = slotTop + WireOff;

                // selected-rung highlight: pale band across the slot
                if (i == SelRung)
                    LpSkin.Fill(new Rect(RailX - 8f, slotTop + 1f, rightRail - RailX + 16f, RungH - 2f), new Color32(0xDC, 0xEA, 0xF8, 0xFF));

                // rails exist only around rungs that exist
                LpSkin.VLine(RailX, slotTop, RungH, LpSkin.LogicBlue);
                LpSkin.VLine(rightRail, slotTop, RungH, LpSkin.LogicBlue);
                LpSkin.HLine(RailX, wireY, rightRail - RailX, LpSkin.LogicBlue);

                DrawRung(file, rung, mem, sym, wireY, rightRail, i);

                // stamps last: rung address at left, (END) block at right rail
                GUI.DrawTexture(new Rect(13f, wireY - 5f, _s000.width, _s000.height), _s000, ScaleMode.StretchToFill);
                GUI.DrawTexture(new Rect(rightRail - 62f, wireY - 7f, _sEnd.width, _sEnd.height), _sEnd, ScaleMode.StretchToFill);
            }
        }

        private void DrawRung(LadderFile file, LadderRung rung, PlcMemory mem, SymbolTable sym, float mainY, float rightRail, int rungIndex)
        {
            List<BranchFrame> stack = new List<BranchFrame>();
            float mainCursor = RailX + 14;
            _inBranch = false;

            for (int ii = 0; ii < rung.Instructions.Count; ii++)
            {
                LadderInstruction instr = rung.Instructions[ii];
                string m = instr.Mnemonic;
                if (m == "BST")
                {
                    BranchFrame f = new BranchFrame();
                    f.NodeX = mainCursor;
                    f.Row = mainY + BranchDrop;
                    f.Cursor = mainCursor + 18;
                    stack.Add(f);
                }
                else if (m == "NXB")
                {
                    // elements between NXB and BND draw on the branch row
                    _inBranch = true;
                    if (stack.Count > 0) stack[stack.Count - 1].HorizontalDrawn = false;
                }
                else if (m == "BND")
                {
                    _inBranch = false;
                    if (stack.Count > 0)
                    {
                        BranchFrame f = stack[stack.Count - 1];
                        stack.RemoveAt(stack.Count - 1);
                        float mergeX = Mathf.Max(mainCursor, f.Cursor);
                        // branch segment: horizontal on branch row + verticals at node and merge
                        LpSkin.HLine(f.NodeX, f.Row, mergeX - f.NodeX, LpSkin.LogicBlue);
                        LpSkin.VLine(f.NodeX, mainY, f.Row - mainY, LpSkin.LogicBlue);
                        LpSkin.VLine(mergeX, mainY, f.Row - mainY, LpSkin.LogicBlue);
                        mainCursor = mergeX + 6;
                    }
                }
                else if (m == "END")
                {
                    // the (END) block is a pixel stamp drawn over the wire
                }
                else
                {
                    // element on the active row
                    float row = mainY;
                    float cursor;
                    if (stack.Count > 0 && _inBranch)
                    {
                        BranchFrame f = stack[stack.Count - 1];
                        row = f.Row;
                        cursor = f.Cursor;
                        if (!f.HorizontalDrawn)
                        {
                            LpSkin.HLine(f.NodeX, row, cursor - f.NodeX, LpSkin.LogicBlue);
                            f.HorizontalDrawn = true;
                        }
                    }
                    else
                    {
                        cursor = mainCursor;
                    }
                    cursor = DrawElement(instr, mem, sym, cursor, row, rungIndex, ii);
                    if (stack.Count > 0) stack[stack.Count - 1].Cursor = cursor;
                    else mainCursor = cursor;
                }
            }
        }

        private bool _inBranch;

        private float DrawElement(LadderInstruction instr, PlcMemory mem, SymbolTable sym, float x, float row, int rungIndex, int instrIndex)
        {
            string m = instr.Mnemonic;
            string addrText = instr.HasAddress ? instr.Address.ToText() : "";
            string tag = "";
            if (sym != null && instr.HasAddress)
            {
                string n = sym.GetName(instr.Address.ToText());
                if (n != null) tag = n;
            }

            bool isContact = m == "XIC" || m == "XIO";
            bool isCoil = m == "OTE" || m == "OTL" || m == "OTU";
            bool isBlock = m == "TIM" || m == "RTO" || m == "TOF" || m == "CTU" || m == "CTD" || m == "CMP" || m == "LIM" ||
                m == "EQU" || m == "NEQ" || m == "LES" || m == "LEQ" || m == "GRT" || m == "GEQ";
            float symW;
            if (isContact) symW = 22;
            else if (isCoil) symW = 19;
            else if (isBlock) symW = 42;
            else symW = 19;

            // editor support: selection backdrop first (under the symbol),
            // then the hit box for click testing
            if (rungIndex == SelRung && instrIndex == SelInstr)
                LpSkin.Fill(new Rect(x - 3f, row - 14f, symW + 8f, 32f), new Color32(0xFF, 0xF4, 0xD4, 0xFF));
            HitRect h = new HitRect();
            h.R = new Rect(x - 2f, row - 13f, symW + 6f, 30f);
            h.Rung = rungIndex;
            h.Instr = instrIndex;
            Hits.Add(h);

            if (isContact) DrawContact(x, row, m == "XIO");
            else if (isCoil) DrawCoil(x, row, mem, instr);
            else if (isBlock) DrawBlock(x, row, m, instr);

            float tagW = tag.Length * 6 + 8;
            float advance = Mathf.Max(symW, tagW) + 12;

            if (tag.Length > 0) DrawTag(x + symW / 2 - tagW / 2, row, tag);
            return x + advance;
        }

        private void DrawContact(float x, float y, bool inverted)
        {
            // lead lines
            LpSkin.HLine(x, y, 6, LpSkin.LogicBlue);
            LpSkin.HLine(x + 16, y, 6, LpSkin.LogicBlue);
            // ] and [ brackets
            LpSkin.VLine(x + 6, y - 5, 10, LpSkin.LogicBlue);
            LpSkin.HLine(x + 6, y - 5, 3, LpSkin.LogicBlue);
            LpSkin.HLine(x + 6, y + 4, 3, LpSkin.LogicBlue);
            LpSkin.VLine(x + 13, y - 5, 10, LpSkin.LogicBlue);
            LpSkin.HLine(x + 10, y - 5, 3, LpSkin.LogicBlue);
            LpSkin.HLine(x + 10, y + 4, 3, LpSkin.LogicBlue);
            if (inverted)
            {
                for (int i = 0; i < 8; i++)
                    LpSkin.Fill(new Rect(x + 7 + i, y + 3 - i, 1, 1), LpSkin.LogicBlue);
            }
        }

        private void DrawCoil(float x, float y, PlcMemory mem, LadderInstruction instr)
        {
            bool on = instr.HasAddress && mem.GetBit(instr.Address);
            LpSkin.HLine(x, y, 5, LpSkin.LogicBlue);
            LpSkin.HLine(x + 14, y, 5, LpSkin.LogicBlue);
            // lens (ellipse) outline; filled solid when energized
            float cx = x + 9.5f;
            for (int i = 0; i < 8; i++)
            {
                float t = (i - 3.5f) / 4.5f;
                float hw = Mathf.RoundToInt(4f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)));
                float py = y - 4f + i;
                LpSkin.Fill(new Rect(cx - hw, py, 1, 1), LpSkin.LogicBlue);
                LpSkin.Fill(new Rect(cx + hw, py, 1, 1), LpSkin.LogicBlue);
                if (on) LpSkin.Fill(new Rect(cx - hw + 1, py, hw * 2 - 1, 1), LpSkin.LogicBlue);
            }
        }

        private void DrawBlock(float x, float y, string m, LadderInstruction instr)
        {
            LpSkin.HLine(x, y, 6, LpSkin.LogicBlue);
            Rect b = new Rect(x + 6, y - 10, 36, 20);
            LpSkin.Fill(b, LpSkin.LadderWhite);
            LpSkin.HLine(b.x, b.y, b.width, LpSkin.LogicBlue);
            LpSkin.HLine(b.x, b.yMax - 1, b.width, LpSkin.LogicBlue);
            LpSkin.VLine(b.x, b.y, b.height, LpSkin.LogicBlue);
            LpSkin.VLine(b.xMax - 1, b.y, b.height, LpSkin.LogicBlue);
            GUI.Label(new Rect(b.x, b.y + 4, b.width, 12), m, LpUi.Blue10);
        }

        private void DrawTag(float x, float y, string tag)
        {
            float w = tag.Length * 6 + 8;
            Rect r = new Rect(x, y + 6, w, 14);
            LpSkin.Fill(r, LpSkin.TagTan);
            GUI.Label(r, tag, LpUi.Tag10);
        }
    }
}