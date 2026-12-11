// Engine verification harness. Loads the REAL shipped silo.rsl and drives the scan engine
// through the documented silo behavior. Also covers addressing, branch model, timers, counters.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LadderSim.Engine;
using LadderSim.Sim;

namespace LadderSim.Tests
{
    public static class Program
    {
        static int _pass, _fail;
        static readonly List<string> _failures = new List<string>();

        static void Check(bool condition, string label)
        {
            if (condition) { _pass++; Console.WriteLine("  PASS  " + label); }
            else { _fail++; _failures.Add(label); Console.WriteLine("  FAIL  " + label); }
        }

        static void CheckEqual(int actual, int expected, string label)
        {
            Check(actual == expected, label + " (expected " + expected + ", got " + actual + ")");
        }

        public static int Main()
        {
            Console.WriteLine("=== LadderSim engine tests ===");
            TestAddressParsing();
            TestSiloRslParse();
            TestSiloRoundTrip();
            TestSiloBehavior();
            TestTimer();
            TestCounter();
            TestCompare();
            TestSiloPhysicalIntegration();
            TestDoorDemo();

            Console.WriteLine();
            Console.WriteLine("=== RESULT: " + _pass + " passed, " + _fail + " failed ===");
            if (_fail > 0)
            {
                Console.WriteLine("Failures:");
                foreach (string f in _failures) Console.WriteLine("  - " + f);
            }
            return _fail == 0 ? 0 : 1;
        }

        // ---- Address parsing ----
        static void TestAddressParsing()
        {
            Console.WriteLine("[address parsing]");
            SlcAddress a;
            Check(SlcAddress.TryParse("I:1/1", out a) && a.FileType == 'I' && a.Element == 1 && a.Bit == 1, "I:1/1");
            Check(SlcAddress.TryParse("O:2/2", out a) && a.FileType == 'O' && a.Element == 2 && a.Bit == 2, "O:2/2");
            Check(SlcAddress.TryParse("B3:0/5", out a) && a.FileType == 'B' && a.FileNumber == 3 && a.Element == 0 && a.Bit == 5, "B3:0/5");
            Check(SlcAddress.TryParse("N7:0", out a) && a.FileType == 'N' && a.FileNumber == 7 && a.Element == 0 && a.Bit == -1, "N7:0");
            Check(SlcAddress.TryParse("T4:1", out a) && a.FileType == 'T' && a.FileNumber == 4 && a.Element == 1, "T4:1");
            Check(SlcAddress.TryParse("T4:1/DN", out a) && a.BitName == "DN", "T4:1/DN");
            Check(SlcAddress.TryParse("C5:1", out a) && a.FileType == 'C' && a.FileNumber == 5 && a.Element == 1, "C5:1");
            Check(!SlcAddress.TryParse("garbage", out a), "reject garbage");
            // round-trip text
            Check(SlcAddress.Parse("B3:0/5").ToText() == "B3:0/5", "B3:0/5 ToText");
            Check(SlcAddress.Parse("I:1/0").ToText() == "I:1/0", "I:1/0 ToText");
            Check(SlcAddress.Parse("T4:1/DN").ToText() == "T4:1/DN", "T4:1/DN ToText");
        }

        // ---- Parse the real silo.rsl ----
        static LadderProgram LoadSilo()
        {
            string path = @"C:\Program Files (x86)\TheLearningPit\LogixPro\silo.rsl";
            string text = File.ReadAllText(path);
            return RslCodec.Parse(text);
        }

