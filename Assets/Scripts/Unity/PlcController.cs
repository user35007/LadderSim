// PlcController: MonoBehaviour that owns the PLC memory + scanner + the active
// simulation, drives the scan cycle at a fixed rate, and exposes state for the
// IMGUI layer. Lab registry mirrors the original Simulations menu.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression bodies).
using System;
using System.Collections.Generic;
using UnityEngine;
using LadderSim.Engine;
using LadderSim.Sim;

namespace LadderSim.Unity
{
    public class PlcController : MonoBehaviour
    {
        public PlcMemory Memory;
        public PlcScanner Scanner;
        public LadderProgram Program;
        public SiloSim Silo;
        public DoorSim Door;
        public TrafficSim Traffic;
        public ElevatorSim Elevator;
        public BottleSim Bottle;
        public CompressorSim Compressor;
        public BatchSim Batch;

        // Simulations-menu index of the active lab (0 = welcome, 2 = door, ...).
        public int Lab = 2;

        public PlcMode Mode = PlcMode.Run;
        public double ScanInterval = 0.02;   // 50 Hz scan
        public string ProgramName = "LAD 2";

        private double _accumulator;
        private bool _startPulse;
        private bool _stopPulse;
        private bool _dOpenPulse, _dClosePulse, _dStopPulse;

        // Momentary panel buttons queued by the canvases (address -> pressed).
        private readonly Dictionary<string, bool> _pulses = new Dictionary<string, bool>();

        // Cached addresses for the silo I/O (parsed once).
        private SlcAddress _aStart, _aStop, _aMotor, _aValve, _aRun, _aFill, _aFull, _aProx, _aLevel;

        public int ScanCount { get { return Scanner != null ? Scanner.ScanCount : 0; } }

        void Awake()
        {
            // Keep scanning and simulating even when the window is not focused.
            Application.runInBackground = true;
            Screen.SetResolution(1552, 801, false);
            QualitySettings.vSyncCount = 0;

            _aStart = SlcAddress.Parse("I:1/0");
            _aStop = SlcAddress.Parse("I:1/1");
            _aMotor = SlcAddress.Parse("O:2/0");
            _aValve = SlcAddress.Parse("O:2/1");
            _aRun = SlcAddress.Parse("O:2/2");
            _aFill = SlcAddress.Parse("O:2/3");
            _aFull = SlcAddress.Parse("O:2/4");
            _aProx = SlcAddress.Parse("I:1/3");
            _aLevel = SlcAddress.Parse("I:1/4");

            // The original app starts on the door lab with an empty LAD 2.
            LoadDoorLab();
        }

        public string LoadDiag = "not-run";

        // ---- lab loading ----

        private void Install(LadderProgram program)
        {
            Memory = new PlcMemory();
            Program = program != null ? program : Programs.NewEmpty();
            Scanner = new PlcScanner(Memory, Program);
            Scanner.Mode = Mode;
            Scanner.ResetTransients();
            Silo = null; Door = null; Traffic = null; Elevator = null;
            Bottle = null; Compressor = null; Batch = null;
            _pulses.Clear();
            _startPulse = false; _stopPulse = false;
            ProgramName = Program.MainFile != null ? Program.MainFile.Name : "LAD 2";
        }

        // Simulations-menu index -> lab. Returns false for entries that are not
        // labs (welcome / resets).
        public bool LoadLab(int menuIndex)
        {
            switch (menuIndex)
            {
                case 1:
                    Install(Programs.NewIoDemo());
                    Lab = 1;
                    LoadDiag = "io rungs=" + RungCount();
                    return true;
                case 2:
                    LoadDoorLabDemo();
                    return true;
                case 3:
                    LoadSiloProgram();
                    return true;
                case 4:
                    Install(Programs.NewTrafficDemo());
                    Traffic = new TrafficSim();
                    Lab = 4;
                    LoadDiag = "traffic rungs=" + RungCount();
                    return true;
                case 5:
                    Install(Programs.NewBatchDemo());
                    Batch = new BatchSim();
                    Memory.SetBit(SlcAddress.Parse("I:1/1"), true);   // NC stop held
                    Lab = 5;
                    LoadDiag = "batch rungs=" + RungCount();
                    return true;
                case 6:
                    Install(Programs.NewBcdDemo());
                    Lab = 6;
                    LoadDiag = "bcd rungs=" + RungCount();
                    return true;
                case 7:
                    Install(Programs.NewCompressorDemo());
                    Compressor = new CompressorSim();
                    Memory.SetBit(SlcAddress.Parse("I:1/1"), true);   // NC stop held
                    Lab = 7;
                    LoadDiag = "compressor rungs=" + RungCount();
                    return true;
                case 8:
                    Install(Programs.NewBottleDemo());
                    Bottle = new BottleSim();
                    Memory.SetBit(SlcAddress.Parse("I:1/1"), true);   // NC stop held
                    Lab = 8;
                    LoadDiag = "bottle rungs=" + RungCount();
                    return true;
                case 9:
                    Install(Programs.NewElevatorDemo());
                    Elevator = new ElevatorSim();
                    Lab = 9;
                    LoadDiag = "elevator files=" + Program.Files.Count;
                    return true;
            }
            return false;
        }

