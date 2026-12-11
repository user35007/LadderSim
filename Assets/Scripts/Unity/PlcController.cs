// PlcController: MonoBehaviour that owns the PLC memory + scanner + active simulation,
// drives the scan cycle at a fixed rate, and exposes state for the IMGUI layer.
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

        // 0 = silo lab, 1 = door lab (the original's startup lab).
        public int Lab = 1;

        public PlcMode Mode = PlcMode.Run;
        public double ScanInterval = 0.02;   // 50 Hz scan
        public string ProgramName = "LAD 2";

        private double _accumulator;
        private bool _startPulse;
        private bool _stopPulse;

        // Cached addresses for the silo I/O (parsed once).
        private SlcAddress _aStart, _aStop, _aMotor, _aValve, _aRun, _aFill, _aFull, _aProx, _aLevel;
        // Cached addresses for the door lab operator buttons.
        private SlcAddress _dOpen, _dClose, _dStop;
        private bool _dOpenPulse, _dClosePulse, _dStopPulse;

        public int ScanCount { get { return Scanner != null ? Scanner.ScanCount : 0; } }

        void Awake()
        {
            // Keep scanning and simulating even when the window is not focused.
            Application.runInBackground = true;
            // Windowed at the original app's captured client size so the layout
            // metrics line up 1:1 with the reference capture.
            // client height matches the original window's client (832 minus the
            // 31px window title bar) so replica captures line up 1:1 with the
            // original's client frame
            Screen.SetResolution(1552, 801, false);
            // Vsync off: an occluded window would otherwise block Present and stall the frame loop.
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
            _dOpen = SlcAddress.Parse("I:1/0");
            _dClose = SlcAddress.Parse("I:1/1");
            _dStop = SlcAddress.Parse("I:1/2");

            // The original app starts on the door lab with an empty LAD 2.
            LoadDoorLab();
        }

        public string LoadDiag = "not-run";

        public void LoadSiloProgram()
        {
            Memory = new PlcMemory();
            TextAsset ta = Resources.Load("silo") as TextAsset;
            LoadDiag = ta == null ? "ta-null" : "ta-len=" + ta.text.Length;
            Program = ta != null ? RslCodec.Parse(ta.text) : new LadderProgram();
            if (Program == null) Program = new LadderProgram();
            if (Program.MainFile != null)
                LoadDiag += " files=" + Program.Files.Count + " rungs=" + Program.MainFile.Rungs.Count;
            else
                LoadDiag += " files=" + Program.Files.Count + " main=null";
            Scanner = new PlcScanner(Memory, Program);
            Scanner.Mode = Mode;
            Silo = new SiloSim();
            Door = null;
            Lab = 0;
            Scanner.ResetTransients();

            // Initial input states: Stop (NC) not pressed, Start not pressed.
            Memory.SetBit(_aStop, true);
            Memory.SetBit(_aStart, false);
            Silo.SyncInputs(Memory);
            ProgramName = Program.MainFile != null ? Program.MainFile.Name : "LAD 2";
        }

        // The door lab ships without a program: one empty rung (END), like the original.
        public void LoadDoorLab()
        {
            Memory = new PlcMemory();
            Program = NewEmptyProgram();
            Scanner = new PlcScanner(Memory, Program);
            Scanner.Mode = Mode;
            Scanner.ResetTransients();
            Silo = null;
            Door = new DoorSim();
            Lab = 1;
            LoadDiag = "door files=" + Program.Files.Count + " rungs=" + Program.MainFile.Rungs.Count;
            ProgramName = "LAD 2";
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
            LoadDoorLab();
            Program = Programs.NewDoorDemo();
            Scanner = new PlcScanner(Memory, Program);
            Scanner.Mode = Mode;
            Scanner.ResetTransients();
            LoadDiag = "door-demo rungs=" + Program.MainFile.Rungs.Count;
        }

        public static LadderProgram NewDoorDemoProgram()
        {
            return Programs.NewDoorDemo();
        }

        public void LoadProgramText(string rslText, string displayName)
        {
            Memory = new PlcMemory();
            Program = RslCodec.Parse(rslText);
            Scanner = new PlcScanner(Memory, Program);
            Scanner.Mode = Mode;
            Scanner.ResetTransients();
            Silo = new SiloSim();
            ProgramName = displayName;
        }

        private bool _autoStartChecked;

        void Update()
        {
            // "-autostart" on the command line kicks the active lab once, shortly after
            // boot. "-doordemo" first swaps the empty door program for the demo ladder.
            // Used for headless verification and demos.
            if (!_autoStartChecked && Time.time > 0.5f)
            {
                _autoStartChecked = true;
                string[] args = System.Environment.GetCommandLineArgs();
                foreach (string a in args)
                {
                    if (a == "-silolab") LoadSiloProgram();
                    if (a == "-doordemo" && Door != null && Program != null && Program.MainFile != null && Program.MainFile.Rungs.Count == 1)
                    {
                        LoadDoorLabDemo();
                    }
                    if (a == "-autostart")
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
        }

        private void StepScan(double delta)
        {
            // Momentary operator inputs (silo lab only).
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
                Memory.SetBit(_dOpen, _dOpenPulse);
                Memory.SetBit(_dClose, _dClosePulse);
                Memory.SetBit(_dStop, !_dStopPulse);
                _dOpenPulse = false;
                _dClosePulse = false;
                _dStopPulse = false;
            }

            Scanner.Scan(delta);
            if (Silo != null) Silo.Tick(Memory, delta);
            else if (Door != null) Door.Tick(Memory, delta);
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
