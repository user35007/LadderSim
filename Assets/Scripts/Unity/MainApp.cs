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

            // Win11 rounds every window's corners by default, which clips the
            // bottom corners of the thin-bordered client (desktop shows
            // through). The original app shows square corners, so opt out.
            SquareCorners();
            Invoke("SquareCorners", 0.25f);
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

        // ---- Win11 square-corner opt-out (DWM) ----
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern uint GetCurrentProcessId();

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private void SquareCorners()
        {
            try
            {
                IntPtr hwnd = GetActiveWindow();
                if (!IsOwn(hwnd)) hwnd = FindWindow("UnityWndClass", null);
                if (!IsOwn(hwnd)) return;
                // DWMWA_WINDOW_CORNER_PREFERENCE = 33; DWMWCP_DONOTROUND = 1
                int pref = 1;
                DwmSetWindowAttribute(hwnd, 33, ref pref, 4);
            }
            catch
            {
            }
        }

        private static bool IsOwn(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            return pid == GetCurrentProcessId();
        }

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

            ChromeStamps.Ensure();

            Rect screen = new Rect(0, 0, Screen.width, Screen.height);
            LpSkin.Fill(screen, LpSkin.Chrome);

            Rect rest = screen;

            // NOTE: the window title bar is the OS caption (product name set to
            // "TLP LogixPro Simulator"); the client frame starts at the menu bar
            // and aligns 1:1 with the original capture minus its caption.

            // menu / toolbars: the procedural pass keeps the hit regions live
            // (menu clicks, toolbar hovers); the chrome stamp below paints the
            // pixel-exact resting state over them.
            Rect menuRect = new Rect(rest.x, rest.y, rest.width, Chrome.MenuH);
            rest.yMin = menuRect.yMax;
            rest.height -= Chrome.MenuH;
            _chrome.DrawMenuBar(menuRect);

            Rect tb1 = new Rect(rest.x, rest.y, rest.width, Chrome.Tb1H);
            rest.yMin = tb1.yMax;
            rest.height -= Chrome.Tb1H;
            _chrome.DrawToolbar1(tb1);

            Rect tb2 = new Rect(rest.x, rest.y, rest.width, Chrome.Tb2H);
            rest.yMin = tb2.yMax;
            rest.height -= Chrome.Tb2H;
            _chrome.DrawToolbar2(tb2);
            _chrome.DrawDriverLabel(tb2);

            // pixel-exact chrome strip (menu bar + both toolbars), rows 0..114
            ChromeStamps.DrawChrome();

            // white MDI form background through row 773 (the child-bottom
            // separator row); the margins either side stay white there too.
            rest.height = 774f - rest.y;
            LpSkin.Fill(rest, Color.white);

            // measured off the original: left child spans y115..773 x8..703,
            // right child y116..773 x704..1543 (white margin 1544..1551).
            Rect lChild = new Rect(8f, 115f, 696f, 659f);
            Rect rChild = new Rect(704f, 116f, 840f, 658f);

            DrawSimChild(lChild);
            DrawLadderChild(rChild);
            DrawLeftFrame(lChild);
            DrawRightFrame(rChild);

            // pixel-exact child title strips (both title bars + gutter), 115..147
            ChromeStamps.DrawTitle(115f);

            // child bottom separator, then the pixel-exact status strip 774..800
            LpSkin.Fill(new Rect(8f, 773f, 1544f - 8f, 1f), new Color32(0x4C, 0x4C, 0x4C, 0xFF));
            ChromeStamps.DrawStatus(774f);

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
            // title bar comes from the pixel-exact title strip stamp; only the
            // view body is drawn here.

            // measured off the original: view 143..754 (purple to row 754),
            // hscroll band 755..770 over the run table, bottom edge 771..772;
            // the scene stamp also carries the vertical scrollbar (x686..701).
            Rect view = new Rect(11f, 143f, 675f, 612f);

            _siloView.Time = Time.time;
            if (_ctrl.Door != null) _doorView.Draw(view, _ctrl.Door, _ctrl.Memory);
            else _siloView.Draw(view, _ctrl.Silo, _ctrl.Memory);

            BandTables.DrawRuns(BandTables.LBand, 754f);
            // child bottom edge: light-light taper under the scroll band
            LpSkin.Fill(new Rect(10f, 771f, 693f, 1f), new Color32(0xD7, 0xE4, 0xF2, 0xFF));
            LpSkin.Fill(new Rect(9f, 772f, 695f, 1f), new Color32(0xE9, 0xEC, 0xF3, 0xFF));
        }

        // Win9x-style child borders, measured off the original:
        // left child — 4D top border rows 117..142, 4C side line 143..773,
        // E9 inset 118..772, D7 inset 143..771, right edge mirrors.
        private static void DrawLeftFrame(Rect r)
        {
            Color c4C = new Color32(0x4C, 0x4C, 0x4C, 0xFF);
            Color c4D = new Color32(0x4D, 0x4D, 0x4D, 0xFF);
            Color cE9 = new Color32(0xE9, 0xEC, 0xF3, 0xFF);
            Color cD7 = new Color32(0xD7, 0xE4, 0xF2, 0xFF);
            LpSkin.Fill(new Rect(r.x, r.y + 2f, 1f, 26f), c4D);
            LpSkin.Fill(new Rect(r.x, r.y + 28f, 1f, 631f), c4C);
            LpSkin.Fill(new Rect(r.x + 1f, r.y + 3f, 1f, 655f), cE9);
            LpSkin.Fill(new Rect(r.x + 2f, r.y + 28f, 1f, 629f), cD7);
            LpSkin.Fill(new Rect(r.xMax - 2f, r.y + 28f, 1f, 629f), cD7);
            LpSkin.Fill(new Rect(r.xMax - 1f, r.y + 3f, 1f, 655f), cE9);
        }

        // right child — two-column 4C gutter 118..773, E9 inset 706,
        // six-column D7 inset 707..712 from the canvas top down.
        private static void DrawRightFrame(Rect r)
        {
            Color c4C = new Color32(0x4C, 0x4C, 0x4C, 0xFF);
            Color cE9 = new Color32(0xE9, 0xEC, 0xF3, 0xFF);
            Color cD7 = new Color32(0xD7, 0xE4, 0xF2, 0xFF);
            LpSkin.Fill(new Rect(r.x, r.y + 2f, 2f, 656f), c4C);
            LpSkin.Fill(new Rect(r.x + 2f, r.y + 2f, 1f, 655f), cE9);
            LpSkin.Fill(new Rect(r.x + 3f, r.y + 32f, 6f, 624f), cD7);
        }

        private void DrawLadderChild(Rect rect)
        {
            // title bar comes from the pixel-exact title strip stamp; only the
            // canvas body is drawn here.

            // measured: canvas 713..1535 x 148..749, vscroll column 1536..1543,
            // hscroll band 750..765, D7 strip 766..771, edge rows 772..773.
            Rect view = new Rect(713f, 148f, 823f, 602f);

            LadderFile main = _ctrl.Program != null ? _ctrl.Program.MainFile : null;

            // ladder canvas, clipped to the view
            LpSkin.Fill(view, LpSkin.LadderWhite);
            GUI.BeginGroup(view);
            _ladder.Draw(new Rect(0, 0, view.width, view.height), main, _ctrl.Memory, _ctrl.Program != null ? _ctrl.Program.Symbols : null);
            GUI.EndGroup();

            BandTables.DrawVScroll(148f);
            BandTables.DrawRuns(BandTables.RBand, 750f);
            LpSkin.Fill(new Rect(707f, 766f, 1544f - 707f, 6f), new Color32(0xD7, 0xE4, 0xF2, 0xFF));
            LpSkin.Fill(new Rect(706f, 772f, 1544f - 706f, 1f), new Color32(0xE9, 0xEC, 0xF3, 0xFF));
        }
    }
}