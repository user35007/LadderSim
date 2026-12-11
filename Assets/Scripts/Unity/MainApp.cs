// MainApp: composes the LogixPro-look replica: menu bar, toolbars, instruction palette,
// MDI-style child windows (process sim + graphical ladder), status bar.
// Unity 4.5-compatible C# (no interpolation, no ?., no expression-bodied members).
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using LadderSim.Engine;

namespace LadderSim.Unity
{
    public class MainApp : MonoBehaviour
    {
        private PlcController _ctrl;
        private Chrome _chrome = new Chrome();
        private LadderCanvas _ladder = new LadderCanvas();
        private SiloCanvas _siloView = new SiloCanvas();
        private DoorCanvas _doorView = new DoorCanvas();

        // ---- debug telemetry / self-capture ----
        private bool _telemetryEnabled = false;
        private bool _captureEnabled = false;
        private float _telemetryTimer;
        private int _captureCount;

        void Start()
        {
            // the borderless window may never grab foreground; without this the
            // frame loop (and capture) stalls whenever focus is elsewhere
            Application.runInBackground = true;
            _ctrl = GetComponent<PlcController>();
            if (_ctrl == null) _ctrl = gameObject.AddComponent<PlcController>();

            string[] args = System.Environment.GetCommandLineArgs();
            foreach (string a in args)
            {
                if (a == "-telemetry") _telemetryEnabled = true;
                if (a == "-capture") _captureEnabled = true;
            }

            _doorView.OnButton = delegate(int b)
            {
                if (b == 0) _ctrl.PressDoorOpen();
                else if (b == 1) _ctrl.PressDoorClose();
                else if (b == 2) _ctrl.PressDoorStop();
            };
            Mark("start");
        }

        private int _guiFrames;