        static void TestSiloRslParse()
        {
            Console.WriteLine("[silo.rsl parse]");
            LadderProgram p = LoadSilo();
            Check(p.Files.Count >= 1, "has files");
            LadderFile main = p.MainFile;
            Check(main != null, "has main file");
            Check(main != null && main.Name == "LAD 2", "main file name = LAD 2 (got " + (main != null ? main.Name : "null") + ")");
            Check(main != null && main.Rungs.Count == 5, "main has 5 rungs (got " + (main != null ? main.Rungs.Count : -1) + ")");

            // Rung 0 instruction count: XIC,BST,XIC,NXB,XIC,BND,OTE = 7
            if (main != null && main.Rungs.Count >= 1)
            {
                LadderRung r0 = main.Rungs[0];
                CheckEqual(r0.Instructions.Count, 7, "rung0 instruction count");
                Check(r0.Instructions[0].Mnemonic == "XIC" && r0.Instructions[0].Address.ToText() == "I:1/1", "rung0 first = XIC I:1/1");
                Check(r0.Instructions[6].Mnemonic == "OTE" && r0.Instructions[6].Address.ToText() == "O:2/2", "rung0 last = OTE O:2/2");
                Check(r0.Comment.Contains("Silo"), "rung0 comment mentions Silo");
            }

            // Symbols
            Check(p.Symbols.Count >= 8, "symbol count >= 8 (got " + p.Symbols.Count + ")");
            Check(p.Symbols.GetName("I:1/0") != null && p.Symbols.GetName("I:1/0").Contains("Start"), "I:1/0 = Start");
            Check(p.Symbols.GetAddress("Motor") == "O:2/0", "symbol Motor -> O:2/0");

            // Subroutines SBR 3..9 present
            Check(p.GetSubroutine(3) != null, "SBR 3 exists");
            Check(p.GetSubroutine(9) != null, "SBR 9 exists");
        }

        static void TestSiloRoundTrip()
        {
            Console.WriteLine("[silo.rsl round-trip]");
            LadderProgram p = LoadSilo();
            string written = RslCodec.Write(p);
            LadderProgram q = RslCodec.Parse(written);
            Check(q.Files.Count == p.Files.Count, "file count preserved");
            Check(q.MainFile.Rungs.Count == p.MainFile.Rungs.Count, "rung count preserved");
            // Verify rung 0 tokens survive
            string r0a = JoinTokens(p.MainFile.Rungs[0]);
            string r0b = JoinTokens(q.MainFile.Rungs[0]);
            Check(r0a == r0b, "rung0 tokens round-trip");
            Check(q.Symbols.Count == p.Symbols.Count, "symbol count preserved");
        }

        static string JoinTokens(LadderRung r)
        {
            StringBuilder sb = new StringBuilder();
            foreach (LadderInstruction i in r.Instructions) { if (sb.Length > 0) sb.Append(" "); sb.Append(i.ToToken()); }
            return sb.ToString();
        }

        // ---- Silo behavior through the scan engine ----
        // I/O: I:1/0 Start(NO), I:1/1 Stop(NC), I:1/3 Prox, I:1/4 Level
        //      O:2/0 Motor, O:2/1 Valve, O:2/2 RunLight, O:2/3 FillLight, O:2/4 FullLight
        static void TestSiloBehavior()
        {
            Console.WriteLine("[silo behavior]");
            LadderProgram p = LoadSilo();
            PlcMemory mem = new PlcMemory();
            PlcScanner plc = new PlcScanner(mem, p);

            // helpers to set the silo inputs
            void setInputs(bool start, bool stop, bool prox, bool level)
            {
                mem.SetBit(SlcAddress.Parse("I:1/0"), start);
                mem.SetBit(SlcAddress.Parse("I:1/1"), stop);
                mem.SetBit(SlcAddress.Parse("I:1/3"), prox);
                mem.SetBit(SlcAddress.Parse("I:1/4"), level);
            }
            Func<string, bool> outBit = (addr) => mem.GetBit(SlcAddress.Parse(addr));

            // 1. Initial: stopped, no box.
            setInputs(start: false, stop: true, prox: false, level: false);
            plc.Scan(0.01);
            Check(!outBit("O:2/2"), "initial RunLight off");
            Check(!outBit("O:2/0"), "initial Motor off");
            Check(!outBit("O:2/4"), "initial FullLight off");

            // 2. Press Start (momentary) -> RunLight latches.
            setInputs(start: true, stop: true, prox: false, level: false);
            plc.Scan(0.01);
            Check(outBit("O:2/2"), "Start press -> RunLight on");
            // Release Start -> seal-in holds RunLight.
            setInputs(start: false, stop: true, prox: false, level: false);
            plc.Scan(0.01);
            Check(outBit("O:2/2"), "Start released -> RunLight held (seal-in)");

            // 3. Motor runs when no box at fill (Prox=0).
            Check(outBit("O:2/0"), "Motor on when no box at fill");

            // 4. Box arrives at fill area (Prox=1), not full.
            setInputs(start: false, stop: true, prox: true, level: false);
            plc.Scan(0.01);
            Check(!outBit("O:2/0"), "Motor stops when box at fill area");
            Check(outBit("O:2/1"), "Fill valve opens when box at fill & not full");
            Check(outBit("O:2/3"), "Fill light on when filling");
            Check(!outBit("O:2/4"), "FullLight still off (not full)");

            // 5. Box becomes full (Level=1).
            setInputs(start: false, stop: true, prox: true, level: true);
            plc.Scan(0.01);
            Check(outBit("O:2/4"), "FullLight latches when level reached");
            Check(!outBit("O:2/1"), "Fill valve closes when full");
            Check(!outBit("O:2/3"), "Fill light off when full");
            // The Motor rung precedes the Full-light rung, so Full propagates to Motor on the next scan.
            plc.Scan(0.01);
            Check(outBit("O:2/0"), "Motor restarts when box full (moves out)");

            // 6. Box leaves fill area (Prox=0) -> FullLight resets, motor runs.
            setInputs(start: false, stop: true, prox: false, level: false);
            plc.Scan(0.01);
            Check(!outBit("O:2/4"), "FullLight resets when box leaves fill area");
            Check(outBit("O:2/0"), "Motor runs after box leaves");

            // 7. Press Stop (NC opens -> I:1/1=0).
            setInputs(start: false, stop: false, prox: false, level: false);
            plc.Scan(0.01);
            Check(!outBit("O:2/2"), "Stop press -> RunLight off");
            Check(!outBit("O:2/0"), "Stop press -> Motor off");
            Check(!outBit("O:2/1"), "Stop press -> Valve off");
        }

