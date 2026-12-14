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
        private IoCanvas _ioView = new IoCanvas();
        private BcdCanvas _bcdView = new BcdCanvas();
        private TrafficCanvas _trafficView = new TrafficCanvas();
        private BatchCanvas _batchView = new BatchCanvas();
        private CompressorCanvas _compressorView = new CompressorCanvas();
        private BottleCanvas _bottleView = new BottleCanvas();
        private ElevatorCanvas _elevatorView = new ElevatorCanvas();

        // modal dialogs: 0 none, 1 welcome, 2 open, 3 save-as, 4 edit instruction
        private int _dialogMode;
        private int _dialogSel = -1;
        private string[] _dialogFiles = new string[0];
        private string _dialogText = "";
        private Vector2 _dialogScroll;

        // ---- ladder editor state ----
        private int _selRung = -1;
        private int _selInstr = -1;
        private int _pendingInstr = -1;      // palette pick awaiting placement
        private int _popupKind = -1;         // right-click popup being shown
        private int _popupRung = -1;
        private int _popupInstr = -1;
        private string _instrClip = "";      // single-instruction clipboard
        private string _symbolAddr = "";     // address being named in dialog 11
        private string _clip = "";           // rung clipboard (space-joined tokens)
        private List<string> _undoStack = new List<string>();
        private int _editRung = -1;          // instruction-edit dialog target
        private int _editInstr = -1;

        // file-save name ("" = untitled, Save prompts), confirm + info payloads
        private string _savedName = "";
        private string _confirmMsg = "";
        private int _confirmAction;
        private string _infoTitle = "";
        private string[] _infoLines = new string[0];
        private float _zoom = 1f;
        private bool _scrollDrag;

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

            if (_chrome.OpenSimLab >= 0 || _chrome.FileAction >= 0 || _chrome.EditAction >= 0 ||
                _chrome.SettingsAction >= 0 || _chrome.CommsAction >= 0 || _chrome.HelpAction >= 0 || _chrome.SubPick >= 0)
                Mark("consume sim=" + _chrome.OpenSimLab + " file=" + _chrome.FileAction + " edit=" + _chrome.EditAction +
                     " set=" + _chrome.SettingsAction + " com=" + _chrome.CommsAction + " help=" + _chrome.HelpAction + " sub=" + _chrome.SubPick);

            // Simulations menu lab switching / resets (12/13 confirm, as the
            // original does: "Reset All Timers and Counters?",
            // "Clear All Data Table Files?").
            if (_chrome.OpenSimLab >= 0)
            {
                int lab = _chrome.OpenSimLab;
                _chrome.OpenSimLab = -1;
                if (lab == 0) _dialogMode = 1;
                else if (lab == 11) _ctrl.ResetSimulation();
                else if (lab == 12) { _confirmAction = 2; _confirmMsg = "Reset All Timers and Counters?"; _dialogMode = 9; }
                else if (lab == 13) { _confirmAction = 3; _confirmMsg = "Clear All Data Table Files?"; _dialogMode = 9; }
                else { _ctrl.LoadLab(lab); ClearSelection(); }
            }

            // File menu actions.
            if (_chrome.FileAction >= 0)
            {
                int fa = _chrome.FileAction;
                _chrome.FileAction = -1;
                if (fa == 0) { _ctrl.LoadProgramTextKeepLab(RslCodecWrite(new LadderProgram()), "LAD 2"); _savedName = ""; ClearSelection(); }
                else if (fa == 1) OpenDialog();
                else if (fa == 3) SaveCurrent();
                else if (fa == 4) Info("Save Rungs as Picture", new string[] { "Picture export (JPG/BMP) is not implemented in the replica." });
                else if (fa == 6) Info("Print", new string[] { "Printing is not implemented in the replica." });
                else if (fa == 7) { _confirmAction = 4; _confirmMsg = "Exit the LogixPro 500 Simulator?"; _dialogMode = 9; }
            }

            // Edit-menu and toolbar clipboard actions (consumed a frame late,
            // same pattern as the File/Simulations menus above).
            if (_chrome.EditAction >= 0)
            {
                int ea = _chrome.EditAction;
                _chrome.EditAction = -1;
                if (ea == 0) CopySelectedRung();
                else if (ea == 1) PasteRung();
                else if (ea == 2) InsertRungBelow();
                else if (ea == 3) AppendRung();
            }
            if (_chrome.ClipAction >= 0)
            {
                int ca = _chrome.ClipAction;
                _chrome.ClipAction = -1;
                if (ca == 0) CutSelectedRung();
                else if (ca == 1) CopySelectedRung();
                else if (ca == 2) PasteRung();
            }
            if (_chrome.PalettePick >= 0)
            {
                _pendingInstr = _chrome.PalettePick;
                _chrome.PalettePick = -1;
                string nm = _pendingInstr == Chrome.PickXic ? "XIC" :
                    (_pendingInstr == Chrome.PickXio ? "XIO" :
                    (_pendingInstr == Chrome.PickCoil ? "OTE" : "OSR"));
                _chrome.SetChip("placing " + nm + ": click the ladder canvas", 6f);
            }
            if (_chrome.Tb1Action >= 0)
            {
                int ta = _chrome.Tb1Action;
                _chrome.Tb1Action = -1;
                if (ta == 0) { _ctrl.LoadProgramTextKeepLab(RslCodecWrite(new LadderProgram()), "LAD 2"); _savedName = ""; ClearSelection(); }
                else if (ta == 1) OpenDialog();
                else if (ta == 2) SaveCurrent();
                else if (ta == 3) Info("Print", new string[] { "Printing is not implemented in the replica." });
                else if (ta == 4) Info("Setup", new string[] { "The wrench (setup) is not implemented in the replica." });
            }
            if (_chrome.Tb1Zoom != 0)
            {
                _zoom = Mathf.Clamp(_zoom + (_chrome.Tb1Zoom * 0.25f), 0.5f, 2.0f);
                _chrome.Tb1Zoom = 0;
            }
            if (_chrome.CanvasPopupPick >= 0)
            {
                int cp = _chrome.CanvasPopupPick;
                _chrome.CanvasPopupPick = -1;
                ApplyCanvasPopup(cp);
            }
            if (_chrome.SettingsAction >= 0)
            {
                int sa = _chrome.SettingsAction;
                _chrome.SettingsAction = -1;
                if (sa >= 0 && sa < Chrome.SettingsItems.Length && !Chrome.SettingsItems[sa].HasChildren)
                    Chrome.SettingsItems[sa].Checked = !Chrome.SettingsItems[sa].Checked;
            }
            if (_chrome.CommsAction >= 0)
            {
                int ca = _chrome.CommsAction;
                _chrome.CommsAction = -1;
                if (ca == 0) Info("Who is Active", new string[] { "The replica emulates a local PLC;", "no remote processors are on the link." });
                else if (ca == 1) Chrome.CommsItems[1].Checked = !Chrome.CommsItems[1].Checked;
                else if (ca == 2) Info("Download", new string[] { "Download to PLC is not implemented;", "the replica scans live edits immediately." });
                else if (ca == 4) _ctrl.SetMode(PlcMode.Run);
                else if (ca == 5) _ctrl.ClearAllDataFiles();
            }
            if (_chrome.HelpAction >= 0)
            {
                int ha = _chrome.HelpAction;
                _chrome.HelpAction = -1;
                if (ha == 0)
                {
                    try { System.Diagnostics.Process.Start("calc.exe"); } catch { }
                }
                else if (ha == 1) Info("Student Exercises", new string[] { "Bundled reference: docs/original-reference/ in the repo.", "The full exercise set ships with the original program." });
                else if (ha == 8) _dialogMode = 8;
                else Info("Help", new string[] { "Online help is not available in the replica.", "See docs/original-reference/ for extracted references." });
            }
            if (_chrome.SubPick >= 0)
            {
                int sm = _chrome.SubMenu, si = _chrome.SubItem, sp = _chrome.SubPick;
                _chrome.SubPick = -1;
                _chrome.SubMenu = -1;
                _chrome.SubItem = -1;
                if (sm == 3 && si == 3)
                    Info("Fonts Size", new string[] { "The replica draws procedural fonts at a fixed size;", "condensed/small/regular/large are not implemented." });
                else if (sm == 4 && si == 3)
                {
                    if (sp == 0) _ctrl.SetMode(PlcMode.Program);
                    else if (sp == 1) _ctrl.RequestSingleScan();
                    else if (sp == 2) _ctrl.SetMode(PlcMode.Run);
                }
            }
            if (_dialogMode == 9 && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return)
            {
                RunConfirm();
            }

            // keep the selection inside the current program
            LadderFile mf = MainFile();
            if (mf == null || _selRung >= mf.Rungs.Count) { _selRung = -1; _selInstr = -1; }
            if (mf != null && _selRung >= 0 && _selInstr >= mf.Rungs[_selRung].Instructions.Count) _selInstr = -1;

            HandleEditKeys();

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

            // ladder-canvas mouse: selection / palette placement / edit
            // (runs after the draw so the hit boxes are from this frame)
            HandleLadderMouse();

            // pixel-exact child title strips (both title bars + gutter), 115..147
            ChromeStamps.DrawTitle(115f);

            // child bottom separator, then the pixel-exact status strip 774..800
            LpSkin.Fill(new Rect(8f, 773f, 1544f - 8f, 1f), new Color32(0x4C, 0x4C, 0x4C, 0xFF));
            ChromeStamps.DrawStatus(774f);

            // live chrome overlays (combo popups, status chip) above the stamp
            _chrome.DrawOverlays(tb2);

            // dropdowns paint last (topmost)
            _chrome.DrawOpenDropdown(menuRect);
            _chrome.DrawCanvasPopup();

            DrawDialogs();
        }

        // ---- modals: welcome / open / save-as ----

        private string WorkDir()
        {
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
        }

        private void OpenDialog()
        {
            _dialogMode = 2;
            _dialogSel = -1;
            _dialogScroll = Vector2.zero;
            _dialogFiles = new string[0];
            try
            {
                var list = new List<string>();
                string[] all = System.IO.Directory.GetFiles(WorkDir(), "*.rsl");
                System.Array.Sort(all);
                foreach (string f in all) list.Add(System.IO.Path.GetFileName(f));
                _dialogFiles = list.ToArray();
            }
            catch
            {
                _dialogFiles = new string[0];
            }
        }

        private void OpenSaveDialog()
        {
            _dialogMode = 3;
            _dialogSel = -1;
            _dialogScroll = Vector2.zero;
            _dialogText = _ctrl.ProgramName != null ? _ctrl.ProgramName.TrimEnd(':', ' ') + ".RSL" : "LAD2.RSL";
            OpenDialogList();
        }

        private void OpenDialogList()
        {
            _dialogFiles = new string[0];
            try
            {
                string[] all = System.IO.Directory.GetFiles(WorkDir(), "*.rsl");
                System.Array.Sort(all);
                var list = new List<string>();
                foreach (string f in all) list.Add(System.IO.Path.GetFileName(f));
                _dialogFiles = list.ToArray();
            }
            catch
            {
                _dialogFiles = new string[0];
            }
        }

        private static string RslCodecWrite(LadderProgram p)
        {
            return RslCodec.Write(p);
        }

        private void DrawDialogs()
        {
            if (_dialogMode == 0) return;
            if (_dialogMode == 4)
            {
                DrawEditInstructionDialog();
                return;
            }
            if (_dialogMode == 10 || _dialogMode == 11)
            {
                DrawTextEntryDialog();
                return;
            }
            if (_dialogMode == 5)
            {
                DrawOptionsDialog();
                return;
            }
            if (_dialogMode == 6)
            {
                DrawForcesDialog();
                return;
            }
            if (_dialogMode == 7)
            {
                DrawInfoDialog(_infoTitle, _infoLines);
                return;
            }
            if (_dialogMode == 8)
            {
                DrawInfoDialog("About the LogixPro Simulator", new string[]
                {
                    "The LogixPro Simulator is an interactive educational",
                    "replica of the LogixPro-500 PLC Simulator program.",
                    "Original program: Bill Simpson, TheLearningPit (v1.87).",
                    "This replica: Unity 4.5.4f1 standalone, v1.0.1.",
                });
                return;
            }
            if (_dialogMode == 9)
            {
                Rect cbox = new Rect(Screen.width * 0.5f - 170f, Screen.height * 0.5f - 60f, 340f, 120f);
                LpSkin.Fill(cbox, LpSkin.FaceGray);
                LpSkin.Raised(cbox);
                LpSkin.Fill(new Rect(cbox.x + 2, cbox.y + 2, cbox.width - 4, 16), new Color32(0x00, 0x00, 0x7B, 0xFF));
                GUI.Label(new Rect(cbox.x + 6, cbox.y + 3, cbox.width - 40, 14), "LogixPro", LpUi.Art8White);
                GUI.Label(new Rect(cbox.x + 16, cbox.y + 32, cbox.width - 32, 30), _confirmMsg, LpUi.Black12);
                DrawDialogButton(new Rect(cbox.x + cbox.width - 170f, cbox.y + cbox.height - 36f, 76f, 24f), "Yes",
                    delegate { RunConfirm(); });
                DrawDialogButton(new Rect(cbox.x + cbox.width - 90f, cbox.y + cbox.height - 36f, 76f, 24f), "No",
                    delegate { _dialogMode = 0; });
                return;
            }
            Rect box;
            string caption;
            if (_dialogMode == 1) { box = new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f - 100, 360, 200); caption = "Welcome to ProSim II"; }
            else { box = new Rect(Screen.width * 0.5f - 200, Screen.height * 0.5f - 130, 400, 260); caption = _dialogMode == 2 ? "Open" : "Save As"; }

            LpSkin.Fill(box, LpSkin.FaceGray);
            LpSkin.Raised(box);
            LpSkin.Fill(new Rect(box.x + 2, box.y + 2, box.width - 4, 16), new Color32(0x00, 0x00, 0x7B, 0xFF));
            GUI.Label(new Rect(box.x + 6, box.y + 3, box.width - 40, 14), caption, LpUi.Art8White);

            if (_dialogMode == 1)
            {
                GUI.Label(new Rect(box.x + 16, box.y + 28, box.width - 32, 16), "LogixPro-500 PLC simulator replica.", LpUi.Black12);
                GUI.Label(new Rect(box.x + 16, box.y + 46, box.width - 32, 80),
                    "All process simulations run from the Simulations menu.\n.rsl files open and save from the File menu.\nLadder editor: click a rung to select it, double-click\na symbol to edit it, Del removes the rung, Ctrl+Z undoes.",
                    LpUi.Black10);
                DrawDialogButton(new Rect(box.x + box.width * 0.5f - 40, box.y + box.height - 36, 80, 24), "OK", delegate { _dialogMode = 0; });
                return;
            }

            // file list
            Rect listRect = new Rect(box.x + 12, box.y + 24, box.width - 24, 150);
            LpSkin.Fill(listRect, Color.white);
            LpSkin.Sunken(listRect);
            GUI.BeginGroup(listRect);
            _dialogScroll = GUI.BeginScrollView(new Rect(0, 0, listRect.width, listRect.height), _dialogScroll,
                new Rect(0, 0, listRect.width - 20, _dialogFiles.Length * 18 + 4));
            for (int i = 0; i < _dialogFiles.Length; i++)
            {
                Rect r = new Rect(2, i * 18, listRect.width - 24, 18);
                if (_dialogSel == i) LpSkin.Fill(r, new Color(0.2f, 0.35f, 0.7f));
                GUI.Label(new Rect(r.x + 4, r.y + 2, r.width - 8, 16), _dialogFiles[i], _dialogSel == i ? LpUi.Art8White : LpUi.Art8);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                {
                    _dialogSel = i;
                    _dialogText = System.IO.Path.GetFileNameWithoutExtension(_dialogFiles[i]);
                    Event.current.Use();
                }
            }
            GUI.EndScrollView();
            GUI.EndGroup();

            if (_dialogMode == 3)
            {
                Rect tr = new Rect(box.x + 12, box.y + 180, box.width - 24, 20);
                LpSkin.Fill(tr, Color.white);
                LpSkin.Sunken(tr);
                _dialogText = GUI.TextField(new Rect(tr.x + 2, tr.y + 2, tr.width - 4, tr.height - 4), _dialogText);
                GUI.Label(new Rect(box.x + 12, box.y + 202, box.width - 24, 14), "File name:", LpUi.Black10);
            }

            DrawDialogButton(new Rect(box.x + box.width - 170, box.y + box.height - 36, 76, 24), _dialogMode == 2 ? "Open" : "Save",
                delegate
                {
                    if (_dialogMode == 2 && _dialogSel >= 0)
                    {
                        try
                        {
                            string text = System.IO.File.ReadAllText(System.IO.Path.Combine(WorkDir(), _dialogFiles[_dialogSel]));
                            _ctrl.LoadProgramTextKeepLab(text, _dialogFiles[_dialogSel]);
                            ClearSelection();
                        }
                        catch { }
                    }
                    else if (_dialogMode == 3)
                    {
                        try
                        {
                            string name = _dialogText.EndsWith(".rsl", StringComparison.OrdinalIgnoreCase) ? _dialogText : _dialogText + ".RSL";
                            System.IO.File.WriteAllText(System.IO.Path.Combine(WorkDir(), name), RslCodecWrite(_ctrl.Program));
                            _savedName = name;
                        }
                        catch { }
                    }
                    _dialogMode = 0;
                });
            DrawDialogButton(new Rect(box.x + box.width - 90, box.y + box.height - 36, 76, 24), "Cancel",
                delegate { _dialogMode = 0; });
        }

        private void DrawDialogButton(Rect r, string label, System.Action onClick)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            LpSkin.Fill(r, LpSkin.FaceGray);
            LpSkin.Raised(r);
            if (hover) LpSkin.Fill(r, new Color(0.85f, 0.85f, 0.85f));
            GUI.Label(r, label, LpUi.Black10);
            if (Event.current.type == EventType.MouseDown && hover)
            {
                onClick();
                Event.current.Use();
            }
        }

        // ---- ladder editor ----

        private void DrawEditInstructionDialog()
        {
            Rect box = new Rect(Screen.width * 0.5f - 190f, Screen.height * 0.5f - 75f, 380f, 150f);
            LpSkin.Fill(box, LpSkin.FaceGray);
            LpSkin.Raised(box);
            LpSkin.Fill(new Rect(box.x + 2, box.y + 2, box.width - 4, 16), new Color32(0x00, 0x00, 0x7B, 0xFF));
            GUI.Label(new Rect(box.x + 6, box.y + 3, box.width - 40, 14), "Edit Instruction", LpUi.Art8White);

            GUI.Label(new Rect(box.x + 14, box.y + 24, box.width - 28, 14),
                "Rung " + (_editRung + 1).ToString() + ", instruction " + (_editInstr + 1).ToString() + "  --  token: MNEMONIC,operand", LpUi.Black10);
            GUI.Label(new Rect(box.x + 14, box.y + 42, box.width - 28, 14),
                "e.g. XIC,I:1/0   OTE,O:2/0   TIM,T4:0/100/0.1", LpUi.Black10);

            Rect tr = new Rect(box.x + 14, box.y + 62, box.width - 28, 20);
            LpSkin.Fill(tr, Color.white);
            LpSkin.Sunken(tr);
            _dialogText = GUI.TextField(new Rect(tr.x + 2, tr.y + 2, tr.width - 4, tr.height - 4), _dialogText);

            DrawDialogButton(new Rect(box.x + box.width - 170f, box.y + box.height - 36f, 76f, 24f), "OK",
                delegate
                {
                    LadderFile f = MainFile();
                    if (f != null && _editRung >= 0 && _editRung < f.Rungs.Count)
                    {
                        List<LadderInstruction> il = f.Rungs[_editRung].Instructions;
                        if (_editInstr >= 0 && _editInstr < il.Count)
                        {
                            LadderInstruction parsed = RslCodec.ParseInstructionToken(_dialogText);
                            if (parsed != null)
                            {
                                PushUndo();
                                il[_editInstr] = parsed;
                                _selRung = _editRung;
                                _selInstr = _editInstr;
                            }
                        }
                    }
                    _dialogMode = 0;
                });
            DrawDialogButton(new Rect(box.x + box.width - 90f, box.y + box.height - 36f, 76f, 24f), "Cancel",
                delegate { _dialogMode = 0; });
        }

        private void DrawTextEntryDialog()
        {
            bool isSymbol = _dialogMode == 11;
            Rect box = new Rect(Screen.width * 0.5f - 190f, Screen.height * 0.5f - 75f, 380f, 150f);
            LpSkin.Fill(box, LpSkin.FaceGray);
            LpSkin.Raised(box);
            LpSkin.Fill(new Rect(box.x + 2, box.y + 2, box.width - 4, 16), new Color32(0x00, 0x00, 0x7B, 0xFF));
            GUI.Label(new Rect(box.x + 6, box.y + 3, box.width - 40, 14), isSymbol ? "Edit Symbol" : "Edit Rung Comment", LpUi.Art8White);

            if (isSymbol)
            {
                GUI.Label(new Rect(box.x + 14, box.y + 26, box.width - 28, 14), "Symbol name for " + _symbolAddr + ":", LpUi.Black10);
            }
            else
            {
                GUI.Label(new Rect(box.x + 14, box.y + 26, box.width - 28, 14),
                    "Comment for rung " + ((_popupRung + 1)).ToString() + ":", LpUi.Black10);
            }

            Rect tr = new Rect(box.x + 14, box.y + 52, box.width - 28, 20);
            LpSkin.Fill(tr, Color.white);
            LpSkin.Sunken(tr);
            _dialogText = GUI.TextField(new Rect(tr.x + 2, tr.y + 2, tr.width - 4, tr.height - 4), _dialogText);

            DrawDialogButton(new Rect(box.x + box.width - 170f, box.y + box.height - 36f, 76f, 24f), "OK",
                delegate
                {
                    LadderFile f = MainFile();
                    if (f != null)
                    {
                        if (isSymbol && _ctrl.Program != null)
                        {
                            if (_dialogText.Trim().Length > 0) _ctrl.Program.Symbols.Set(_symbolAddr, _dialogText.Trim());
                            else _ctrl.Program.Symbols.Set(_symbolAddr, "");
                        }
                        else if (!isSymbol && _popupRung >= 0 && _popupRung < f.Rungs.Count)
                        {
                            PushUndo();
                            f.Rungs[_popupRung].Comment = _dialogText;
                        }
                    }
                    _dialogMode = 0;
                });
            DrawDialogButton(new Rect(box.x + box.width - 90f, box.y + box.height - 36f, 76f, 24f), "Cancel",
                delegate { _dialogMode = 0; });
        }

        private void DrawOptionsDialog()
        {
            Rect box = new Rect(Screen.width * 0.5f - 170f, Screen.height * 0.5f - 95f, 340f, 190f);
            LpSkin.Fill(box, LpSkin.FaceGray);
            LpSkin.Raised(box);
            LpSkin.Fill(new Rect(box.x + 2, box.y + 2, box.width - 4, 16), new Color32(0x00, 0x00, 0x7B, 0xFF));
            GUI.Label(new Rect(box.x + 6, box.y + 3, box.width - 40, 14), "Options", LpUi.Art8White);

            GUI.Label(new Rect(box.x + 16, box.y + 26, box.width - 32, 14), "Scan rate (scanner update period):", LpUi.Black10);

            double[] rates = new double[] { 0.05, 0.02, 0.01 };
            string[] labels = new string[] { "20 Hz", "50 Hz", "100 Hz" };
            for (int i = 0; i < rates.Length; i++)
            {
                Rect r = new Rect(box.x + 16, box.y + 46 + i * 22, box.width - 32, 20);
                bool active = System.Math.Abs(_ctrl.ScanInterval - rates[i]) < 1e-9;
                // pixel radio: ring, filled center when selected
                float cx = r.x + 8, cy = r.y + 10;
                LpSkin.Fill(new Rect(cx, cy - 4, 1, 1), LpSkin.Black);
                LpSkin.Fill(new Rect(cx, cy + 3, 1, 1), LpSkin.Black);
                LpSkin.Fill(new Rect(cx - 4, cy, 1, 1), LpSkin.Black);
                LpSkin.Fill(new Rect(cx + 3, cy, 1, 1), LpSkin.Black);
                if (active) LpSkin.Fill(new Rect(cx - 1, cy - 1, 3, 3), LpSkin.Black);
                GUI.Label(new Rect(r.x + 18, r.y + 3, r.width - 18, 14), labels[i], LpUi.Black10);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                {
                    _ctrl.ScanInterval = rates[i];
                    Event.current.Use();
                }
            }

            DrawDialogButton(new Rect(box.x + box.width - 170f, box.y + box.height - 36f, 76f, 24f), "OK",
                delegate { _dialogMode = 0; });
            DrawDialogButton(new Rect(box.x + box.width - 90f, box.y + box.height - 36f, 76f, 24f), "Cancel",
                delegate { _dialogMode = 0; });
        }

        private void DrawForcesDialog()
        {
            Rect box = new Rect(Screen.width * 0.5f - 190f, Screen.height * 0.5f - 75f, 380f, 150f);
            LpSkin.Fill(box, LpSkin.FaceGray);
            LpSkin.Raised(box);
            LpSkin.Fill(new Rect(box.x + 2, box.y + 2, box.width - 4, 16), new Color32(0x00, 0x00, 0x7B, 0xFF));
            GUI.Label(new Rect(box.x + 6, box.y + 3, box.width - 40, 14), "Forces", LpUi.Art8White);

            GUI.Label(new Rect(box.x + 16, box.y + 30, box.width - 32, 60),
                "No forces are defined.\nThe replica does not implement the force table;\ndrive inputs from the I/O lab switches instead.",
                LpUi.Black10);
            DrawDialogButton(new Rect(box.x + box.width - 90f, box.y + box.height - 36f, 76f, 24f), "OK",
                delegate { _dialogMode = 0; });
        }

        private void DrawInfoDialog(string title, string[] lines)
        {
            float h = 26f + lines.Length * 14f + 44f;
            Rect box = new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.5f - h * 0.5f, 440f, h);
            LpSkin.Fill(box, LpSkin.FaceGray);
            LpSkin.Raised(box);
            LpSkin.Fill(new Rect(box.x + 2, box.y + 2, box.width - 4, 16), new Color32(0x00, 0x00, 0x7B, 0xFF));
            GUI.Label(new Rect(box.x + 6, box.y + 3, box.width - 40, 14), title, LpUi.Art8White);

            for (int i = 0; i < lines.Length; i++)
                GUI.Label(new Rect(box.x + 16, box.y + 26 + i * 14, box.width - 32, 14), lines[i], LpUi.Black10);

            DrawDialogButton(new Rect(box.x + box.width - 90f, box.y + box.height - 36f, 76f, 24f), "OK",
                delegate { _dialogMode = 0; });
        }

        private void Info(string title, string[] lines)
        {
            _infoTitle = title;
            _infoLines = lines;
            _dialogMode = 7;
        }

        private void SaveCurrent()
        {
            if (_savedName.Length == 0) { OpenSaveDialog(); return; }
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(WorkDir(), _savedName), RslCodecWrite(_ctrl.Program));
            }
            catch { }
        }

        private void AppendRung()
        {
            LadderFile f = MainFile();
            if (f == null) return;
            PushUndo();
            f.Rungs.Insert(f.Rungs.Count, new LadderRung());
            _selRung = f.Rungs.Count - 1;
            _selInstr = -1;
        }

        private void RunConfirm()
        {
            _dialogMode = 0;
            if (_confirmAction == 2) _ctrl.ResetTimersAndCounters();
            else if (_confirmAction == 3) _ctrl.ClearAllDataFiles();
            else if (_confirmAction == 4) Application.Quit();
        }

        private LadderFile MainFile()
        {
            return _ctrl != null && _ctrl.Program != null ? _ctrl.Program.MainFile : null;
        }

        private void ClearSelection()
        {
            _selRung = -1;
            _selInstr = -1;
            _pendingInstr = -1;
        }

        private static string TokenOf(LadderInstruction ins)
        {
            if (ins == null) return "";
            if (ins.Operand.Length > 0) return ins.Mnemonic + "," + ins.Operand;
            return ins.Mnemonic;
        }

        private string RungTokens(LadderRung r)
        {
            StringBuilder sb = new StringBuilder();
            foreach (LadderInstruction ins in r.Instructions)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(TokenOf(ins));
            }
            return sb.ToString();
        }

        private void PushUndo()
        {
            try
            {
                if (_ctrl == null || _ctrl.Program == null) return;
                _undoStack.Add(RslCodecWrite(_ctrl.Program));
                if (_undoStack.Count > 32) _undoStack.RemoveAt(0);
            }
            catch
            {
            }
        }

        private void UndoEdit()
        {
            if (_undoStack.Count == 0) return;
            string text = _undoStack[_undoStack.Count - 1];
            _undoStack.RemoveAt(_undoStack.Count - 1);
            try
            {
                _ctrl.LoadProgramTextKeepLab(text, _ctrl.ProgramName);
            }
            catch
            {
            }
            ClearSelection();
        }

        private void DeleteSelectedRung()
        {
            LadderFile f = MainFile();
            if (f == null || _selRung < 0 || _selRung >= f.Rungs.Count) return;
            PushUndo();
            f.Rungs.RemoveAt(_selRung);
            _selRung = -1;
            _selInstr = -1;
        }

        private void InsertRungBelow()
        {
            LadderFile f = MainFile();
            if (f == null) return;
            PushUndo();
            int at = (_selRung >= 0 && _selRung < f.Rungs.Count) ? _selRung + 1 : f.Rungs.Count;
            f.Rungs.Insert(at, new LadderRung());
            _selRung = at;
            _selInstr = -1;
        }

        private void CopySelectedRung()
        {
            LadderFile f = MainFile();
            if (f == null || _selRung < 0 || _selRung >= f.Rungs.Count) return;
            _clip = RungTokens(f.Rungs[_selRung]);
        }

        private void CutSelectedRung()
        {
            CopySelectedRung();
            DeleteSelectedRung();
        }

        private void PasteRung()
        {
            LadderFile f = MainFile();
            if (f == null || _clip.Length == 0) return;
            string[] toks = _clip.Split(' ');
            LadderRung nr = new LadderRung();
            foreach (string t in toks)
            {
                if (t.Length == 0) continue;
                LadderInstruction p = RslCodec.ParseInstructionToken(t);
                if (p != null) nr.Add(p);
            }
            if (nr.Instructions.Count == 0) return;
            PushUndo();
            int at = (_selRung >= 0 && _selRung < f.Rungs.Count) ? _selRung + 1 : f.Rungs.Count;
            f.Rungs.Insert(at, nr);
            _selRung = at;
            _selInstr = -1;
        }

        private LadderInstruction NewPendingInstruction()
        {
            string tok = "XIC,B3:0/0";
            if (_pendingInstr == Chrome.PickXio) tok = "XIO,B3:0/0";
            else if (_pendingInstr == Chrome.PickCoil) tok = "OTE,B3:0/1";
            else if (_pendingInstr == Chrome.PickOsr) tok = "OSR";
            LadderInstruction p = RslCodec.ParseInstructionToken(tok);
            if (p == null) p = new LadderInstruction();
            return p;
        }

        // ---- canvas popup actions (right click on the ladder) ----

        private void ApplyCanvasPopup(int pick)
        {
            LadderFile f = MainFile();
            if (f == null) return;
            if (_popupRung < 0 || _popupRung >= f.Rungs.Count) return;
            LadderRung rung = f.Rungs[_popupRung];

            if (_popupKind == 0)
            {
                _selRung = _popupRung;
                _selInstr = -1;
                if (pick == 0) CutSelectedRung();
                else if (pick == 1) CopySelectedRung();
                else if (pick == 2) PasteRungAt(_popupRung);
                else if (pick == 3) PasteRungAt(_popupRung + 1);
                else if (pick == 4)
                {
                    if (_instrClip.Length > 0) InsertInstructionAt(_popupRung, int.MaxValue, _instrClip);
                }
                else if (pick == 5)
                {
                    _dialogText = rung.Comment ?? "";
                    _dialogMode = 10;
                }
                return;
            }

            if (_popupInstr < 0 || _popupInstr >= rung.Instructions.Count) return;
            LadderInstruction ins = rung.Instructions[_popupInstr];

            if (_popupKind == 2)
            {
                if (pick == 0 || pick == 1) Info("Forces", new string[] { "The force table is not implemented in the replica.", "Drive inputs from the I/O lab switches instead." });
                else if (pick == 2) Info("Data Table", new string[] { "The data-table editor is not implemented in the replica." });
                else if (pick == 3) _dialogMode = 6;
                return;
            }

            if (pick == 0)
            {
                _instrClip = ins.ToToken();
                _chrome.SetChip("instruction copied: " + _instrClip, 3f);
            }
            else if (pick == 1) { if (_instrClip.Length > 0) InsertInstructionAt(_popupRung, _popupInstr, _instrClip); }
            else if (pick == 2) { if (_instrClip.Length > 0) InsertInstructionAt(_popupRung, _popupInstr + 1, _instrClip); }
            else if (pick == 3)
            {
                if (ins.HasAddress)
                {
                    _symbolAddr = ins.Address.ToText();
                    string cur = _ctrl.Program != null ? _ctrl.Program.Symbols.GetName(_symbolAddr) : null;
                    _dialogText = cur != null ? cur : "";
                    _dialogMode = 11;
                }
            }
            else if (pick == 15)
            {
                if (ins.HasAddress && ins.Address.FileType == 'B')
                    Info("Data Table", new string[] { "Bit " + ins.Address.ToText() + " is a B3 (binary) file word." });
                else
                    Info("Data Table", new string[] { "The data-table editor is not implemented in the replica." });
            }
            else if (pick >= 4 && pick <= 14) ChangeInstructionTo(pick);
        }

        private void PasteRungAt(int at)
        {
            LadderFile f = MainFile();
            if (f == null || _clip.Length == 0) return;
            string[] toks = _clip.Split(' ');
            LadderRung nr = new LadderRung();
            foreach (string t in toks)
            {
                if (t.Length == 0) continue;
                LadderInstruction p = RslCodec.ParseInstructionToken(t);
                if (p != null) nr.Add(p);
            }
            if (nr.Instructions.Count == 0) return;
            if (at < 0) at = 0;
            if (at > f.Rungs.Count) at = f.Rungs.Count;
            PushUndo();
            f.Rungs.Insert(at, nr);
            _selRung = at;
            _selInstr = -1;
        }

        private void InsertInstructionAt(int rungIndex, int at, string token)
        {
            LadderFile f = MainFile();
            if (f == null || rungIndex < 0 || rungIndex >= f.Rungs.Count) return;
            LadderInstruction p = RslCodec.ParseInstructionToken(token);
            if (p == null) return;
            List<LadderInstruction> il = f.Rungs[rungIndex].Instructions;
            if (at < 0) at = 0;
            if (at > il.Count) at = il.Count;
            PushUndo();
            il.Insert(at, p);
            _selRung = rungIndex;
            _selInstr = at;
        }

        private void ChangeInstructionTo(int pick)
        {
            LadderFile f = MainFile();
            if (f == null) return;
            if (_popupRung < 0 || _popupRung >= f.Rungs.Count) return;
            LadderRung rung = f.Rungs[_popupRung];
            if (_popupInstr < 0 || _popupInstr >= rung.Instructions.Count) return;
            LadderInstruction old = rung.Instructions[_popupInstr];

            string mn;
            int mode = -1;
            switch (pick)
            {
                case 4: mn = "XIC"; break;
                case 5: mn = "XIO"; break;
                case 6: mn = "OTE"; break;
                case 7: mn = "OTL"; break;
                case 8: mn = "OTU"; break;
                case 9: mn = "EQU"; mode = 2; break;
                case 10: mn = "NEQ"; mode = 5; break;
                case 11: mn = "LES"; mode = 0; break;
                case 12: mn = "LEQ"; mode = 1; break;
                case 13: mn = "GRT"; mode = 4; break;
                case 14: mn = "GEQ"; mode = 3; break;
                default: return;
            }

            string operand;
            if (mode < 0)
            {
                operand = old.HasAddress ? old.Address.ToText() : old.Operand;
            }
            else
            {
                string a = old.HasAddress ? old.Address.ToText() : old.OpA;
                string b = old.OpB.Length > 0 ? old.OpB : "0";
                operand = a + "/" + b + "/" + mode.ToString();
            }

            PushUndo();
            rung.Instructions[_popupInstr] = new LadderInstruction(mn, operand);
            _selRung = _popupRung;
            _selInstr = _popupInstr;
        }

        private void HandleEditKeys()
        {
            if (_dialogMode != 0) return;
            if (_chrome.OpenMenu >= 0) return;
            if (_chrome.CanvasPopup >= 0) return;
            Event e = Event.current;
            if (e.type != EventType.KeyDown) return;
            bool ctrl = e.control || e.command;
            if (ctrl && e.keyCode == KeyCode.Z) { UndoEdit(); e.Use(); }
            else if (e.keyCode == KeyCode.Delete) { DeleteSelectedRung(); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.C) { CopySelectedRung(); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.X) { CutSelectedRung(); e.Use(); }
            else if ((ctrl && e.keyCode == KeyCode.V) || (e.shift && !ctrl && e.keyCode == KeyCode.Insert)) { PasteRung(); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.Insert) { InsertRungBelow(); e.Use(); }
        }

        private void HandleLadderMouse()
        {
            if (_dialogMode != 0) return;
            if (Event.current.type != EventType.MouseDown) return;

            // an open canvas popup owns the next click
            if (_chrome.CanvasPopup >= 0)
            {
                Vector3 pp = Event.current.mousePosition;
                int hit = _chrome.CanvasPopupItemAt(pp);
                if (hit >= 0)
                {
                    _chrome.CanvasPopupPick = hit;
                    Mark("canvas-pick " + hit);
                }
                _chrome.CanvasPopup = -1;
                Event.current.Use();
                return;
            }

            LadderFile f = MainFile();
            if (f == null) return;
            Rect view = LadderView();
            Vector3 mp = Event.current.mousePosition;

            // vscroll column: arrows step, body drags the ladder content
            Rect vsc = new Rect(1536f, 148f, 8f, 602f);
            if (vsc.Contains(mp))
            {
                LadderFile sf = MainFile();
                float maxS = sf != null ? Mathf.Max(0f, sf.Rungs.Count * LadderCanvas.RungH - view.height) : 0f;
                if (Event.current.type == EventType.MouseDown)
                {
                    if (mp.y < 164f) _ladder.ScrollY = Mathf.Clamp(_ladder.ScrollY - LadderCanvas.RungH, 0f, maxS);
                    else if (mp.y > 734f) _ladder.ScrollY = Mathf.Clamp(_ladder.ScrollY + LadderCanvas.RungH, 0f, maxS);
                    else _scrollDrag = true;
                    Event.current.Use();
                }
                else if (_scrollDrag && Event.current.type == EventType.MouseDrag)
                {
                    _ladder.ScrollY = Mathf.Clamp(maxS * (mp.y - 164f) / 570f, 0f, maxS);
                    Event.current.Use();
                }
                else if (Event.current.type == EventType.MouseUp) { _scrollDrag = false; Event.current.Use(); }
                return;
            }
            if (!view.Contains(mp)) return;
            Vector2 local = new Vector2((mp.x - view.x) / _zoom, (mp.y - view.y) / _zoom);

            int rung = Mathf.FloorToInt((local.y + _ladder.ScrollY) / LadderCanvas.RungH);
            if (rung < 0 || rung >= f.Rungs.Count) return;

            // instruction under the cursor (hit boxes from this frame's draw)
            int instr = -1;
            List<LadderCanvas.HitRect> hits = _ladder.Hits;
            for (int i = 0; i < hits.Count; i++)
            {
                if (hits[i].Rung == rung && hits[i].R.Contains(local))
                {
                    instr = hits[i].Instr;
                    break;
                }
            }

            if (Event.current.button == 1)
            {
                // right click: the original's canvas edit popups
                Mark("rclick local " + local.x.ToString("0") + "," + local.y.ToString("0") + " rung " + rung + " instr " + instr + " hits " + _ladder.Hits.Count);
                _popupRung = rung;
                _popupInstr = instr;
                _popupKind = instr >= 0 ? 1 : 0;
                // an instruction on a forceable bit offers the force cluster
                if (instr >= 0 && _chrome.ComboValues[1] == "Forces Exist")
                {
                    LadderInstruction fi = f.Rungs[rung].Instructions[instr];
                    if (fi.HasAddress) _popupKind = 2;
                }
                _chrome.OpenCanvasPopup(_popupKind, new Vector2(mp.x, mp.y));
                _chrome.OpenMenu = -1;
                _selRung = rung;
                _selInstr = instr;
                Event.current.Use();
                return;
            }

            if (Event.current.clickCount == 2 && instr >= 0)
            {
                LadderInstruction ins = f.Rungs[rung].Instructions[instr];
                _editRung = rung;
                _editInstr = instr;
                _dialogText = TokenOf(ins);
                _dialogMode = 4;
                Event.current.Use();
                return;
            }

            if (_pendingInstr >= 0)
            {
                // palette placement: after the clicked element, or at the end
                PushUndo();
                List<LadderInstruction> il = f.Rungs[rung].Instructions;
                int at = (instr >= 0) ? instr + 1 : il.Count;
                if (at > il.Count) at = il.Count;
                il.Insert(at, NewPendingInstruction());
                _selRung = rung;
                _selInstr = at;
                _pendingInstr = -1;
                Event.current.Use();
                return;
            }

            _selRung = rung;
            _selInstr = instr;
            Event.current.Use();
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
            switch (_ctrl.Lab)
            {
                case 1: _ioView.Draw(view, _ctrl); break;
                case 4: _trafficView.Draw(view, _ctrl); break;
                case 5: _batchView.Draw(view, _ctrl); break;
                case 6: _bcdView.Draw(view, _ctrl); break;
                case 7: _compressorView.Draw(view, _ctrl); break;
                case 8: _bottleView.Draw(view, _ctrl); break;
                case 9: _elevatorView.Draw(view, _ctrl); break;
                default:
                    if (_ctrl.Door != null) _doorView.Draw(view, _ctrl.Door, _ctrl.Memory);
                    else _siloView.Draw(view, _ctrl.Silo, _ctrl.Memory);
                    break;
            }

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

        private static Rect LadderView()
        {
            // measured: canvas 713..1535 x 148..749, vscroll column 1536..1543,
            // hscroll band 750..765, D7 strip 766..771, edge rows 772..773.
            return new Rect(713f, 148f, 823f, 602f);
        }

        private void DrawLadderChild(Rect rect)
        {
            // title bar comes from the pixel-exact title strip stamp; only the
            // canvas body is drawn here.
            Rect view = LadderView();

            LadderFile main = _ctrl.Program != null ? _ctrl.Program.MainFile : null;

            // ladder canvas, clipped to the view
            LpSkin.Fill(view, LpSkin.LadderWhite);
            _ladder.SelRung = _selRung;
            _ladder.SelInstr = _selInstr;
            GUI.BeginGroup(view);
            if (_zoom != 1f) GUI.matrix = Matrix4x4.Scale(new Vector3(_zoom, _zoom, 1f));
            _ladder.Draw(new Rect(0, 0, view.width, view.height), main, _ctrl.Memory, _ctrl.Program != null ? _ctrl.Program.Symbols : null);
            GUI.matrix = Matrix4x4.identity;
            GUI.EndGroup();

            BandTables.DrawVScroll(148f);
            BandTables.DrawRuns(BandTables.RBand, 750f);
            LpSkin.Fill(new Rect(707f, 766f, 1544f - 707f, 6f), new Color32(0xD7, 0xE4, 0xF2, 0xFF));
            LpSkin.Fill(new Rect(706f, 772f, 1544f - 706f, 1f), new Color32(0xE9, 0xEC, 0xF3, 0xFF));
        }
    }
}