        private static void Mark(string s)
        {
            try
            {
                System.IO.File.AppendAllText(
                    System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.Combine(Application.dataPath, ".."), "debug_markers.txt")),
                    s + "\n");
            }
            catch
            {
            }
        }

        void Update()
        {
            if (!_telemetryEnabled && !_captureEnabled) return;

            if (_telemetryEnabled)
            {
                _telemetryTimer += Time.deltaTime;
                if (_telemetryTimer >= 1.0f)
                {
                    _telemetryTimer = 0f;
                    WriteTelemetry();
                }
            }

            // Capture frames early: occluded runs stall the frame loop unpredictably.
            if (_captureEnabled && _captureCount < 4 && Time.time > 1.2f + _captureCount * 1.6f)
            {
                // absolute path: relative names land in the caller's cwd
                Application.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath, "capture" + _captureCount + ".png"));
                _captureCount++;
            }
        }

        private void WriteTelemetry()
        {
            if (_ctrl == null || _ctrl.Memory == null) return;
            try
            {
                string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.Combine(Application.dataPath, ".."), "runtime_state.txt"));
                System.IO.StreamWriter w = new System.IO.StreamWriter(path);
                w.WriteLine("time=" + Time.time.ToString("F2"));
                w.WriteLine("args=" + string.Join(" ", System.Environment.GetCommandLineArgs()));
                w.WriteLine("diag=" + _ctrl.LoadDiag);
                w.WriteLine("scan=" + _ctrl.ScanCount.ToString());
                if (_ctrl.Silo != null)
                {
                    w.WriteLine("box=" + _ctrl.Silo.BoxPosition.ToString("F3"));
                    w.WriteLine("fill=" + _ctrl.Silo.FillLevel.ToString("F3"));
                    w.WriteLine("boxes=" + _ctrl.Silo.BoxesFilled.ToString());
                }
                if (_ctrl.Door != null)
                {
                    w.WriteLine("doorpos=" + _ctrl.Door.Position.ToString("F3"));
                }
                w.WriteLine("motor=" + (_ctrl.MotorOn ? 1 : 0) + " valve=" + (_ctrl.ValveOn ? 1 : 0) + " run=" + (_ctrl.RunLight ? 1 : 0) + " fillLight=" + (_ctrl.FillLight ? 1 : 0) + " full=" + (_ctrl.FullLight ? 1 : 0));
                w.WriteLine("prox=" + (_ctrl.ProxSwitch ? 1 : 0) + " level=" + (_ctrl.LevelSensor ? 1 : 0));
                w.Close();
            }
            catch
            {
                // telemetry is best-effort
            }
        }

        void OnGUI()
        {
            try
            {
                OnGUIInner();
            }
            catch (System.Exception e)
            {
                Mark("gui-exception: " + e);
            }
        }

        void OnGUIInner()
        {
            if (_guiFrames % 60 == 0) Mark("gui");
            _guiFrames++;
            if (_ctrl == null || _ctrl.Memory == null) return;
            LpUi.Ensure();

            // Simulations menu lab switching.
            if (_chrome.OpenSimLab >= 0)
            {
                int lab = _chrome.OpenSimLab;
                _chrome.OpenSimLab = -1;
                if (lab == 0) _ctrl.LoadSiloProgram();
                else if (lab == 1) _ctrl.LoadDoorLabDemo();
            }

            Rect screen = new Rect(0, 0, Screen.width, Screen.height);
            LpSkin.Fill(screen, LpSkin.Chrome);

            Rect rest = screen;

            // NOTE: the window title bar is the OS caption (product name set to
            // "TLP LogixPro Simulator"); the client frame starts at the menu bar
            // and aligns 1:1 with the original capture minus its 31px caption.

            // menu bar
            Rect menuRect = new Rect(rest.x, rest.y, rest.width, Chrome.MenuH);
            rest.yMin = menuRect.yMax;
            rest.height -= Chrome.MenuH;
            _chrome.DrawMenuBar(menuRect);

            // toolbar row 1
            Rect tb1 = new Rect(rest.x, rest.y, rest.width, Chrome.Tb1H);
            rest.yMin = tb1.yMax;
            rest.height -= Chrome.Tb1H;
            _chrome.DrawToolbar1(tb1);

            // toolbar row 2 (includes the driver label at bottom-left)
            Rect tb2 = new Rect(rest.x, rest.y, rest.width, Chrome.Tb2H);
            rest.yMin = tb2.yMax;
            rest.height -= Chrome.Tb2H;
            _chrome.DrawToolbar2(tb2);
            _chrome.DrawDriverLabel(tb2);

            // status bar (bottom)
            Rect statusRect = new Rect(0, screen.yMax - Chrome.StatusH, screen.width, Chrome.StatusH);
            rest.height = statusRect.y - rest.y;

            // MDI area: light form margin around a dark MDI client
            LpSkin.Fill(rest, LpSkin.Chrome);
            Rect mdi = new Rect(rest.x + 8, rest.y + 2, rest.width - 16, rest.height - 9);
            LpSkin.Fill(mdi, LpSkin.MdiBack);

            // measured off the original: left child spans x 9..703 so the sim
            // canvas (content inset +2, scrollbar 16) lands its purple frame at
            // 11..685 like the capture
            float childW = 694f;
            Rect lChild = new Rect(mdi.x + 1, mdi.y, childW, mdi.height);
            Rect rChild = new Rect(lChild.xMax + 4, mdi.y, mdi.width - childW - 5, mdi.height);

            DrawSimChild(lChild);
            DrawLadderChild(rChild);

            _chrome.DrawStatusBar(statusRect, "XIC = Examine a bit for an On condition", FileTabs(), "2:000", "1");

            // dropdowns paint last (topmost)
            _chrome.DrawOpenDropdown(menuRect);
        }

        // The original always shows the main file tab plus SBR 3..9.
        private string[] FileTabs()
        {
            string main = "LAD 2";
            if (_ctrl.Program != null && _ctrl.Program.MainFile != null && _ctrl.Program.MainFile.Name.Length > 0)
                main = _ctrl.Program.MainFile.Name.TrimEnd(':');
            string[] tabs = new string[8];
            tabs[0] = main;
            for (int i = 0; i < 7; i++) tabs[i + 1] = "SBR " + (3 + i).ToString();
            return tabs;
        }

        private void DrawSimChild(Rect rect)
        {
            Rect content;
            _chrome.DrawChildTitle(rect, "ProSim Simulations", out content);

            // the sim canvas scrolls: reserving bars like the original
            Rect body = new Rect(content.x + 2, content.y, content.width - 4, content.height - 2);
            Rect view = new Rect(body.x, body.y, body.width - 16, body.height - 16);

            _chrome.ScrollV(new Rect(view.xMax, body.y, 16, body.height), 0f, view.height, view.height);
            _chrome.ScrollHStatic(new Rect(view.x, view.yMax, view.width, 16));

            _siloView.Time = Time.time;
            if (_ctrl.Door != null) _doorView.Draw(view, _ctrl.Door, _ctrl.Memory);
            else _siloView.Draw(view, _ctrl.Silo, _ctrl.Memory);
        }

        private void DrawLadderChild(Rect rect)
        {
            Rect content;
            _chrome.DrawChildTitle(rect, _ctrl.ProgramName + ":", out content);
            Rect body = content;

            // scroll bars eat 16px on right and bottom
            Rect view = new Rect(body.x, body.y, body.width - 16, body.height - 16);

            LadderFile main = _ctrl.Program != null ? _ctrl.Program.MainFile : null;
            float contentH = _ladder.ContentHeight(main);

            // ladder canvas
            LpSkin.Fill(view, LpSkin.LadderWhite);
            _ladder.ScrollY = _chrome.ScrollV(new Rect(view.xMax, body.y, 16, body.height), _ladder.ScrollY, view.height, contentH);
            DrawScrollH(new Rect(view.x, view.yMax, view.width, 16), view.width, contentH);

            // clip: redraw canvas clipped to view by temporarily restricting draw area
            GUI.BeginGroup(view);
            _ladder.Draw(new Rect(0, 0, view.width, view.height), main, _ctrl.Memory, _ctrl.Program != null ? _ctrl.Program.Symbols : null);
            GUI.EndGroup();
        }

        private void DrawScrollH(Rect rect, float viewW, float contentH)
        {
            LpSkin.Fill(rect, LpSkin.Chrome);
            // arrow buttons (raised faces)
            LpSkin.Raised(new Rect(rect.x, rect.y, 16, rect.height));
            LpSkin.Raised(new Rect(rect.xMax - 16, rect.y, 16, rect.height));
            float cy = rect.y + rect.height / 2f;
            // left-pointing arrow
            float lcx = rect.x + 8;
            for (int i = 0; i <= 3; i++)
            {
                int h = 1 + i * 2;
                LpSkin.Fill(new Rect(lcx - 3 + i, cy - h / 2f + 0.5f, 1, h), LpSkin.Black);
            }
            // right-pointing arrow
            float rcx = rect.xMax - 8;
            for (int i = 0; i <= 3; i++)
            {
                int h = 1 + i * 2;
                LpSkin.Fill(new Rect(rcx + 2 - i, cy - h / 2f + 0.5f, 1, h), LpSkin.Black);
            }
            // track + thumb (content fits horizontally: full-width thumb)
            Rect thumb = new Rect(rect.x + 17, rect.y + 1, rect.width - 34, rect.height - 2);
            LpSkin.Fill(thumb, LpSkin.FaceGray);
        }
    }
}