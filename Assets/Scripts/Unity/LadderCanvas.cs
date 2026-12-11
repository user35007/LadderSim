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
        public const int RungH = 70;
        public const int BranchDrop = 30;
        private const float RailX = 45f;

        private class BranchFrame
        {
            public float NodeX;
            public float Row;
            public float Cursor;
            public bool HorizontalDrawn;
        }

        public float ScrollY;

        public float ContentHeight(LadderFile f)
        {
            if (f == null) return 100;
            return f.Rungs.Count * RungH + 30f;
        }

        public void Draw(Rect content, LadderFile file, PlcMemory mem, SymbolTable sym)
        {
            LpSkin.Fill(content, LpSkin.LadderWhite);
            if (file == null) return;

            float viewH = content.height;
            float contentH = ContentHeight(file);
            float y0 = 20 - ScrollY;

            // rails
            float rightRail = content.width - 24;
            LpSkin.VLine(RailX, y0 - 10, contentH, LpSkin.LogicBlue);
            LpSkin.VLine(rightRail, y0 - 10, contentH, LpSkin.LogicBlue);

            for (int i = 0; i < file.Rungs.Count; i++)
            {
                LadderRung rung = file.Rungs[i];
                float mainY = y0 + i * RungH;
                if (mainY < content.y - RungH || mainY > content.yMax + RungH) continue;

                GUI.Label(new Rect(4, mainY - 8, 38, 14), rung.Number.ToString("D3"), LpUi.Blue10);

                DrawRung(file, rung, mem, sym, mainY, rightRail);
            }
        }

        private void DrawRung(LadderFile file, LadderRung rung, PlcMemory mem, SymbolTable sym, float mainY, float rightRail)
        {
            // main horizontal rail line for this rung
            LpSkin.HLine(RailX, mainY, rightRail - RailX, LpSkin.LogicBlue);

            List<BranchFrame> stack = new List<BranchFrame>();
            float mainCursor = RailX + 14;
            _inBranch = false;

            foreach (LadderInstruction instr in rung.Instructions)
            {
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
                    GUI.Label(new Rect(rightRail - 46, mainY - 8, 44, 14), "<END>", LpUi.Blue10);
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
                    cursor = DrawElement(instr, mem, sym, cursor, row);
                    if (stack.Count > 0) stack[stack.Count - 1].Cursor = cursor;
                    else mainCursor = cursor;
                }
            }
        }

        private bool _inBranch;

        private float DrawElement(LadderInstruction instr, PlcMemory mem, SymbolTable sym, float x, float row)
        {
            string m = instr.Mnemonic;
            string addrText = instr.HasAddress ? instr.Address.ToText() : "";
            string tag = "";
            if (sym != null && instr.HasAddress)
            {
                string n = sym.GetName(instr.Address.ToText());
                if (n != null) tag = n;
            }

            float symW;
            if (m == "XIC" || m == "XIO")
            {
                DrawContact(x, row, m == "XIO");
                symW = 22;
            }
            else if (m == "OTE" || m == "OTL" || m == "OTU")
            {
                DrawCoil(x, row, mem, instr);
                symW = 19;
            }
            else if (m == "TIM" || m == "RTO" || m == "TOF" || m == "CTU" || m == "CTD" || m == "CMP" || m == "LIM")
            {
                DrawBlock(x, row, m, instr);
                symW = 42;
            }
            else
            {
                symW = 19;
            }

            float tagW = tag.Length * 6 + 8;
            float advance = Mathf.Max(symW, tagW) + 12;

            if (addrText.Length > 0) GUI.Label(new Rect(x + symW / 2 - 20, row - 17, 40, 12), addrText, LpUi.Blue10);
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