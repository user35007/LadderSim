// BottleSim: bottling line dynamics (specs/bottle.md). Bottles spawn on the main
// conveyor (placeholder motor O:2/0), pass the Exists/Large/Broken sensors
// (I:1/6..8), get filled at the fill position (I:1/10, tube solenoid O:2/6),
// capped at the cap station (I:1/11, ram solenoid O:2/9) and broken bottles are
// pushed off at the diverter (I:1/14, pusher O:2/5) into scrap grinding.
// Panel quad displays count Small / Large / Scrap / Boxes. Pure C# (no UnityEngine).
using System;
using LadderSim.Engine;

namespace LadderSim.Sim
{
    public sealed class Bottle
    {
        public double X;           // 0..1 along the main line
        public int Size;           // 0 small, 1 large
        public bool Broken;
        public bool Filled;
        public bool Capped;
        public double FillT;
        public bool Diverted;
        public double LowX;        // lower conveyor position when diverted
    }

    public sealed class BottleSim
    {
        public readonly System.Collections.Generic.List<Bottle> Bottles = new System.Collections.Generic.List<Bottle>();
        public readonly System.Collections.Generic.List<Bottle> Lower = new System.Collections.Generic.List<Bottle>();

        // lane fractions
        public const double SensorExists = 0.22;
        public const double SensorLarge = 0.34;
        public const double SensorBroken = 0.46;
        public const double FillX = 0.62;
        public const double CapX = 0.76;
        public const double DiverterX = 0.90;

        public int CountSmall;
        public int CountLarge;
        public int CountScrap;
        public int CountBoxes;

        private double _spawnTimer;
        private readonly Random _rng = new Random(12345);
        private double _pushAnim;

        public void Reset()
        {
            Bottles.Clear(); Lower.Clear();
            _spawnTimer = 0; _pushAnim = 0;
            CountSmall = 0; CountLarge = 0; CountScrap = 0; CountBoxes = 0;
        }

        public void Tick(PlcMemory mem, double dt)
        {
            bool motor = mem.GetBit(SlcAddress.Parse("O:2/0"));
            bool tube = mem.GetBit(SlcAddress.Parse("O:2/6"));
            bool ram = mem.GetBit(SlcAddress.Parse("O:2/9"));
            bool pusher = mem.GetBit(SlcAddress.Parse("O:2/5"));
            bool lowerMotor = mem.GetBit(SlcAddress.Parse("O:2/2"));

            if (motor)
            {
                _spawnTimer += dt;
                if (_spawnTimer >= 0.9 && Bottles.Count < 20)
                {
                    _spawnTimer = 0;
                    Bottle b = new Bottle();
                    b.X = 0.0;
                    b.Size = _rng.Next(4) == 0 ? 1 : 0;
                    b.Broken = _rng.Next(8) == 0;
                    Bottles.Add(b);
                }

                double speed = 0.11 * dt;
                for (int i = Bottles.Count - 1; i >= 0; i--)
                {
                    Bottle b = Bottles[i];
                    b.X += speed * (b.Size == 1 ? 0.92 : 1.0);

                    if (!b.Filled && tube && Math.Abs(b.X - FillX) < 0.03)
                    {
                        b.FillT += dt;
                        if (b.FillT >= 0.4) b.Filled = true;
                    }
                    if (b.Filled && !b.Capped && ram && Math.Abs(b.X - CapX) < 0.03) b.Capped = true;

                    if (b.Broken && pusher && Math.Abs(b.X - DiverterX) < 0.03)
                    {
                        b.Diverted = true;
                        b.LowX = 0.0;
                        Bottles.RemoveAt(i);
                        Lower.Add(b);
                        CountScrap++;
                        if (CountScrap % 12 == 0) CountBoxes++;
                        _pushAnim = 0.35;
                        continue;
                    }
                    if (b.X > 1.05)
                    {
                        if (b.Capped) { if (b.Size == 1) CountLarge++; else CountSmall++; }
                        Bottles.RemoveAt(i);
                    }
                }

                for (int i = Lower.Count - 1; i >= 0; i--)
                {
                    Lower[i].LowX += (lowerMotor ? 0.12 : 0.0) * dt;
                    if (Lower[i].LowX > 1.05) Lower.RemoveAt(i);
                }
            }
            if (_pushAnim > 0) _pushAnim -= dt;

            // sensor bits
            mem.SetBit(SlcAddress.Parse("I:1/6"), AnyAt(SensorExists, -1));
            mem.SetBit(SlcAddress.Parse("I:1/7"), AnyAt(SensorLarge, 1));
            mem.SetBit(SlcAddress.Parse("I:1/8"), AnyAt(SensorBroken, 0));
            mem.SetBit(SlcAddress.Parse("I:1/10"), AnyAt(FillX, -1));
            mem.SetBit(SlcAddress.Parse("I:1/11"), AnyAt(CapX, -1));
            mem.SetBit(SlcAddress.Parse("I:1/14"), AnyAt(DiverterX, 0));
        }

        private bool AnyAt(double x, int size)
        {
            for (int i = 0; i < Bottles.Count; i++)
            {
                Bottle b = Bottles[i];
                if (Math.Abs(b.X - x) >= 0.03) continue;
                if (size == 1 && b.Size != 1) continue;
                if (size == 0 && !b.Broken) continue;
                return true;
            }
            return false;
        }

        public double PushAnim { get { return _pushAnim; } }
    }
}
