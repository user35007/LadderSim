// RSLogix 500 / LogixPro ASCII (.rsl) codec: parse and write ladder programs.
// Pure C# (no UnityEngine).
//
// Verified against the shipped silo.rsl. Format:
//   FILE,LAD 2            -> start main ladder file
//   FILE,SBR 3:           -> start subroutine file #3
//   SOR,<n> <tok> ... EOR,<n>   -> one rung (tokens space-separated)
//   RCM,<text>            -> comment attached to the previous rung
//   BTBL / NTBL / FTBL    -> data-table initial values (integer per line)
//   SYMBOLS               -> "<address> <name>" lines
//
// Instruction tokens are "MNEMONIC,operand". Operand encodings used here:
//   bit instr (XIC/XIO/OTE/OTL/OTU):  address            e.g. I:1/1
//   branch (BST/NXB/BND):             level int          e.g. 1
//   END:                              rung number
//   timer (TIM/RTO/TOF):              addr/preset/seconds e.g. T4:0/100/0.1
//   counter (CTU/CTD):                addr/preset         e.g. C5:0/10
//   RES:                              addr                e.g. T4:0 or C5:0
//   CMP:                              A/B/mode            (A,B = N7 addr or immediate)
//   LIM:                              addr/low/high/mode
//   MCR:                              control addr (R6:x)
//   JMP/LBL:                          label int (or S:2/x addr)
//   JSR:                              subroutine number
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LadderSim.Engine
{
    public static class RslCodec
    {
        public static LadderProgram Parse(string text)
        {
            LadderProgram program = new LadderProgram();
            if (text == null) return program;

            string[] lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            LadderFile currentFile = null;
            LadderRung currentRung = null;
            TableKind table = TableKind.None;

            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li];
                if (line.Length == 0) continue;
                string trimmed = line.TrimEnd();
                if (trimmed.Length == 0) continue;

                // Section markers
                if (trimmed == "BTBL") { table = TableKind.B; currentRung = null; continue; }
                if (trimmed == "NTBL") { table = TableKind.N; currentRung = null; continue; }
                if (trimmed == "FTBL") { table = TableKind.F; currentRung = null; continue; }
                if (trimmed == "SYMBOLS") { table = TableKind.None; currentRung = null; ParseSymbolsHeader(program); continue; }

                if (table != TableKind.None)
                {
                    int val;
                    if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out val))
                    {
                        if (table == TableKind.B) program.Btbl.Add(val);
                        else if (table == TableKind.N) program.Ntbl.Add(val);
                        else program.Ftbl.Add(val);
                    }
                    continue;
                }

                if (trimmed.StartsWith("FILE,", StringComparison.Ordinal))
                {
                    string name = trimmed.Substring(5).Trim();
                    currentFile = new LadderFile();
                    currentFile.Name = name;
                    if (name.StartsWith("SBR", StringComparison.OrdinalIgnoreCase))
                    {
                        currentFile.IsSubroutine = true;
                        currentFile.SubNumber = ExtractSubNumber(name);
                    }
                    program.Files.Add(currentFile);
                    currentRung = null;
                    continue;
                }

                if (trimmed.StartsWith("RCM,", StringComparison.Ordinal))
                {
                    string comment = trimmed.Substring(4);
                    if (comment.StartsWith(" ", StringComparison.Ordinal)) comment = comment.Substring(1);
                    if (currentRung != null) currentRung.Comment = comment;
                    continue;
                }

                if (trimmed.StartsWith("SOR,", StringComparison.Ordinal))
                {
                    if (currentFile == null)
                    {
                        currentFile = new LadderFile();
                        currentFile.Name = "LAD 2";
                        program.Files.Add(currentFile);
                    }
                    currentRung = new LadderRung();
                    currentFile.Rungs.Add(currentRung);

                    string[] tokens = trimmed.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string tok in tokens)
                    {
                        if (tok.StartsWith("SOR,", StringComparison.Ordinal))
                        {
                            int n;
                            if (int.TryParse(tok.Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                                currentRung.Number = n;
                            continue;
                        }
                        if (tok.StartsWith("EOR,", StringComparison.Ordinal)) { continue; } // end marker
                        if (tok.Length == 0) continue;
                        LadderInstruction instr = ParseInstructionToken(tok);
                        if (instr != null) currentRung.Add(instr);
                    }
                    continue;
                }

                // SYMBOLS body lines: "<address> <name>"
                if (IsSymbolLine(trimmed))
                {
                    ParseSymbolLine(program, trimmed);
                    continue;
                }
            }

            return program;
        }

        private static bool IsSymbolLine(string line)
        {
            // Heuristic: first token looks like an SLC address (contains ':').
            int sp = line.IndexOf(' ');
            string first = sp < 0 ? line : line.Substring(0, sp);
            return first.IndexOf(':') >= 0 && SlcAddress.TryValidate(first);
        }

        private static void ParseSymbolsHeader(LadderProgram program)
        {
            // Marker only; body lines are handled by IsSymbolLine on subsequent iterations.
        }

        private static void ParseSymbolLine(LadderProgram program, string line)
        {
            int sp = line.IndexOf(' ');
            string addrText, name;
            if (sp < 0) { addrText = line; name = ""; }
            else { addrText = line.Substring(0, sp); name = line.Substring(sp + 1); }
            program.Symbols.Set(addrText, name);
        }

        private static int ExtractSubNumber(string sbrName)
        {
            // "SBR 3:" -> 3
            StringBuilder digits = new StringBuilder();
            for (int i = 3; i < sbrName.Length; i++)
            {
                char c = sbrName[i];
                if (c >= '0' && c <= '9') digits.Append(c);
                else if (digits.Length > 0) break;
            }
            int n;
            if (int.TryParse(digits.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
            return 0;
        }

        public static LadderInstruction ParseInstructionToken(string token)
        {
            if (token == null || token.Length == 0) return null;
            string mnemonic, operand;
            int comma = token.IndexOf(',');
            if (comma < 0) { mnemonic = token.ToUpperInvariant(); operand = ""; }
            else { mnemonic = token.Substring(0, comma).ToUpperInvariant(); operand = token.Substring(comma + 1); }

            LadderInstruction instr = new LadderInstruction();
            instr.Mnemonic = mnemonic;
            instr.Operand = operand;

            switch (mnemonic)
            {
                case "XIC": case "XIO": case "OTE": case "OTL": case "OTU":
                    {
                        SlcAddress a;
                        if (SlcAddress.TryParse(operand, out a)) { instr.Address = a; instr.HasAddress = true; }
                        break;
                    }
                case "BST": case "NXB": case "BND":
                    {
                        int lvl;
                        if (int.TryParse(operand, NumberStyles.Integer, CultureInfo.InvariantCulture, out lvl)) instr.BranchLevel = lvl;
                        break;
                    }
                case "END":
                    {
                        int n;
                        if (int.TryParse(operand, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) instr.Target = n;
                        break;
                    }
                case "TIM": case "RTO": case "TOF":
                    {
                        string[] parts = operand.Split('/');
                        SlcAddress a;
                        if (parts.Length > 0 && SlcAddress.TryParse(parts[0], out a)) { instr.Address = a; instr.HasAddress = true; }
                        if (parts.Length > 1) { int p; if (int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out p)) { instr.Preset = p; instr.HasPreset = true; } }
                        if (parts.Length > 2) { double tb; if (double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out tb)) { instr.TimeBaseSeconds = tb; instr.HasTimeBase = true; } }
                        break;
                    }
                case "CTU": case "CTD":
                    {
                        string[] parts = operand.Split('/');
                        SlcAddress a;
                        if (parts.Length > 0 && SlcAddress.TryParse(parts[0], out a)) { instr.Address = a; instr.HasAddress = true; }
                        if (parts.Length > 1) { int p; if (int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out p)) { instr.Preset = p; instr.HasPreset = true; } }
                        break;
                    }
                case "RES":
                    {
                        SlcAddress a;
                        if (SlcAddress.TryParse(operand, out a)) { instr.Address = a; instr.HasAddress = true; }
                        break;
                    }
                case "CMP":
                    {
                        string[] parts = operand.Split('/');
                        if (parts.Length > 0) instr.OpA = parts[0];
                        if (parts.Length > 1) instr.OpB = parts[1];
                        if (parts.Length > 2) { int m; if (int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out m)) instr.Mode = m; }
                        break;
                    }
                case "EQU": case "NEQ": case "LES": case "LEQ": case "GRT": case "GEQ":
                    {
                        instr.Mode = mnemonic == "LES" ? 0 : mnemonic == "LEQ" ? 1 :
                                     mnemonic == "EQU" ? 2 : mnemonic == "GEQ" ? 3 :
                                     mnemonic == "GRT" ? 4 : 5;
                        string[] parts = operand.Split('/');
                        if (parts.Length > 0) instr.OpA = parts[0];
                        if (parts.Length > 1) instr.OpB = parts[1];
                        break;
                    }
                case "LIM":
                    {
                        string[] parts = operand.Split('/');
                        if (parts.Length > 0) { SlcAddress a; if (SlcAddress.TryParse(parts[0], out a)) { instr.Address = a; instr.HasAddress = true; } }
                        if (parts.Length > 1) instr.OpA = parts[1];
                        if (parts.Length > 2) instr.OpB = parts[2];
                        if (parts.Length > 3) { int m; if (int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out m)) instr.Mode = m; }
                        break;
                    }
                case "MCR":
                    {
                        SlcAddress a;
                        if (SlcAddress.TryParse(operand, out a)) { instr.Address = a; instr.HasAddress = true; }
                        break;
                    }
                case "JMP": case "LBL": case "JSR":
                    {
                        int n;
                        if (int.TryParse(operand, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) instr.Target = n;
                        else { SlcAddress a; if (SlcAddress.TryParse(operand, out a)) { instr.Address = a; instr.HasAddress = true; instr.Target = a.Element; } }
                        break;
                    }
                default:
                    // Generic: try to parse operand as an address.
                    {
                        SlcAddress a;
                        if (SlcAddress.TryParse(operand, out a)) { instr.Address = a; instr.HasAddress = true; }
                    }
                    break;
            }

            return instr;
        }

        // ---- Writer ----

        public static string Write(LadderProgram program)
        {
            StringBuilder sb = new StringBuilder();
            foreach (LadderFile file in program.Files)
            {
                sb.Append("FILE,");
                sb.Append(file.Name);
                sb.Append("\n");
                foreach (LadderRung rung in file.Rungs)
                {
                    sb.Append("SOR,");
                    sb.Append(rung.Number.ToString(CultureInfo.InvariantCulture));
                    foreach (LadderInstruction instr in rung.Instructions)
                    {
                        sb.Append(" ");
                        sb.Append(instr.ToToken());
                    }
                    sb.Append(" EOR,");
                    sb.Append(rung.Number.ToString(CultureInfo.InvariantCulture));
                    sb.Append("\n");
                    sb.Append("RCM,");
                    sb.Append(rung.Comment ?? "");
                    sb.Append("\n");
                }
            }

            WriteTable(sb, "BTBL", program.Btbl);
            WriteTable(sb, "NTBL", program.Ntbl);
            WriteTable(sb, "FTBL", program.Ftbl);

            sb.Append("SYMBOLS\n");
            foreach (KeyValuePair<string, string> kv in program.Symbols.ByAddress)
            {
                sb.Append(kv.Key);
                if (!string.IsNullOrEmpty(kv.Value)) { sb.Append(" "); sb.Append(kv.Value); }
                sb.Append("\n");
            }

            return sb.ToString();
        }

        private static void WriteTable(StringBuilder sb, string marker, List<int> values)
        {
            sb.Append(marker).Append("\n");
            foreach (int v in values)
            {
                sb.Append(v.ToString(CultureInfo.InvariantCulture)).Append("\n");
            }
        }

        private enum TableKind { None, B, N, F }
    }
}