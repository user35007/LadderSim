// Programs: built-in ladder program factories (no UnityEngine dependency so the
// dotnet test harness can exercise them).
using System;

namespace LadderSim.Engine
{
    public static class Programs
    {
        // The original app's startup program: one empty rung with END.
        public static LadderProgram NewEmpty()
        {
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile();
            f.Name = "LAD 2";
            LadderRung r = new LadderRung();
            r.Number = 0;
            r.Add(new LadderInstruction("END", ""));
            f.Rungs.Add(r);
            p.Files.Add(f);
            return p;
        }

        // Door lab demo: operator buttons drive the door, lamps follow the limits.
        //   0: !Stop & !Down & !LS1 & (Open | Up)   -> Up latch O:2/5
        //   1: !Stop & !Up  & !LS2 & (Close|Down)   -> Down latch O:2/6
        //   2: AJAR lamp = !LS1 & !LS2
        //   3: OPEN lamp = LS1
        //   4: SHUT lamp = LS2
        //   5: MOTOR UP = Up latch
        //   6: MOTOR DOWN = Down latch
        public static LadderProgram NewDoorDemo()
        {
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile();
            f.Name = "LAD 2";
            p.Files.Add(f);

            LadderRung r0 = new LadderRung(); r0.Number = 0;
            r0.Add(new LadderInstruction("XIC", "I:1/2"));
            r0.Add(new LadderInstruction("XIO", "O:2/6"));
            r0.Add(new LadderInstruction("XIO", "I:1/3"));
            r0.Add(new LadderInstruction("BST", "1"));
            r0.Add(new LadderInstruction("XIC", "I:1/0"));
            r0.Add(new LadderInstruction("NXB", "1"));
            r0.Add(new LadderInstruction("XIC", "O:2/5"));
            r0.Add(new LadderInstruction("BND", "1"));
            r0.Add(new LadderInstruction("OTE", "O:2/5"));
            f.Rungs.Add(r0);

            LadderRung r1 = new LadderRung(); r1.Number = 1;
            r1.Add(new LadderInstruction("XIC", "I:1/2"));
            r1.Add(new LadderInstruction("XIO", "O:2/5"));
            r1.Add(new LadderInstruction("XIO", "I:1/4"));
            r1.Add(new LadderInstruction("BST", "1"));
            r1.Add(new LadderInstruction("XIC", "I:1/1"));
            r1.Add(new LadderInstruction("NXB", "1"));
            r1.Add(new LadderInstruction("XIC", "O:2/6"));
            r1.Add(new LadderInstruction("BND", "1"));
            r1.Add(new LadderInstruction("OTE", "O:2/6"));
            f.Rungs.Add(r1);

            LadderRung r2 = new LadderRung(); r2.Number = 2;
            r2.Add(new LadderInstruction("XIO", "I:1/3"));
            r2.Add(new LadderInstruction("XIO", "I:1/4"));
            r2.Add(new LadderInstruction("OTE", "O:2/2"));
            f.Rungs.Add(r2);

            LadderRung r3 = new LadderRung(); r3.Number = 3;
            r3.Add(new LadderInstruction("XIC", "I:1/3"));
            r3.Add(new LadderInstruction("OTE", "O:2/3"));
            f.Rungs.Add(r3);

            LadderRung r4 = new LadderRung(); r4.Number = 4;
            r4.Add(new LadderInstruction("XIC", "I:1/4"));
            r4.Add(new LadderInstruction("OTE", "O:2/4"));
            f.Rungs.Add(r4);

            LadderRung r5 = new LadderRung(); r5.Number = 5;
            r5.Add(new LadderInstruction("XIC", "O:2/5"));
            r5.Add(new LadderInstruction("OTE", "O:2/0"));
            f.Rungs.Add(r5);

            LadderRung r6 = new LadderRung(); r6.Number = 6;
            r6.Add(new LadderInstruction("XIC", "O:2/6"));
            r6.Add(new LadderInstruction("OTE", "O:2/1"));
            f.Rungs.Add(r6);

            LadderRung r7 = new LadderRung(); r7.Number = 7;
            r7.Add(new LadderInstruction("END", "7"));
            f.Rungs.Add(r7);

            p.Symbols.Set("I:1/0", "Open (NO)");
            p.Symbols.Set("I:1/1", "Close (NO)");
            p.Symbols.Set("I:1/2", "Stop (NC)");
            p.Symbols.Set("I:1/3", "LS1 (Up)");
            p.Symbols.Set("I:1/4", "LS2 (Down)");
            p.Symbols.Set("O:2/0", "Motor_Up");
            p.Symbols.Set("O:2/1", "Motor_Down");
            p.Symbols.Set("O:2/2", "AJAR");
            p.Symbols.Set("O:2/3", "Open_Lamp");
            p.Symbols.Set("O:2/4", "Shut_Lamp");
            p.Symbols.Set("O:2/5", "Up_Latch");
            p.Symbols.Set("O:2/6", "Down_Latch");
            return p;
        }

