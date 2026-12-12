// ElevatorSim: four-floor traction elevator physics. The dispatch logic lives in
// the ladder program (documented exercise index U3..U8, specs/elevator.md); this
// sim only converts output bits into motion: O:2/0 hoist up, O:2/1 hoist down,
// O:2/2 door-close solenoid (de-energized = doors open). Car position is fed to
// the PLC as the encoder word I:5 (floor 1 = 0, 20 counts per floor).
// Pure C# (no UnityEngine).
using System;
using LadderSim.Engine;

namespace LadderSim.Sim
{
    public sealed class ElevatorSim
    {
        public const int Floors = 4;
        public const double CountsPerFloor = 20.0;

        public double CarPos = 1.0;      // 1..4, continuous
        public double DoorOpen;          // 0 closed .. 1 fully open

        private const double MoveSpeed = 0.8;   // floors per second

        public void Reset()
        {
            CarPos = 1.0; DoorOpen = 0;
        }

        public int CarFloor { get { return (int)Math.Round(CarPos); } }

        public int EncoderValue
        {
            get { return (int)Math.Round((CarPos - 1.0) * CountsPerFloor); }
        }

        public void Tick(PlcMemory mem, double dt)
        {
            bool up = mem.GetBit(SlcAddress.Parse("O:2/0"));
            bool down = mem.GetBit(SlcAddress.Parse("O:2/1"));
            bool closeDoor = mem.GetBit(SlcAddress.Parse("O:2/2"));

            // doors: solenoid energized closes, de-energized opens
            if (closeDoor) DoorOpen = Math.Max(0.0, DoorOpen - dt / 0.7);
            else DoorOpen = Math.Min(1.0, DoorOpen + dt / 0.7);

            bool doorClosed = DoorOpen <= 0.001;
            if (doorClosed)
            {
                if (up) CarPos = Math.Min(Floors, CarPos + MoveSpeed * dt);
                if (down) CarPos = Math.Max(1.0, CarPos - MoveSpeed * dt);
            }

            // encoder word for the tracking subroutine
            mem.SetWord(SlcAddress.Parse("I:5"), (ushort)EncoderValue);
        }
    }
}
