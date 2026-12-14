// SLC 500 scan-cycle engine: executes ladder logic against PlcMemory.
// Pure C# (no UnityEngine). Branch model verified against silo.rsl rungs 0-3:
//   BST: push(RLO)            NXB: old=RLO; RLO=pop(); push(old)    BND: RLO = RLO | pop()
using System;
using System.Collections.Generic;

namespace LadderSim.Engine
{
    public enum PlcMode { Program, Run, Fault }

    public sealed class PlcScanner
    {
        public PlcMemory Memory;
        public LadderProgram Program;
        public PlcMode Mode = PlcMode.Run;

        public int ScanCount;
        public double LastScanSeconds;

        private bool _scanDone;
        private bool _firstScanPending = true;
        private int _callDepth;
        private const int MaxCallDepth = 8;
        private bool _mcrActive = true;
        private readonly Dictionary<string, bool> _prevCountInput = new Dictionary<string, bool>();

        public PlcScanner(PlcMemory memory, LadderProgram program)
        {
            Memory = memory;
            Program = program;
        }

        // Run one scan cycle. deltaSeconds advances timer accumulation.
        public void Scan(double deltaSeconds)
        {
            if (Mode != PlcMode.Run) { LastScanSeconds = deltaSeconds; return; }
            _scanDone = false;
            _mcrActive = true;
            _callDepth = 0;

            // S:1/15 First Scan: true for the first scan cycle only.
            if (Memory != null) Memory.SetBit(SlcAddress.Parse("S:1/15"), _firstScanPending);

            LadderFile main = Program != null ? Program.MainFile : null;
            if (main != null) ExecuteFile(main, deltaSeconds);

            _firstScanPending = false;
            ScanCount++;
            LastScanSeconds = deltaSeconds;
        }

        private void ExecuteFile(LadderFile file, double deltaSeconds)
        {
            int i = 0;
            int guard = 0;
            while (i < file.Rungs.Count && !_scanDone)
            {
                if (++guard > 1000000) break; // safety against pathological jump loops
                LadderRung rung = file.Rungs[i];

                bool rlo = true;
                Stack<bool> stack = new Stack<bool>();

                bool doJump = false, doCall = false, doReturn = false;
                int jumpTarget = 0, callTarget = 0;

                foreach (LadderInstruction instr in rung.Instructions)
                {
                    ExecuteInstruction(instr, ref rlo, stack, deltaSeconds,
                        ref doJump, ref doCall, ref doReturn, ref jumpTarget, ref callTarget);

                    if (_scanDone || doJump || doCall || doReturn) break;
                }

                if (_scanDone || doReturn) return;

                if (doCall)
                {
                    LadderFile sub = Program != null ? Program.GetSubroutine(callTarget) : null;
                    if (sub != null && _callDepth < MaxCallDepth)
                    {
                        _callDepth++;
                        ExecuteFile(sub, deltaSeconds);
                        _callDepth--;
                    }
                    // fall through to i++ (continue after JSR)
                }
                else if (doJump)
                {
                    int lbl = FindLabel(file, jumpTarget);
                    if (lbl >= 0) { i = lbl; continue; }
                    // label not found: fall through
                }

                i++;
            }
        }