        // ---- Timer (TIM on-delay) ----
        static void TestTimer()
        {
            Console.WriteLine("[timer TIM]");
            // Build a program: XIC I:1/0  TIM T4:0/100/0.1   (100 * 0.1s = 10s)
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile(); f.Name = "LAD 2"; p.Files.Add(f);
            LadderRung r = new LadderRung(); r.Number = 0; f.Rungs.Add(r);
            r.Add(new LadderInstruction("XIC", "I:1/0"));
            LadderInstruction tim = RslCodec.ParseInstructionToken("TIM,T4:0/100/0.1");
            r.Add(tim);
            LadderRung r2 = new LadderRung(); r2.Number = 1; f.Rungs.Add(r2);
            r2.Add(new LadderInstruction("XIC", "T4:0/DN"));
            r2.Add(new LadderInstruction("OTE", "O:2/0"));

            PlcMemory mem = new PlcMemory();
            PlcScanner plc = new PlcScanner(mem, p);

            // Enable input off -> timer not enabled.
            mem.SetBit(SlcAddress.Parse("I:1/0"), false);
            plc.Scan(0.1);
            Check(!mem.GetTimer(4, 0).En, "TIM not enabled when input off");
            CheckEqual(mem.GetTimer(4, 0).Accumulated, 0, "TIM AC=0 when off");

            // Enable input on -> accumulates. 100 scans of 0.1s = 10s -> AC reaches 100.
            mem.SetBit(SlcAddress.Parse("I:1/0"), true);
            for (int i = 0; i < 50; i++) plc.Scan(0.1);
            Check(mem.GetTimer(4, 0).En, "TIM enabled when input on");
            Check(mem.GetTimer(4, 0).Tt, "TIM TT true while timing");
            CheckEqual(mem.GetTimer(4, 0).Accumulated, 50, "TIM AC=50 after 50x0.1s");
            Check(!outBitSafe(mem, "O:2/0"), "DN output off before preset");

            for (int i = 0; i < 50; i++) plc.Scan(0.1);
            CheckEqual(mem.GetTimer(4, 0).Accumulated, 100, "TIM AC=100 after 100x0.1s");
            Check(!mem.GetTimer(4, 0).Tt, "TIM TT false when done");
            Check(mem.GetTimer(4, 0).Dn, "TIM DN true at preset");
            Check(outBitSafe(mem, "O:2/0"), "DN output on after preset");

            // Input off -> non-retentive reset.
            mem.SetBit(SlcAddress.Parse("I:1/0"), false);
            plc.Scan(0.1);
            CheckEqual(mem.GetTimer(4, 0).Accumulated, 0, "TIM resets AC when input off");
            Check(!mem.GetTimer(4, 0).Dn, "TIM DN clears when input off");
        }

