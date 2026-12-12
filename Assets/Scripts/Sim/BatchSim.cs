// BatchSim: batch mixing tank dynamics (specs/batch.md). Pump 1 (O:2/1) fills the
// tank; flowmeter 1 (I:1/05) emits a pulse train while the pump runs and CTU
// C5:1 in the ladder tracks the volume; the TOD rung moves the accumulator to
// the panel LED word O:4. This sim generates the pulses and the tank level.
// Pure C# (no UnityEngine).
using System;
using LadderSim.Engine;

namespace LadderSim.Sim
{
    public sealed class BatchSim
    {
        public double TankLevel;                       // 0..1 visual fill

        private double _pulseTimer;
        private bool _pulseOn;

        public void Reset()
        {
            TankLevel = 0; _pulseTimer = 0; _pulseOn = false;
        }

        public void Tick(PlcMemory mem, double dt)
        {
            bool pump = mem.GetBit(SlcAddress.Parse("O:2/1"));

            // flowmeter pulse train while the pump runs
            if (pump)
            {
                _pulseTimer += dt;
                if (_pulseTimer >= 0.05) { _pulseTimer = 0; _pulseOn = !_pulseOn; }
            }
            else _pulseOn = false;
            mem.SetBit(SlcAddress.Parse("I:1/5"), _pulseOn);

            // tank follows the counter accumulation (visual only)
            CounterElement c = mem.GetCounter(5, 1);
            double target = (double)c.Accumulated / 900.0;
            if (target > 1) target = 1;
            TankLevel += (target - TankLevel) * Math.Min(1.0, dt * 3.0);
        }
    }
}