        private void ExecuteInstruction(LadderInstruction instr, ref bool rlo, Stack<bool> stack,
            double deltaSeconds, ref bool doJump, ref bool doCall, ref bool doReturn,
            ref int jumpTarget, ref int callTarget)
        {
            switch (instr.Mnemonic)
            {
                case "XIC":
                    rlo = rlo && GetBitSafe(instr.Address);
                    break;
                case "XIO":
                    rlo = rlo && !GetBitSafe(instr.Address);
                    break;
                case "OTE":
                    if (_mcrActive) Memory.SetBit(instr.Address, rlo);
                    else Memory.SetBit(instr.Address, false);
                    break;
                case "OTL":
                    if (_mcrActive && rlo) Memory.SetBit(instr.Address, true);
                    break;
                case "OTU":
                    if (_mcrActive && rlo) Memory.SetBit(instr.Address, false);
                    break;

                case "BST":
                    stack.Push(rlo);
                    break;
                case "NXB":
                    {
                        bool old = rlo;
                        if (stack.Count > 0) rlo = stack.Pop();
                        stack.Push(old);
                    }
                    break;
                case "BND":
                    {
                        if (stack.Count > 0) { bool popped = stack.Pop(); rlo = rlo || popped; }
                    }
                    break;

                case "TIM": ExecuteTimer(instr, rlo, deltaSeconds); break;
                case "RTO": ExecuteRetentiveTimer(instr, rlo, deltaSeconds); break;
                case "TOF": ExecuteOffDelayTimer(instr, rlo, deltaSeconds); break;

                case "CTU": ExecuteCountUp(instr, rlo); break;
                case "CTD": ExecuteCountDown(instr, rlo); break;
                case "RES": ExecuteReset(instr); break;

                case "CMP": ExecuteCompare(instr, ref rlo); break;
                case "EQU": case "NEQ": case "LES": case "LEQ": case "GRT": case "GEQ":
                    {
                        int fixedMode = instr.Mnemonic == "LES" ? 0 : instr.Mnemonic == "LEQ" ? 1 :
                                        instr.Mnemonic == "EQU" ? 2 : instr.Mnemonic == "GEQ" ? 3 :
                                        instr.Mnemonic == "GRT" ? 4 : 5;
                        int saved = instr.Mode;
                        instr.Mode = fixedMode;
                        ExecuteCompare(instr, ref rlo);
                        instr.Mode = saved;
                        break;
                    }
                case "LIM": ExecuteLimit(instr, ref rlo); break;
                case "TOD": ExecuteTod(instr); break;

                case "MCR":
                    {
                        _mcrActive = rlo;
                        if (instr.HasAddress) Memory.SetBit(instr.Address, rlo);
                    }
                    break;

                case "END":
                    _scanDone = true;
                    break;
                case "RET":
                    doReturn = true;
                    break;
                case "JMP":
                    if (rlo) { doJump = true; jumpTarget = instr.Target; }
                    break;
                case "JSR":
                    if (rlo) { doCall = true; callTarget = instr.Target; }
                    break;
                case "LBL":
                    // no-op label
                    break;

                default:
                    // Unknown instruction: treat as a no-op continuity pass to avoid breaking the rung.
                    break;
            }
        }

        private bool GetBitSafe(SlcAddress addr)
        {
            if (!addr.IsValid) return false;
            return Memory.GetBit(addr);
        }

        // ---- Timers ----

        private void AccumulateTimer(TimerElement t, double deltaSeconds)
        {
            double tb = t.TimeBaseSeconds;
            if (tb <= 0) tb = 0.1;
            t.AccFrac += deltaSeconds / tb;
            int whole = (int)t.AccFrac;
            if (whole != 0)
            {
                t.AccFrac -= whole;
                t.Accumulated += whole;
                if (t.Accumulated > 32767) t.Accumulated = 32767;
            }
        }

        private void ExecuteTimer(LadderInstruction instr, bool rlo, double deltaSeconds)
        {
            if (!instr.HasAddress) return;
            TimerElement t = Memory.GetTimer(instr.Address.FileNumber, instr.Address.Element);
            if (instr.HasPreset) t.Preset = instr.Preset;
            if (instr.HasTimeBase) t.TimeBaseSeconds = instr.TimeBaseSeconds;

            if (rlo)
            {
                t.En = true;
                if (t.Accumulated < t.Preset)
                {
                    AccumulateTimer(t, deltaSeconds);
                    t.Tt = t.Accumulated < t.Preset;
                }
                else
                {
                    t.Tt = false;
                }
                t.Dn = t.Accumulated >= t.Preset;
            }
            else
            {
                // Non-retentive: reset when enable goes false.
                t.En = false; t.Tt = false; t.Dn = false; t.Accumulated = 0; t.AccFrac = 0;
            }
        }