        // ---- Counter (CTU) ----
        static void TestCounter()
        {
            Console.WriteLine("[counter CTU]");
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile(); f.Name = "LAD 2"; p.Files.Add(f);
            LadderRung r = new LadderRung(); r.Number = 0; f.Rungs.Add(r);
            r.Add(new LadderInstruction("XIC", "I:1/0"));
            r.Add(RslCodec.ParseInstructionToken("CTU,C5:0/10"));
            LadderRung r2 = new LadderRung(); r2.Number = 1; f.Rungs.Add(r2);
            r2.Add(new LadderInstruction("XIC", "C5:0/DN"));
            r2.Add(new LadderInstruction("OTE", "O:2/0"));

            PlcMemory mem = new PlcMemory();
            PlcScanner plc = new PlcScanner(mem, p);

            // 12 rising edges (off->on pulses). Counter should reach 10 and set DN, then clamp.
            mem.SetBit(SlcAddress.Parse("I:1/0"), false);
            plc.Scan(0.01);
            for (int i = 0; i < 12; i++)
            {
                mem.SetBit(SlcAddress.Parse("I:1/0"), true); plc.Scan(0.01);  // rising edge -> count
                mem.SetBit(SlcAddress.Parse("I:1/0"), false); plc.Scan(0.01); // release
            }
            CheckEqual(mem.GetCounter(5, 0).Accumulated, 12, "CTU AC=12 after 12 pulses");
            Check(mem.GetCounter(5, 0).Dn, "CTU DN true at preset 10");
            Check(outBitSafe(mem, "O:2/0"), "CTU DN output on");
        }

        // ---- Compare (CMP) ----
        static void TestCompare()
        {
            Console.WriteLine("[compare CMP]");
            // N7:0 = 5 ; CMP N7:0/N7:1/3 (GE) with N7:1=3 -> true -> OTE O:2/0
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile(); f.Name = "LAD 2"; p.Files.Add(f);
            LadderRung r = new LadderRung(); r.Number = 0; f.Rungs.Add(r);
            r.Add(RslCodec.ParseInstructionToken("CMP,N7:0/N7:1/3"));
            r.Add(new LadderInstruction("OTE", "O:2/0"));

            PlcMemory mem = new PlcMemory();
            PlcScanner plc = new PlcScanner(mem, p);
            mem.SetInt16(SlcAddress.Parse("N7:0"), 5);
            mem.SetInt16(SlcAddress.Parse("N7:1"), 3);
            plc.Scan(0.01);
            Check(outBitSafe(mem, "O:2/0"), "CMP GE 5>=3 true");

            mem.SetInt16(SlcAddress.Parse("N7:0"), 1);
            plc.Scan(0.01);
            Check(!outBitSafe(mem, "O:2/0"), "CMP GE 1>=3 false");
        }

