// CompressorSim: dual-compressor pneumatic system (specs/compressors.md).
// Tank pressure ramps while a compressor runs (rate proportional to 1 - flow%)
// and bleeds with demand (proportional to flow%). PE1 (I:1/02) is the 120 PSI
// switch with 20 PSI span; PE2 (I:1/03) the same window with 22 PSI span.
// Motors: O:2/00 (comp 1), O:2/01 (comp 2). Pure C# (no UnityEngine).
using System;
using LadderSim.Engine;

namespace LadderSim.Sim
{
    public sealed class CompressorSim
    {
        public double Pressure;          // PSI in the storage tank
        public double FlowFrac = 0.5;    // %FLOW setting 0..1
        public bool Ticking;             // checkbox: audible tick on switch edges

        public double Spin1;
        public double Spin2;

        private bool _pe1;
        private bool _pe2;

        public CompressorSim() { Reset(); }

        public void Reset()
        {
            Pressure = 0; _pe1 = true; _pe2 = true; Spin1 = 0; Spin2 = 0;
        }

        public void Tick(PlcMemory mem, double dt)
        {
            bool m1 = mem.GetBit(SlcAddress.Parse("O:2/0"));
            bool m2 = mem.GetBit(SlcAddress.Parse("O:2/1"));

            int running = (m1 ? 1 : 0) + (m2 ? 1 : 0);
            double add = running * 12.0 * (1.0 - FlowFrac);
            double demand = 6.0 * FlowFrac;
            Pressure += (add - demand) * dt;
            if (Pressure < 0) Pressure = 0;
            if (Pressure > 200) Pressure = 200;

            // pressure switches with hysteresis (limit 120, spans 20 / 22)
            if (Pressure <= 100.0) _pe1 = true;
            else if (Pressure >= 120.0) _pe1 = false;
            if (Pressure <= 98.0) _pe2 = true;
            else if (Pressure >= 120.0) _pe2 = false;
            mem.SetBit(SlcAddress.Parse("I:1/2"), _pe1);
            mem.SetBit(SlcAddress.Parse("I:1/3"), _pe2);

            Spin1 += m1 ? dt * 6.0 : -Spin1 * dt * 4.0;
            Spin2 += m2 ? dt * 6.0 : -Spin2 * dt * 4.0;
        }
    }
}