        private void ExecuteRetentiveTimer(LadderInstruction instr, bool rlo, double deltaSeconds)
        {
            if (!instr.HasAddress) return;
            TimerElement t = Memory.GetTimer(instr.Address.FileNumber, instr.Address.Element);
            if (instr.HasPreset) t.Preset = instr.Preset;
            if (instr.HasTimeBase) t.TimeBaseSeconds = instr.TimeBaseSeconds;

            if (rlo)
            {
                t.En = true;
                if (t.Accumulated < t.Preset)
                {
                    AccumulateTimer(t, deltaSeconds);
                    t.Tt = t.Accumulated < t.Preset;
                }
                else t.Tt = false;
                t.Dn = t.Accumulated >= t.Preset;
            }
            else
            {
                // Retentive: hold accumulated value; enable/timing bits drop.
                t.En = false; t.Tt = false;
                t.Dn = t.Accumulated >= t.Preset;
            }
        }

        private void ExecuteOffDelayTimer(LadderInstruction instr, bool rlo, double deltaSeconds)
        {
            if (!instr.HasAddress) return;
            TimerElement t = Memory.GetTimer(instr.Address.FileNumber, instr.Address.Element);
            if (instr.HasPreset) t.Preset = instr.Preset;
            if (instr.HasTimeBase) t.TimeBaseSeconds = instr.TimeBaseSeconds;

            if (rlo)
            {
                t.En = true; t.Dn = true; t.Tt = false; t.Accumulated = 0; t.AccFrac = 0;
            }
            else
            {
                t.En = false;
                if (t.Dn)
                {
                    AccumulateTimer(t, deltaSeconds);
                    if (t.Accumulated >= t.Preset) { t.Dn = false; t.Tt = false; }
                    else t.Tt = true;
                }
                else t.Tt = false;
            }
        }

        // ---- Counters ----

        private void ExecuteCountUp(LadderInstruction instr, bool rlo)
        {
            if (!instr.HasAddress) return;
            CounterElement c = Memory.GetCounter(instr.Address.FileNumber, instr.Address.Element);
            if (instr.HasPreset) c.Preset = instr.Preset;
            c.Cu = rlo;
            string key = instr.Address.ToText() + "#CU";
            bool prev;
            _prevCountInput.TryGetValue(key, out prev);
            if (rlo && !prev)
            {
                c.Accumulated++;
                if (c.Accumulated > 32767) c.Accumulated = 32767;
            }
            _prevCountInput[key] = rlo;
            c.Dn = c.Accumulated >= c.Preset;
        }

        private void ExecuteCountDown(LadderInstruction instr, bool rlo)
        {
            if (!instr.HasAddress) return;
            CounterElement c = Memory.GetCounter(instr.Address.FileNumber, instr.Address.Element);
            if (instr.HasPreset) c.Preset = instr.Preset;
            c.Cd = rlo;
            string key = instr.Address.ToText() + "#CD";
            bool prev;
            _prevCountInput.TryGetValue(key, out prev);
            if (rlo && !prev)
            {
                c.Accumulated--;
                if (c.Accumulated < -32768) { c.Accumulated = -32768; c.Ov = true; }
            }
            _prevCountInput[key] = rlo;
            c.Dn = c.Accumulated <= 0;
        }

        private void ExecuteReset(LadderInstruction instr)
        {
            if (!instr.HasAddress) return;
            SlcAddress a = instr.Address;
            if (a.FileType == 'T')
            {
                TimerElement t = Memory.GetTimer(a.FileNumber, a.Element);
                t.En = false; t.Tt = false; t.Dn = false; t.Accumulated = 0; t.AccFrac = 0;
            }
            else if (a.FileType == 'C')
            {
                CounterElement c = Memory.GetCounter(a.FileNumber, a.Element);
                c.Accumulated = 0; c.Dn = false; c.Cu = false; c.Cd = false; c.Ov = false;
                _prevCountInput[a.ToText() + "#CU"] = false;
                _prevCountInput[a.ToText() + "#CD"] = false;
            }
        }

