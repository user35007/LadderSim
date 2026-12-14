// Ladder program model: instructions, rungs, files, symbol table, data-table initial values.
// Pure C# (no UnityEngine).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace LadderSim.Engine
{
    public class LadderInstruction
    {
        public string Mnemonic = "";     // upper-case, e.g. XIC, OTE, TIM, CTU, CMP
        public string Operand = "";      // raw operand text (for round-trip)

        public SlcAddress Address;
        public bool HasAddress;

        public int BranchLevel;          // BST/NXB/BND level (informational)

        public int Preset;               // TIM/RTO/TOF/CTU/CTD preset
        public bool HasPreset;
        public double TimeBaseSeconds = 0.1;
        public bool HasTimeBase;

        // CMP / LIM
        public string OpA = "";          // address or immediate
        public string OpB = "";
        public int Mode;                 // compare/limit mode code

        // JMP / LBL / JSR
        public int Target;               // label or subroutine number

        public LadderInstruction() { }

        public LadderInstruction(string mnemonic, string operand)
        {
            Mnemonic = mnemonic == null ? "" : mnemonic.ToUpperInvariant();
            Operand = operand ?? "";
            PopulateOperands();
        }

        public string ToToken()
        {
            if (Operand == null || Operand.Length == 0) return Mnemonic;
            return Mnemonic + "," + Operand;
        }

        // Parse the operand text into typed fields based on the mnemonic.
        // Shared by the constructor and the .rsl codec so every construction path populates identically.
        public void PopulateOperands()
        {
            string operand = Operand ?? "";
            switch (Mnemonic)
            {
                case "XIC": case "XIO": case "OTE": case "OTL": case "OTU":
                    {
                        SlcAddress a;
                        if (SlcAddress.TryParse(operand, out a)) { Address = a; HasAddress = true; }
                        break;
                    }
                case "BST": case "NXB": case "BND":
                    {
                        int lvl;
                        if (int.TryParse(operand, NumberStyles.Integer, CultureInfo.InvariantCulture, out lvl)) BranchLevel = lvl;
                        break;
                    }
                case "END":
                    {
                        int n;
                        if (int.TryParse(operand, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) Target = n;
                        break;
                    }
                case "TIM": case "RTO": case "TOF":
                    {
                        string[] parts = operand.Split('/');
                        SlcAddress a;
                        if (parts.Length > 0 && SlcAddress.TryParse(parts[0], out a)) { Address = a; HasAddress = true; }
                        if (parts.Length > 1) { int p; if (int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out p)) { Preset = p; HasPreset = true; } }
                        if (parts.Length > 2) { double tb; if (double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out tb)) { TimeBaseSeconds = tb; HasTimeBase = true; } }
                        break;
                    }
                case "CTU": case "CTD":
                    {
                        string[] parts = operand.Split('/');
                        SlcAddress a;
                        if (parts.Length > 0 && SlcAddress.TryParse(parts[0], out a)) { Address = a; HasAddress = true; }
                        if (parts.Length > 1) { int p; if (int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out p)) { Preset = p; HasPreset = true; } }
                        break;
                    }
                case "RES":
                    {
                        SlcAddress a;
                        if (SlcAddress.TryParse(operand, out a)) { Address = a; HasAddress = true; }
                        break;
                    }
                case "CMP":
                    {
                        string[] parts = operand.Split('/');
                        if (parts.Length > 0) OpA = parts[0];
                        if (parts.Length > 1) OpB = parts[1];
                        if (parts.Length > 2) { int m; if (int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out m)) Mode = m; }
                        break;
                    }
                case "EQU": case "NEQ": case "LES": case "LEQ": case "GRT": case "GEQ":
                    {
                        // the six named compare instructions the 1.87 editor
                        // offers; same operand form as CMP (A/B), fixed mode
                        Mode = Mnemonic == "LES" ? 0 : Mnemonic == "LEQ" ? 1 :
                               Mnemonic == "EQU" ? 2 : Mnemonic == "GEQ" ? 3 :
                               Mnemonic == "GRT" ? 4 : 5;
                        string[] parts = operand.Split('/');
                        if (parts.Length > 0) OpA = parts[0];
                        if (parts.Length > 1) OpB = parts[1];
                        break;
                    }
                case "TOD":
                    {
                        string[] parts = operand.Split('/');
                        if (parts.Length > 0) OpA = parts[0];
                        if (parts.Length > 1) OpB = parts[1];
                        break;
                    }
                case "LIM":
                    {
                        string[] parts = operand.Split('/');
                        if (parts.Length > 0) { SlcAddress a; if (SlcAddress.TryParse(parts[0], out a)) { Address = a; HasAddress = true; } }
                        if (parts.Length > 1) OpA = parts[1];
                        if (parts.Length > 2) OpB = parts[2];
                        if (parts.Length > 3) { int m; if (int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out m)) Mode = m; }
                        break;
                    }
                case "MCR":
                    {
                        SlcAddress a;
                        if (SlcAddress.TryParse(operand, out a)) { Address = a; HasAddress = true; }
                        break;
                    }
                case "JMP": case "LBL": case "JSR":
                    {
                        int n;
                        if (int.TryParse(operand, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) Target = n;
                        else { SlcAddress a; if (SlcAddress.TryParse(operand, out a)) { Address = a; HasAddress = true; Target = a.Element; } }
                        break;
                    }
                default:
                    {
                        SlcAddress a;
                        if (SlcAddress.TryParse(operand, out a)) { Address = a; HasAddress = true; }
                    }
                    break;
            }
        }
    }

    public class LadderRung
    {
        public int Number;
        public readonly List<LadderInstruction> Instructions = new List<LadderInstruction>();
        public string Comment = "";

        public void Add(LadderInstruction instr) { Instructions.Add(instr); }
    }

    public class LadderFile
    {
        public string Name = "";         // "LAD 2", "SBR 3:"
        public bool IsSubroutine;        // true for SBR files
        public int SubNumber;            // subroutine number when IsSubroutine
        public readonly List<LadderRung> Rungs = new List<LadderRung>();
    }

    public class SymbolTable
    {
        // address-text -> name  (and reverse)
        private readonly Dictionary<string, string> _byAddr = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public void Set(string addressText, string name)
        {
            if (string.IsNullOrEmpty(addressText)) return;
            addressText = addressText.Trim();
            name = (name ?? "").Trim();
            _byAddr[addressText] = name;
            if (name.Length > 0) _byName[name] = addressText;
        }

        public string GetName(string addressText)
        {
            string n;
            if (addressText != null && _byAddr.TryGetValue(addressText.Trim(), out n)) return n;
            return null;
        }

        public string GetAddress(string name)
        {
            string a;
            if (name != null && _byName.TryGetValue(name.Trim(), out a)) return a;
            return null;
        }

        public IEnumerable<KeyValuePair<string, string>> ByAddress { get { return _byAddr; } }
        public int Count { get { return _byAddr.Count; } }
        public void Clear() { _byAddr.Clear(); _byName.Clear(); }
    }

    public class LadderProgram
    {
        public readonly List<LadderFile> Files = new List<LadderFile>();
        public readonly SymbolTable Symbols = new SymbolTable();

        // Data-table initial values (BTBL/NTBL/FTBL), preserved for round-trip.
        public readonly List<int> Btbl = new List<int>();
        public readonly List<int> Ntbl = new List<int>();
        public readonly List<int> Ftbl = new List<int>();

        public LadderFile MainFile
        {
            get
            {
                foreach (LadderFile f in Files)
                {
                    if (!f.IsSubroutine) return f;
                }
                return null;
            }
        }

        public LadderFile GetSubroutine(int number)
        {
            foreach (LadderFile f in Files)
            {
                if (f.IsSubroutine && f.SubNumber == number) return f;
            }
            return null;
        }

        public LadderFile GetOrCreateSubroutine(int number)
        {
            LadderFile existing = GetSubroutine(number);
            if (existing != null) return existing;
            LadderFile f = new LadderFile();
            f.IsSubroutine = true;
            f.SubNumber = number;
            f.Name = "SBR " + number.ToString(CultureInfo.InvariantCulture) + ":";
            Files.Add(f);
            return f;
        }

        public void Clear()
        {
            Files.Clear();
            Symbols.Clear();
            Btbl.Clear(); Ntbl.Clear(); Ftbl.Clear();
        }
    }
}