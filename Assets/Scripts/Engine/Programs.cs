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
    }
}