        private int RungCount()
        {
            return Program != null && Program.MainFile != null ? Program.MainFile.Rungs.Count : 0;
        }

        public void LoadSiloProgram()
        {
            Install(null);
            TextAsset ta = Resources.Load("silo") as TextAsset;
            if (ta != null) Program = RslCodec.Parse(ta.text);
            if (Program == null) Program = new LadderProgram();
            Scanner = new PlcScanner(Memory, Program);
            Scanner.Mode = Mode;
            Scanner.ResetTransients();
            Silo = new SiloSim();
            Lab = 3;
            Memory.SetBit(_aStop, true);
            Memory.SetBit(_aStart, false);
            Silo.SyncInputs(Memory);
            ProgramName = Program.MainFile != null ? Program.MainFile.Name : "LAD 2";
            LoadDiag = "silo files=" + Program.Files.Count + " rungs=" + RungCount();
        }

        // The door lab ships without a program: one empty rung (END), like the original.
        public void LoadDoorLab()
        {
            Install(Programs.NewEmpty());
            Door = new DoorSim();
            Lab = 2;
            LoadDiag = "door files=" + Program.Files.Count + " rungs=" + RungCount();
        }

        public static LadderProgram NewEmptyProgram()
        {
            return Programs.NewEmpty();
        }

        // Door lab entered from the Simulations menu gets a small working demo program
        // (buttons drive the door, lamps follow the limits). Startup stays empty,
        // matching the original's startup state.
        public void LoadDoorLabDemo()
        {
            Install(Programs.NewDoorDemo());
            Door = new DoorSim();
            Lab = 2;
            LoadDiag = "door-demo rungs=" + RungCount();
        }

        public static LadderProgram NewDoorDemoProgram()
        {
            return Programs.NewDoorDemo();
        }

        public void LoadProgramText(string rslText, string displayName)
        {
            Install(RslCodec.Parse(rslText));
            ProgramName = displayName;
        }

        // Restore program text while keeping the active lab: Install() drops the
        // sim objects, so undo / file open / file new rebuild them afterwards.
        // The sim-construction lines mirror the LoadLab cases above.
        public void LoadProgramTextKeepLab(string rslText, string displayName)
        {
            LoadProgramText(rslText, displayName);
            switch (Lab)
            {
                case 1: break;   // I/O lab: mirror rungs only
                case 2: Door = new DoorSim(); break;
                case 3:
                    Silo = new SiloSim();
                    Memory.SetBit(_aStop, true);
                    Memory.SetBit(_aStart, false);
                    Silo.SyncInputs(Memory);
                    break;
                case 4: Traffic = new TrafficSim(); break;
                case 5:
                    Batch = new BatchSim();
                    Memory.SetBit(SlcAddress.Parse("I:1/1"), true);   // NC stop held
                    break;
                case 6: break;   // BCD lab: panel only
                case 7:
                    Compressor = new CompressorSim();
                    Memory.SetBit(SlcAddress.Parse("I:1/1"), true);   // NC stop held
                    break;
                case 8:
                    Bottle = new BottleSim();
                    Memory.SetBit(SlcAddress.Parse("I:1/1"), true);   // NC stop held
                    break;
                case 9: Elevator = new ElevatorSim(); break;
            }
        }

        // ---- Simulations-menu resets ----

        public void ResetSimulation()
        {
            if (Silo != null) Silo = new SiloSim();
            if (Door != null) Door = new DoorSim();
            if (Traffic != null) Traffic = new TrafficSim();
            if (Elevator != null) Elevator = new ElevatorSim();
            if (Bottle != null) Bottle = new BottleSim();
            if (Compressor != null) Compressor = new CompressorSim();
            if (Batch != null) Batch = new BatchSim();
            if (Scanner != null) Scanner.ResetTransients();
            _pulses.Clear();
        }

        public void ResetTimersAndCounters()
        {
            if (Memory == null) return;
            for (int i = 0; i <= 255; i++)
            {
                TimerElement t = Memory.GetTimer(4, i);
                t.Accumulated = 0; t.En = false; t.Tt = false; t.Dn = false; t.AccFrac = 0;
                CounterElement c = Memory.GetCounter(5, i);
                c.Accumulated = 0; c.Cu = false; c.Cd = false; c.Dn = false; c.Ov = false;
            }
            if (Scanner != null) Scanner.ResetTransients();
        }

