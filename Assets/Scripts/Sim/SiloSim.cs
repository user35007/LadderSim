// Silo physical simulation: conveyor + box + fill valve + sensors.
// Pure C# (no UnityEngine) so the PLC+physics loop can be unit-tested with dotnet.
//
// PLC <-> physics contract (matches the shipped silo.rsl I/O map):
//   reads outputs:  O:2/0 Motor, O:2/1 Solenoid Valve
//   writes inputs:  I:1/3 Prox Switch (box at fill area), I:1/4 Level Sensor (box full)
using System;
using LadderSim.Engine;

namespace LadderSim.Sim
{
    public sealed class SiloSim
    {
        // Geometry / rates (tuned for a readable demo).
        public const double ConveyorSpeed = 0.16;   // conveyor fractions per second
        public const double FillStart = 0.50;       // box position where fill area begins
        public const double FillEnd = 0.70;         // box position where fill area ends
        public const double FillRate = 0.55;        // fill level per second while valve open
        public const double FullThreshold = 0.99;   // level sensor trips here

        // State
        public double BoxPosition;      // 0..1 along the conveyor
        public double FillLevel;        // 0..1 material in the box
        public int BoxesFilled;
        public double BeltOffset;       // repeating belt-tread phase (advances with the motor)

        // Mirrored I/O (updated each step)
        public bool MotorOn;
        public bool ValveOn;
        public bool ProxSwitch;
        public bool LevelSensor;

        private static readonly SlcAddress AddrMotor = new SlcAddress('O', 0, 2, 0, null);   // O:2/0
        private static readonly SlcAddress AddrValve = new SlcAddress('O', 0, 2, 1, null);   // O:2/1
        private static readonly SlcAddress AddrProx = new SlcAddress('I', 0, 1, 3, null);   // I:1/3
        private static readonly SlcAddress AddrLevel = new SlcAddress('I', 0, 1, 4, null);  // I:1/4

        public SiloSim()
        {
            Reset();
        }

        public void Reset()
        {
            BoxPosition = 0.0;
            FillLevel = 0.0;
            BoxesFilled = 0;
            BeltOffset = 0.0;
            MotorOn = false;
            ValveOn = false;
            ProxSwitch = false;
            LevelSensor = false;
        }

        // Read the PLC output image into sim state.
        public void ApplyOutputs(PlcMemory mem)
        {
            MotorOn = mem.GetBit(AddrMotor);
            ValveOn = mem.GetBit(AddrValve);
        }

        // Advance the physical world by delta seconds using the current motor/valve state.
        public void Step(double delta)
        {
            if (delta <= 0) return;

            // Conveyor moves the box when the motor is energized.
            if (MotorOn)
            {
                BoxPosition += ConveyorSpeed * delta;
                BeltOffset += ConveyorSpeed * delta;
                if (BoxPosition >= 1.0)
                {
                    BoxPosition -= 1.0;      // a new empty box arrives
                    FillLevel = 0.0;
                    BoxesFilled++;
                }
            }

            // Prox switch detects the box sitting in the fill area.
            ProxSwitch = (BoxPosition >= FillStart && BoxPosition <= FillEnd);

            // Valve fills the box only while it is in the fill area.
            if (ValveOn && ProxSwitch)
            {
                FillLevel += FillRate * delta;
                if (FillLevel > 1.0) FillLevel = 1.0;
            }

            // Level sensor trips when the box is full.
            LevelSensor = FillLevel >= FullThreshold;
        }

        // Write the sim's sensor states into the PLC input image.
        public void SyncInputs(PlcMemory mem)
        {
            mem.SetBit(AddrProx, ProxSwitch);
            mem.SetBit(AddrLevel, LevelSensor);
        }

        // One coupled tick: apply outputs -> step physics -> sync inputs.
        // (Call plc.Scan() between SyncInputs and the next ApplyOutputs in the runner.)
        public void Tick(PlcMemory mem, double delta)
        {
            ApplyOutputs(mem);
            Step(delta);
            SyncInputs(mem);
        }
    }
}