// TrafficSim: vehicle animation for the intersection scene. The light sequence
// itself lives in the ladder program (cascading TIMs); this sim reads the lamp
// bits and moves cars: they queue at red, clear on green/amber.
// Pure C# (no UnityEngine).
using System;
using LadderSim.Engine;

namespace LadderSim.Sim
{
    public sealed class TrafficCar
    {
        public double Pos;        // 0..1 along its approach (1 = past the intersection)
        public double Speed;
        public bool Active;
    }

    public sealed class TrafficSim
    {
        // approach lanes: 0 = northbound (bottom -> top), 1 = eastbound (left -> right)
        public readonly TrafficCar[] Cars = new TrafficCar[4];

        private const double Cruise = 0.22;     // lanes per second
        private const double StopLine = 0.42;   // lane fraction of the stop line

        public TrafficSim()
        {
            for (int i = 0; i < Cars.Length; i++) Cars[i] = new TrafficCar();
            Reset();
        }

        public void Reset()
        {
            Cars[0].Pos = 0.05; Cars[0].Speed = Cruise; Cars[0].Active = true;   // north
            Cars[1].Pos = 0.00; Cars[1].Speed = 0; Cars[1].Active = false;
            Cars[2].Pos = 0.05; Cars[2].Speed = Cruise; Cars[2].Active = true;   // east
            Cars[3].Pos = 0.00; Cars[3].Speed = 0; Cars[3].Active = false;
        }

        public void Tick(PlcMemory mem, double dt)
        {
            bool nsGreen = mem.GetBit(SlcAddress.Parse("O:2/2"));
            bool nsRed = mem.GetBit(SlcAddress.Parse("O:2/0"));
            bool ewGreen = mem.GetBit(SlcAddress.Parse("O:2/6"));
            bool ewRed = mem.GetBit(SlcAddress.Parse("O:2/4"));

            StepCar(Cars[0], nsGreen || !nsRed, dt);
            StepCar(Cars[2], ewGreen || !ewRed, dt);

            // respawn the queued lane after a while
            if (!Cars[1].Active && Cars[0].Pos > 1.0) { Cars[1].Active = true; Cars[1].Pos = 0.0; }
            if (Cars[0].Pos > 1.25) { Cars[0].Pos = 0.0; Cars[0].Speed = Cruise; }
            if (!Cars[3].Active && Cars[2].Pos > 1.0) { Cars[3].Active = true; Cars[3].Pos = 0.0; }
            if (Cars[2].Pos > 1.25) { Cars[2].Pos = 0.0; Cars[2].Speed = Cruise; }
        }

        private void StepCar(TrafficCar car, bool go, double dt)
        {
            if (!car.Active) return;
            bool mustStop = !go && car.Pos < StopLine;
            if (mustStop)
            {
                // decelerate to a stop just before the line
                double target = StopLine - 0.06;
                if (car.Pos >= target) { car.Pos = target; car.Speed = 0; }
                else car.Pos = Math.Min(car.Pos + car.Speed * dt, target);
            }
            else
            {
                car.Pos += car.Speed * dt;
            }
        }
    }
}