        // ---- Full PLC + physics closed loop on the real silo.rsl ----
        static void TestSiloPhysicalIntegration()
        {
            Console.WriteLine("[silo physical integration]");
            LadderProgram p = LoadSilo();
            PlcMemory mem = new PlcMemory();
            PlcScanner plc = new PlcScanner(mem, p);
            SiloSim sim = new SiloSim();

            SlcAddress aStart = SlcAddress.Parse("I:1/0");
            SlcAddress aStop = SlcAddress.Parse("I:1/1");
            SlcAddress aRun = SlcAddress.Parse("O:2/2");
            SlcAddress aMotor = SlcAddress.Parse("O:2/0");
            SlcAddress aValve = SlcAddress.Parse("O:2/1");
            SlcAddress aFull = SlcAddress.Parse("O:2/4");

            double step = 0.02;
            // Initial inputs: Stop not pressed (NC closed), Start not pressed.
            mem.SetBit(aStop, true);
            mem.SetBit(aStart, false);
            sim.SyncInputs(mem);

            bool runLatched = false, sawFilling = false, sawFull = false, sawFullLight = false;
            bool motorStoppedAtFill = false;
            int totalSteps = (int)(20.0 / step);
            bool startPulseDone = false;

            for (int i = 0; i < totalSteps; i++)
            {
                // Momentary Start pulse on the first scan only.
                mem.SetBit(aStart, !startPulseDone);
                startPulseDone = true;

                plc.Scan(step);
                sim.Tick(mem, step);

                if (mem.GetBit(aRun)) runLatched = true;
                if (sim.ValveOn && sim.ProxSwitch && !sim.MotorOn) sawFilling = true;
                if (sim.ProxSwitch && !sim.MotorOn) motorStoppedAtFill = true;
                if (sim.FillLevel >= SiloSim.FullThreshold) sawFull = true;
                if (mem.GetBit(aFull)) sawFullLight = true;
            }

            Check(runLatched, "Run light latched after Start");
            Check(motorStoppedAtFill, "Motor stopped with box at fill area");
            Check(sawFilling, "Valve opened while filling (box at fill, motor off)");
            Check(sawFull, "Box reached full level");
            Check(sawFullLight, "Full light illuminated");
            Check(sim.BoxesFilled >= 1, "At least one box completed the cycle (got " + sim.BoxesFilled + ")");
            Check(mem.GetBit(aRun), "System still running at end");
        }

        static bool outBitSafe(PlcMemory mem, string addr)
        {
            return mem.GetBit(SlcAddress.Parse(addr));
        }

        static void TestDoorDemo()
        {
            Console.WriteLine("-- door demo program --");
            LadderProgram prog = Programs.NewDoorDemo();
            Check(prog.MainFile.Rungs.Count == 8, "demo program has 8 rungs");

            PlcMemory mem = new PlcMemory();
            PlcScanner scan = new PlcScanner(mem, prog);
            scan.Mode = PlcMode.Run;
            DoorSim door = new DoorSim();

            // Stop is NC: held high when not pressed.
            mem.SetBit(SlcAddress.Parse("I:1/2"), true);
            for (int i = 0; i < 5; i++) { scan.Scan(0.02); door.Tick(mem, 0.02); }

            Check(outBitSafe(mem, "O:2/4"), "Shut lamp on while door at bottom");
            Check(!outBitSafe(mem, "O:2/2"), "AJAR off while door at bottom");
            Check(!outBitSafe(mem, "O:2/0") && !outBitSafe(mem, "O:2/1"), "Motors off at rest");

            // Open button: one scan, then release. Door should travel to the top.
            mem.SetBit(SlcAddress.Parse("I:1/0"), true);
            scan.Scan(0.02); door.Tick(mem, 0.02);
            mem.SetBit(SlcAddress.Parse("I:1/0"), false);
            bool sawUp = false;
            for (int i = 0; i < 300; i++)
            {
                scan.Scan(0.02); door.Tick(mem, 0.02);
                if (outBitSafe(mem, "O:2/0")) sawUp = true;
            }
            Check(sawUp, "Motor up ran while opening");
            Check(door.Position >= 1.0, "Door reached the top");
            Check(outBitSafe(mem, "O:2/3"), "Open lamp on at top");
            Check(!outBitSafe(mem, "O:2/0"), "Motor up cut off by LS1");

            // Close button: travel back down.
            mem.SetBit(SlcAddress.Parse("I:1/1"), true);
            scan.Scan(0.02); door.Tick(mem, 0.02);
            mem.SetBit(SlcAddress.Parse("I:1/1"), false);
            bool sawDown = false;
            for (int i = 0; i < 300; i++)
            {
                scan.Scan(0.02); door.Tick(mem, 0.02);
                if (outBitSafe(mem, "O:2/1")) sawDown = true;
            }
            Check(sawDown, "Motor down ran while closing");
            Check(door.Position <= 0.0, "Door back at the bottom");
            Check(outBitSafe(mem, "O:2/4"), "Shut lamp on again");
            Check(!outBitSafe(mem, "O:2/3"), "Open lamp off again");
        }
    }
}