        // ---- Compare / Limit ----

        private int ResolveOperand(string op, out bool isAddress)
        {
            isAddress = false;
            if (op == null) return 0;
            op = op.Trim();
            SlcAddress a;
            if (SlcAddress.TryParse(op, out a))
            {
                isAddress = true;
                if (a.FileType == 'N') return Memory.GetInt16(a);
                if (a.Bit >= 0) return Memory.GetBit(a) ? 1 : 0;
                return Memory.GetWord(a);
            }
            int imm;
            if (int.TryParse(op, out imm)) return imm;
            return 0;
        }

        private void ExecuteCompare(LadderInstruction instr, ref bool rlo)
        {
            bool ia, ib;
            int a = ResolveOperand(instr.OpA, out ia);
            int b = ResolveOperand(instr.OpB, out ib);
            bool result;
            switch (instr.Mode)
            {
                case 0: result = a < b; break;   // LT
                case 1: result = a <= b; break;  // LE
                case 2: result = a == b; break;  // EQ
                case 3: result = a >= b; break;  // GE
                case 4: result = a > b; break;   // GT
                case 5: result = a != b; break;  // NE
                default: result = false; break;
            }
            rlo = rlo && result;
        }

        private void ExecuteLimit(LadderInstruction instr, ref bool rlo)
        {
            if (!instr.HasAddress) { rlo = false; return; }
            bool ia;
            int val = ResolveOperand(instr.Address.ToText(), out ia);
            bool il, ih;
            int low = ResolveOperand(instr.OpA, out il);
            int high = ResolveOperand(instr.OpB, out ih);
            bool result = (val >= low && val <= high);
            rlo = rlo && result;
        }

        // TOD: binary source word/counter-acc -> 4-digit BCD destination word.
        private void ExecuteTod(LadderInstruction instr)
        {
            if (instr.OpA.Length == 0 || instr.OpB.Length == 0) return;
            int value = ResolveAccOrWord(instr.OpA);
            SlcAddress dst;
            if (!SlcAddress.TryParse(instr.OpB, out dst)) return;
            if (value < 0) value = 0;
            if (value > 9999) value = 9999;
            int d0 = value / 1000;
            int d1 = (value / 100) % 10;
            int d2 = (value / 10) % 10;
            int d3 = value % 10;
            ushort bcd = (ushort)((d0 << 12) | (d1 << 8) | (d2 << 4) | d3);
            Memory.SetWord(dst, bcd);
        }

        private int ResolveAccOrWord(string op)
        {
            string s = op.Trim();
            int acc = s.IndexOf(".ACC", StringComparison.OrdinalIgnoreCase);
            if (acc > 0)
            {
                string head = s.Substring(0, acc);
                SlcAddress a;
                if (SlcAddress.TryParse(head, out a) && (a.FileType == 'C' || a.FileType == 'T'))
                {
                    if (a.FileType == 'C') return Memory.GetCounter(a.FileNumber, a.Element).Accumulated;
                    return Memory.GetTimer(a.FileNumber, a.Element).Accumulated;
                }
            }
            bool ign;
            return ResolveOperand(s, out ign);
        }

        private int FindLabel(LadderFile file, int target)
        {
            for (int i = 0; i < file.Rungs.Count; i++)
            {
                foreach (LadderInstruction instr in file.Rungs[i].Instructions)
                {
                    if (instr.Mnemonic == "LBL" && instr.Target == target) return i;
                }
            }
            return -1;
        }

        // Clear transient edge-detection state (e.g., on mode change / program load).
        public void ResetTransients()
        {
            _prevCountInput.Clear();
            _scanDone = false;
            _mcrActive = true;
            _callDepth = 0;
        }
    }
}