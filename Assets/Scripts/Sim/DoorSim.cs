// DoorSim: the LogixPro door process. A teal door slides between fully-shut (pos 0)
// and fully-open (pos 1). The PLC program drives MOTOR UP (O:2/0) / MOTOR DOWN (O:2/1);
// the sim maintains the limit switches LS1 (I:1/3, up) and LS2 (I:1/4, down).
// Pure C# (no UnityEngine).
using LadderSim.Engine;

namespace LadderSim.Sim
{
    public class DoorSim
    {
        public const double Speed = 0.30;   // positions per second

        public double Position;             // 0 = shut, 1 = open
        public bool AtTop;
        public bool AtBottom;

        public void Tick(PlcMemory mem, double dt)
        {
            bool up = mem.GetBit(SlcAddress.Parse("O:2/0"));
            bool down = mem.GetBit(SlcAddress.Parse("O:2/1"));

            if (up && Position < 1.0) Position += Speed * dt;
            if (down && Position > 0.0) Position -= Speed * dt;
            if (Position < 0.0) Position = 0.0;
            if (Position > 1.0) Position = 1.0;

            AtTop = Position >= 1.0;
            AtBottom = Position <= 0.0;

            // Limit switches: made only while the door is at the end of travel.
            mem.SetBit(SlcAddress.Parse("I:1/3"), AtTop);
            mem.SetBit(SlcAddress.Parse("I:1/4"), AtBottom);
        }
    }
}