        public void ClearAllDataFiles()
        {
            if (Memory == null) return;
            for (int i = 0; i <= 15; i++)
            {
                Memory.SetWord(SlcAddress.Parse("B3:" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)), 0);
                Memory.SetWord(SlcAddress.Parse("N7:" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)), 0);
                Memory.SetWord(SlcAddress.Parse("N9:" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)), 0);
                Memory.SetWord(SlcAddress.Parse("N10:" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)), 0);
            }
        }

        // ---- momentary operator inputs ----

        public void PressInput(string address)
        {
            _pulses[address] = true;
        }

        // N.C. pushbutton: the resting bit is true; a press drives it false.
        public void PressNCInput(string address)
        {
            _pulses[address] = false;
        }

        private bool _autoStartChecked;

        void Update()
        {
            if (!_autoStartChecked && Time.time > 0.5f)
            {
                _autoStartChecked = true;
                string[] args = System.Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "-silolab") LoadSiloProgram();
                    if (args[i] == "-doordemo" && Door != null && Program != null && Program.MainFile != null && Program.MainFile.Rungs.Count == 1)
                    {
                        LoadDoorLabDemo();
                    }
                    // -lab N: load a Simulations-menu lab directly (verification hook).
                    if (args[i] == "-lab" && i + 1 < args.Length)
                    {
                        int lab;
                        if (int.TryParse(args[i + 1], out lab)) LoadLab(lab);
                    }
                    if (args[i] == "-autostart")
                    {
                        if (Door != null) PressDoorOpen();
                        else PressStart();
                        break;
                    }
                }
            }

            if (Mode != PlcMode.Run || Scanner == null) return;
            _accumulator += Time.deltaTime;
            int guard = 0;
            while (_accumulator >= ScanInterval && guard < 12)
            {
                _accumulator -= ScanInterval;
                guard++;
                StepScan(ScanInterval);
            }
            // Comms > Mode > Test Single: one scan cycle, then halt.
            if (_singleScanPending)
            {
                _singleScanPending = false;
                SetMode(PlcMode.Program);
            }
        }

        private bool _singleScanPending;

        public void RequestSingleScan()
        {
            _singleScanPending = true;
            SetMode(PlcMode.Run);
        }

        private void StepScan(double delta)
        {
            // Momentary operator inputs (silo lab).
            if (Silo != null)
            {
                Memory.SetBit(_aStart, _startPulse);
                Memory.SetBit(_aStop, !_stopPulse);
                _startPulse = false;
                _stopPulse = false;
            }

            if (Door != null)
            {
                // Door operator buttons: Open/Close momentary, Stop NC (held high).
                Memory.SetBit(SlcAddress.Parse("I:1/2"), !_dStopPulse);
                Memory.SetBit(SlcAddress.Parse("I:1/0"), _dOpenPulse);
                Memory.SetBit(SlcAddress.Parse("I:1/1"), _dClosePulse);
                _dOpenPulse = false;
                _dClosePulse = false;
                _dStopPulse = false;
            }

            // Panel buttons queued by any canvas: one-scan pulses.
            if (_pulses.Count > 0)
            {
                string[] keys = new string[_pulses.Count];
                _pulses.Keys.CopyTo(keys, 0);
                for (int i = 0; i < keys.Length; i++)
                {
                    Memory.SetBit(SlcAddress.Parse(keys[i]), true);
                }
                _pulses.Clear();
            }

            Scanner.Scan(delta);
            if (Silo != null) Silo.Tick(Memory, delta);
            if (Door != null) Door.Tick(Memory, delta);
            if (Traffic != null) Traffic.Tick(Memory, delta);
            if (Elevator != null) Elevator.Tick(Memory, delta);
            if (Bottle != null) Bottle.Tick(Memory, delta);
            if (Compressor != null) Compressor.Tick(Memory, delta);
            if (Batch != null) Batch.Tick(Memory, delta);
        }

        public void PressStart() { _startPulse = true; }
        public void PressStop() { _stopPulse = true; }
        public void PressDoorOpen() { _dOpenPulse = true; }
        public void PressDoorClose() { _dClosePulse = true; }
        public void PressDoorStop() { _dStopPulse = true; }

        public void SetMode(PlcMode mode)
        {
            Mode = mode;
            if (Scanner != null) { Scanner.Mode = mode; Scanner.ResetTransients(); }
        }

        // ---- State accessors for the UI ----
        public bool GetBit(string address) { return Memory.GetBit(SlcAddress.Parse(address)); }
        public ushort GetWord(string address) { return Memory.GetWord(SlcAddress.Parse(address)); }
        public bool MotorOn { get { return Memory.GetBit(_aMotor); } }
        public bool ValveOn { get { return Memory.GetBit(_aValve); } }
        public bool RunLight { get { return Memory.GetBit(_aRun); } }
        public bool FillLight { get { return Memory.GetBit(_aFill); } }
        public bool FullLight { get { return Memory.GetBit(_aFull); } }
        public bool ProxSwitch { get { return Memory.GetBit(_aProx); } }
        public bool LevelSensor { get { return Memory.GetBit(_aLevel); } }
        public bool StartPressed { get { return Memory.GetBit(_aStart); } }
        public bool StopPressed { get { return !Memory.GetBit(_aStop); } }
    }
}