        // ---- Traffic lab demo: cascading TONs, 24 s cycle (spec traffic.md) ----
        // Phase chain T4:0 8s -> T4:1 4s -> T4:2 8s -> T4:3 4s:
        //   0-8:  A red / B green   8-12: A red / B amber
        //   12-20: A green / B red  20-24: A amber / B red
        public static LadderProgram NewTrafficDemo()
        {
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile();
            f.Name = "LAD 2";
            p.Files.Add(f);

            LadderRung r;
            r = new LadderRung(); r.Number = 0;
            r.Add(new LadderInstruction("XIO", "T4:3/DN"));
            r.Add(new LadderInstruction("TIM", "T4:0/8/1"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 1;
            r.Add(new LadderInstruction("XIC", "T4:0/DN"));
            r.Add(new LadderInstruction("TIM", "T4:1/4/1"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 2;
            r.Add(new LadderInstruction("XIC", "T4:1/DN"));
            r.Add(new LadderInstruction("TIM", "T4:2/8/1"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 3;
            r.Add(new LadderInstruction("XIC", "T4:2/DN"));
            r.Add(new LadderInstruction("TIM", "T4:3/4/1"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 4;   // A red
            r.Add(new LadderInstruction("XIO", "T4:1/DN"));
            r.Add(new LadderInstruction("OTE", "O:2/0"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 5;   // A green
            r.Add(new LadderInstruction("XIC", "T4:1/DN"));
            r.Add(new LadderInstruction("XIO", "T4:2/DN"));
            r.Add(new LadderInstruction("OTE", "O:2/2"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 6;   // A amber
            r.Add(new LadderInstruction("XIC", "T4:2/DN"));
            r.Add(new LadderInstruction("XIO", "T4:3/DN"));
            r.Add(new LadderInstruction("OTE", "O:2/1"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 7;   // B green
            r.Add(new LadderInstruction("XIO", "T4:0/DN"));
            r.Add(new LadderInstruction("OTE", "O:2/6"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 8;   // B amber
            r.Add(new LadderInstruction("XIC", "T4:0/DN"));
            r.Add(new LadderInstruction("XIO", "T4:1/DN"));
            r.Add(new LadderInstruction("OTE", "O:2/5"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 9;   // B red
            r.Add(new LadderInstruction("XIC", "T4:1/DN"));
            r.Add(new LadderInstruction("OTE", "O:2/4"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 10;
            r.Add(new LadderInstruction("END", "10"));
            f.Rungs.Add(r);

            p.Symbols.Set("O:2/0", "Red_A");
            p.Symbols.Set("O:2/1", "Amber_A");
            p.Symbols.Set("O:2/2", "Green_A");
            p.Symbols.Set("O:2/4", "Red_B");
            p.Symbols.Set("O:2/5", "Amber_B");
            p.Symbols.Set("O:2/6", "Green_B");
            return p;
        }

        // ---- I/O lab demo: switch -> lamp mirrors (spec io.md rungs) ----
        public static LadderProgram NewIoDemo()
        {
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile();
            f.Name = "LAD 2";
            p.Files.Add(f);
            for (int i = 0; i < 8; i++)
            {
                LadderRung r = new LadderRung(); r.Number = i;
                r.Add(new LadderInstruction("XIC", "I:1/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                r.Add(new LadderInstruction("OTE", "O:2/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                f.Rungs.Add(r);
            }
            for (int i = 0; i < 8; i++)
            {
                LadderRung r = new LadderRung(); r.Number = 8 + i;
                r.Add(new LadderInstruction("XIC", "I:3/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                r.Add(new LadderInstruction("OTE", "O:4/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                f.Rungs.Add(r);
            }
            LadderRung e = new LadderRung(); e.Number = 16;
            e.Add(new LadderInstruction("END", "16"));
            f.Rungs.Add(e);
            p.Symbols.Set("I:1/0", "Switch-0");
            p.Symbols.Set("O:2/0", "Lamp-0");
            return p;
        }

        // ---- BCD lab demo: thumbwheels -> LED display mirror (spec bcd.md) ----
        public static LadderProgram NewBcdDemo()
        {
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile();
            f.Name = "LAD 2";
            p.Files.Add(f);
            for (int i = 0; i < 16; i++)
            {
                LadderRung r = new LadderRung(); r.Number = i;
                string idx = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
                r.Add(new LadderInstruction("XIC", "I:5/" + idx));
                r.Add(new LadderInstruction("OTE", "O:6/" + idx));
                f.Rungs.Add(r);
            }
            LadderRung e = new LadderRung(); e.Number = 16;
            e.Add(new LadderInstruction("END", "16"));
            f.Rungs.Add(e);
            return p;
        }

        // ---- Dual compressor demo: exercise #1 single-compressor control ----
        public static LadderProgram NewCompressorDemo()
        {
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile();
            f.Name = "LAD 2";
            p.Files.Add(f);

            LadderRung r;
            r = new LadderRung(); r.Number = 0;   // start seal-in, NC stop, run latch
            r.Add(new LadderInstruction("BST", "1"));
            r.Add(new LadderInstruction("XIC", "I:1/0"));
            r.Add(new LadderInstruction("NXB", "1"));
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("BND", "1"));
            r.Add(new LadderInstruction("XIO", "I:1/1"));
            r.Add(new LadderInstruction("OTL", "B3:0/0"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 1;   // PE1 low: call compressor 1
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("XIC", "I:1/02"));
            r.Add(new LadderInstruction("OTL", "B3:0/1"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 2;   // PE1 at limit: drop the call
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("XIC", "B3:0/1"));
            r.Add(new LadderInstruction("XIO", "I:1/02"));
            r.Add(new LadderInstruction("OTU", "B3:0/1"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 3;   // run lamp
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("OTE", "O:2/10"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 4;   // compressor #1 motor
            r.Add(new LadderInstruction("XIC", "B3:0/1"));
            r.Add(new LadderInstruction("OTE", "O:2/0"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 5;   // C1 lamp = comp 1 running
            r.Add(new LadderInstruction("XIC", "O:2/0"));
            r.Add(new LadderInstruction("OTE", "B3:0/2"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 9;
            r.Add(new LadderInstruction("END", "9"));
            f.Rungs.Add(r);

            p.Symbols.Set("I:1/0", "Start (NO,PB)");
            p.Symbols.Set("I:1/1", "Stop (NC,PB)");
            p.Symbols.Set("I:1/02", "PE1");
            p.Symbols.Set("O:2/0", "MOTOR");
            p.Symbols.Set("O:2/10", "RUN");
            p.Symbols.Set("B3:0/0", "SysRun");
            p.Symbols.Set("B3:0/1", "Call1");
            return p;
        }

        // ---- Batch mix demo: counters lab exercise #1 ----
        public static LadderProgram NewBatchDemo()
        {
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile();
            f.Name = "LAD 2";
            p.Files.Add(f);

            LadderRung r;
            r = new LadderRung(); r.Number = 0;   // start seal-in, NC stop
            r.Add(new LadderInstruction("BST", "1"));
            r.Add(new LadderInstruction("XIC", "I:1/0"));
            r.Add(new LadderInstruction("NXB", "1"));
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("BND", "1"));
            r.Add(new LadderInstruction("XIO", "I:1/1"));
            r.Add(new LadderInstruction("OTL", "B3:0/0"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 1;   // pump P1 fills until counter done
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("XIO", "C5:1/DN"));
            r.Add(new LadderInstruction("XIO", "I:1/1"));
            r.Add(new LadderInstruction("OTE", "O:2/1"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 2;   // flowmeter pulses count
            r.Add(new LadderInstruction("XIC", "I:1/5"));
            r.Add(new LadderInstruction("CTU", "C5:1/900"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 3;   // FULL flag
            r.Add(new LadderInstruction("XIC", "C5:1/DN"));
            r.Add(new LadderInstruction("OTE", "B3:0/1"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 4;   // FULL lamp
            r.Add(new LadderInstruction("XIC", "B3:0/1"));
            r.Add(new LadderInstruction("OTE", "O:2/12"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 5;   // RUN lamp
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("XIO", "B3:0/1"));
            r.Add(new LadderInstruction("OTE", "O:2/10"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 6;   // IDLE lamp
            r.Add(new LadderInstruction("XIO", "B3:0/0"));
            r.Add(new LadderInstruction("OTE", "O:2/11"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 7;   // count to the BCD LED display
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("TOD", "C5:1.ACC/O:4"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 9;
            r.Add(new LadderInstruction("END", "9"));
            f.Rungs.Add(r);

            p.Symbols.Set("I:1/0", "Start (NO,PB)");
            p.Symbols.Set("I:1/1", "Stop (NC,PB)");
            p.Symbols.Set("I:1/5", "Flowmeter 1");
            p.Symbols.Set("O:2/1", "PUMP 1");
            p.Symbols.Set("O:2/10", "RUN");
            p.Symbols.Set("O:2/11", "IDLE");
            p.Symbols.Set("O:2/12", "FULL");
            return p;
        }

        // ---- Bottle line demo: conveyor + station solenoids + sensor lamps ----
        // (BSL/BSR tracking is exercise material; the demo wires the documented
        // station solenoids to their sensors so the line visibly runs.)
        public static LadderProgram NewBottleDemo()
        {
            LadderProgram p = new LadderProgram();
            LadderFile f = new LadderFile();
            f.Name = "LAD 2";
            p.Files.Add(f);

            LadderRung r;
            r = new LadderRung(); r.Number = 0;   // main conveyor seal-in (placeholder motor)
            r.Add(new LadderInstruction("BST", "1"));
            r.Add(new LadderInstruction("XIC", "I:1/0"));
            r.Add(new LadderInstruction("NXB", "1"));
            r.Add(new LadderInstruction("XIC", "O:2/0"));
            r.Add(new LadderInstruction("BND", "1"));
            r.Add(new LadderInstruction("XIO", "I:1/1"));
            r.Add(new LadderInstruction("OTE", "O:2/0"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 1;   // fill tube extends at the fill position
            r.Add(new LadderInstruction("XIC", "O:2/0"));
            r.Add(new LadderInstruction("XIC", "I:1/10"));
            r.Add(new LadderInstruction("OTE", "O:2/6"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 2;   // capping ram, only when a bottle exists
            r.Add(new LadderInstruction("XIC", "O:2/0"));
            r.Add(new LadderInstruction("XIC", "I:1/11"));
            r.Add(new LadderInstruction("XIC", "I:1/6"));
            r.Add(new LadderInstruction("OTE", "O:2/9"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 3;   // diverter pusher for broken bottles
            r.Add(new LadderInstruction("XIC", "O:2/0"));
            r.Add(new LadderInstruction("XIC", "I:1/8"));
            r.Add(new LadderInstruction("XIC", "I:1/14"));
            r.Add(new LadderInstruction("OTE", "O:2/5"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 4;   // lower conveyor motor
            r.Add(new LadderInstruction("XIC", "O:2/0"));
            r.Add(new LadderInstruction("OTE", "O:2/2"));
            f.Rungs.Add(r);
            r = new LadderRung(); r.Number = 5;
            r.Add(new LadderInstruction("END", "5"));
            f.Rungs.Add(r);

            p.Symbols.Set("I:1/0", "Start (NO,PB)");
            p.Symbols.Set("I:1/1", "Stop (NC,PB)");
            p.Symbols.Set("I:1/6", "Exists");
            p.Symbols.Set("I:1/8", "Broken");
            p.Symbols.Set("I:1/14", "Diverter");
            p.Symbols.Set("O:2/0", "Conveyor");
            p.Symbols.Set("O:2/5", "Pusher");
            p.Symbols.Set("O:2/6", "FillTube");
            p.Symbols.Set("O:2/9", "CapRam");
            return p;
        }

        // ---- Elevator demo: the documented exercise-#1 program index plus a
        // reference implementation of U3..U8 (addresses per specs/elevator.md;
        // hoist/door outputs O:2/0, O:2/1, O:2/2 are flagged placeholders). ----
        public static LadderProgram NewElevatorDemo()
        {
            LadderProgram p = new LadderProgram();
            LadderFile lad = new LadderFile();
            lad.Name = "LAD 2";
            p.Files.Add(lad);

            LadderRung r;
            r = new LadderRung(); r.Number = 0;
            r.Add(new LadderInstruction("XIC", "S:1/15"));
            r.Add(new LadderInstruction("JSR", "3"));
            lad.Rungs.Add(r);
            r = new LadderRung(); r.Number = 1;
            r.Add(new LadderInstruction("JSR", "4"));
            lad.Rungs.Add(r);
            r = new LadderRung(); r.Number = 2;
            r.Add(new LadderInstruction("XIC", "B3:0/1"));
            r.Add(new LadderInstruction("JSR", "5"));
            lad.Rungs.Add(r);
            r = new LadderRung(); r.Number = 3;
            r.Add(new LadderInstruction("XIC", "B3:0/5"));
            r.Add(new LadderInstruction("JSR", "6"));
            lad.Rungs.Add(r);
            r = new LadderRung(); r.Number = 4;
            r.Add(new LadderInstruction("XIC", "B3:0/4"));
            r.Add(new LadderInstruction("JSR", "7"));
            lad.Rungs.Add(r);
            r = new LadderRung(); r.Number = 5;
            r.Add(new LadderInstruction("XIC", "B3:0/6"));
            r.Add(new LadderInstruction("JSR", "8"));
            lad.Rungs.Add(r);

            LadderFile u3 = p.GetOrCreateSubroutine(3);
            r = new LadderRung(); r.Number = 0;   // scan-1 initialization
            r.Add(new LadderInstruction("XIC", "S:1/15"));
            r.Add(new LadderInstruction("OTU", "B3:0/0"));
            r.Add(new LadderInstruction("OTU", "B3:0/1"));
            r.Add(new LadderInstruction("OTU", "B3:0/4"));
            r.Add(new LadderInstruction("OTU", "B3:0/5"));
            r.Add(new LadderInstruction("OTU", "B3:0/6"));
            r.Add(new LadderInstruction("OTU", "O:2/11"));
            r.Add(new LadderInstruction("OTU", "O:2/12"));
            r.Add(new LadderInstruction("OTU", "O:2/13"));
            r.Add(new LadderInstruction("OTU", "O:2/14"));
            r.Add(new LadderInstruction("OTU", "O:2/15"));
            u3.Rungs.Add(r);

            LadderFile u4 = p.GetOrCreateSubroutine(4);   // catch floor requests
            r = new LadderRung(); r.Number = 0;
            r.Add(new LadderInstruction("XIC", "I:1/11"));
            r.Add(new LadderInstruction("OTL", "O:2/11"));
            u4.Rungs.Add(r);
            r = new LadderRung(); r.Number = 1;
            r.Add(new LadderInstruction("XIC", "I:1/4"));
            r.Add(new LadderInstruction("OTL", "O:2/11"));
            u4.Rungs.Add(r);
            r = new LadderRung(); r.Number = 2;   // 1F request (spare bit; only 4F req lamp documented)
            r.Add(new LadderInstruction("XIC", "I:1/1"));
            r.Add(new LadderInstruction("OTL", "B3:0/0"));
            u4.Rungs.Add(r);
            r = new LadderRung(); r.Number = 3;
            r.Add(new LadderInstruction("XIC", "I:1/6"));
            r.Add(new LadderInstruction("OTL", "B3:0/0"));
            u4.Rungs.Add(r);

            LadderFile u5 = p.GetOrCreateSubroutine(5);   // dispatch
            r = new LadderRung(); r.Number = 0;
            r.Add(new LadderInstruction("BST", "1"));
            r.Add(new LadderInstruction("XIC", "O:2/11"));
            r.Add(new LadderInstruction("NXB", "1"));
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("BND", "1"));
            r.Add(new LadderInstruction("OTL", "B3:0/5"));
            r.Add(new LadderInstruction("OTU", "B3:0/1"));
            u5.Rungs.Add(r);

            LadderFile u6 = p.GetOrCreateSubroutine(6);   // close door and move
            r = new LadderRung(); r.Number = 0;   // up to 4th
            r.Add(new LadderInstruction("XIC", "B3:0/5"));
            r.Add(new LadderInstruction("XIC", "O:2/11"));
            r.Add(new LadderInstruction("CMP", "I:5/60/5"));
            r.Add(new LadderInstruction("OTE", "O:2/2"));
            r.Add(new LadderInstruction("OTL", "B3:0/4"));
            r.Add(new LadderInstruction("OTU", "B3:0/1"));
            r.Add(new LadderInstruction("OTU", "B3:0/5"));
            u6.Rungs.Add(r);
            r = new LadderRung(); r.Number = 1;   // hold up until arrival
            r.Add(new LadderInstruction("XIC", "B3:0/4"));
            r.Add(new LadderInstruction("XIC", "O:2/11"));
            r.Add(new LadderInstruction("XIO", "O:2/12"));
            r.Add(new LadderInstruction("CMP", "I:5/60/5"));
            r.Add(new LadderInstruction("OTE", "O:2/0"));
            u6.Rungs.Add(r);
            r = new LadderRung(); r.Number = 2;   // down to 1st
            r.Add(new LadderInstruction("XIC", "B3:0/5"));
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("CMP", "I:5/0/5"));
            r.Add(new LadderInstruction("OTE", "O:2/2"));
            r.Add(new LadderInstruction("OTL", "B3:0/4"));
            r.Add(new LadderInstruction("OTU", "B3:0/1"));
            r.Add(new LadderInstruction("OTU", "B3:0/5"));
            u6.Rungs.Add(r);
            r = new LadderRung(); r.Number = 3;   // hold down until arrival
            r.Add(new LadderInstruction("XIC", "B3:0/4"));
            r.Add(new LadderInstruction("XIC", "B3:0/0"));
            r.Add(new LadderInstruction("XIO", "O:2/11"));
            r.Add(new LadderInstruction("CMP", "I:5/0/5"));
            r.Add(new LadderInstruction("OTE", "O:2/1"));
            u6.Rungs.Add(r);

            LadderFile u7 = p.GetOrCreateSubroutine(7);   // track car movement
            r = new LadderRung(); r.Number = 0;   // arrived at 4th
            r.Add(new LadderInstruction("XIC", "B3:0/4"));
            r.Add(new LadderInstruction("CMP", "I:5/60/3"));
            r.Add(new LadderInstruction("OTL", "B3:0/6"));
            r.Add(new LadderInstruction("OTU", "B3:0/4"));
            r.Add(new LadderInstruction("OTU", "O:2/11"));
            r.Add(new LadderInstruction("OTU", "O:2/12"));
            r.Add(new LadderInstruction("OTL", "O:2/15"));
            r.Add(new LadderInstruction("OTU", "O:2/0"));
            u7.Rungs.Add(r);
            r = new LadderRung(); r.Number = 1;   // arrived at 1st
            r.Add(new LadderInstruction("XIC", "B3:0/4"));
            r.Add(new LadderInstruction("CMP", "I:5/0/2"));
            r.Add(new LadderInstruction("OTL", "B3:0/6"));
            r.Add(new LadderInstruction("OTU", "B3:0/4"));
            r.Add(new LadderInstruction("OTU", "B3:0/0"));
            r.Add(new LadderInstruction("OTU", "O:2/11"));
            r.Add(new LadderInstruction("OTL", "O:2/12"));
            r.Add(new LadderInstruction("OTU", "O:2/15"));
            r.Add(new LadderInstruction("OTU", "O:2/1"));
            u7.Rungs.Add(r);

            LadderFile u8 = p.GetOrCreateSubroutine(8);   // stop and open door
            r = new LadderRung(); r.Number = 0;
            r.Add(new LadderInstruction("XIC", "B3:0/6"));
            r.Add(new LadderInstruction("OTU", "O:2/0"));
            r.Add(new LadderInstruction("OTU", "O:2/1"));
            r.Add(new LadderInstruction("OTU", "O:2/2"));
            r.Add(new LadderInstruction("TIM", "T4:0/20/0.1"));
            r.Add(new LadderInstruction("XIC", "T4:0/DN"));
            r.Add(new LadderInstruction("OTU", "B3:0/6"));
            u8.Rungs.Add(r);

            p.Symbols.Set("S:1/15", "First_Scan");
            p.Symbols.Set("I:1/11", "4F Hall");
            p.Symbols.Set("I:1/1", "1F Car");
            p.Symbols.Set("I:1/6", "1F Hall");
            p.Symbols.Set("O:2/11", "4F Req");
            p.Symbols.Set("O:2/12", "1F Req");
            p.Symbols.Set("O:2/0", "Motor_Up");
            p.Symbols.Set("O:2/1", "Motor_Down");
            p.Symbols.Set("O:2/2", "Door_Close");
            return p;
        }
    }
}