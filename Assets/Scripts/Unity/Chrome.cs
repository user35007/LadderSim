// Chrome: Win9x/VB6-style application chrome for the LogixPro replica.
// Draws menu bar, toolbars, instruction palette, status bar, MDI child title bars,
// and Win9x-style scroll bars. Layout metrics taken from the original UI capture.
using UnityEngine;

namespace LadderSim.Unity
{
    public class Chrome
    {
        // Vertical stack measured off the original capture (client frame, i.e.
        // original capture minus its 31px window caption): menu 0..19, toolbar 1
        // 20..49, toolbar 2 50..115, MDI from 116.
        public const int MenuH = 20;
        public const int Tb1H = 30;
        public const int Tb2H = 65;
        public const int StatusH = 22;

        public static readonly string[] MenuTitles = new string[] { "File", "Edit", "Simulations", "Settings", "Comms", "Help" };

        // One menu entry. Text == null is a separator; Children != null makes
        // the entry a submenu parent; Accel is right-aligned shortcut text.
        // Captions carry no '&' accelerator markers (the replica draws no
        // underline), matching the visible original.
        public class MenuItem
        {
            public string Text;
            public string Accel;
            public MenuItem[] Children;
            public bool Checked;
            public MenuItem(string text) { Text = text; }
            public MenuItem(string text, string accel) { Text = text; Accel = accel; }
            public bool Separator { get { return Text == null; } }
            public bool HasChildren { get { return Children != null; } }
        }

        private static MenuItem Sep() { return new MenuItem(null); }

        private static MenuItem Sub(string text, string[] kids)
        {
            MenuItem m = new MenuItem(text);
            m.Children = new MenuItem[kids.Length];
            for (int i = 0; i < kids.Length; i++) m.Children[i] = new MenuItem(kids[i]);
            return m;
        }

        // The original menus, verbatim from the running 1.87 build's designer
        // string table and live dropdown captures (see
        // docs/original-reference/menu-ground-truth.md).
        public static readonly MenuItem[] FileItems = new MenuItem[]
        {
            new MenuItem("New...", "Ctrl+N"),
            new MenuItem("Open...", "Ctrl+O"),
            Sep(),
            new MenuItem("Save", "Ctrl+S"),
            new MenuItem("Save Rungs as Picture", "Ctrl+R"),
            Sep(),
            new MenuItem("Print", "Ctrl+P"),
            new MenuItem("Exit"),
        };
        public static readonly MenuItem[] EditItems = new MenuItem[]
        {
            new MenuItem("Copy"),
            new MenuItem("Paste"),
            new MenuItem("Insert Rung"),
            new MenuItem("Append Rung"),
        };
        // The original Simulations menu, verbatim (separators as null).
        public static readonly MenuItem[] SimItems = new MenuItem[]
        {
            new MenuItem("Welcome to ProSim II"),
            new MenuItem("I/O Simulator"),
            new MenuItem("Door Simulator"),
            new MenuItem("Silo Simulator"),
            new MenuItem("Traffic Simulator"),
            new MenuItem("Batch Simulator"),
            new MenuItem("BCD I/O Simulator"),
            new MenuItem("Dual Compressor Simulator"),
            new MenuItem("Bottle Line Simulator"),
            new MenuItem("Elevator (4flr) Simulator"),
            Sep(),
            new MenuItem("Reset Simulation"),
            new MenuItem("Reset Timers and Counters"),
            new MenuItem("Clear All Data Files (Data Table)"),
        };
        public static readonly MenuItem[] SettingsItems = new MenuItem[]
        {
            new MenuItem("Enable Sound"),
            new MenuItem("Enable Merlin"),
            new MenuItem("Enable ScreenSaver"),
            Sub("Fonts Size", new string[] { "condensed", "small", "regular", "large" }),
        };
        public static readonly MenuItem[] CommsItems = new MenuItem[]
        {
            new MenuItem("Who is Active"),
            new MenuItem("Go Online"),
            new MenuItem("Download    (to PLC)"),
            Sub("Mode", new string[] { "Program", "Test Single", "Test Continuous" }),
            new MenuItem("Clear Fault"),
            new MenuItem("Clear Processor Memory"),
        };
        public static readonly MenuItem[] HelpItems = new MenuItem[]
        {
            new MenuItem("Calculator"),
            new MenuItem("Student Exercises"),
            new MenuItem("Online RSLogix Instruction Help"),
            new MenuItem("Rockwell RsLogix Instruction Help"),
            new MenuItem("AB SLC Instruction Set Reference Manual"),
            new MenuItem("Frequently Asked Questions"),
            new MenuItem("Online - Ordering and Purchasing Information"),
            new MenuItem("Online - Check for available LogixPro updates"),
            new MenuItem("About the LogixPro Simulator"),
        };

        public int OpenMenu = -1;          // index into MenuTitles, -1 = closed
        public int OpenSimLab = -1;       // callback index for Simulations menu
        public int FileAction = -1;       // callback index for File menu
        public int EditAction = -1;       // callback index for Edit menu
        public int ClipAction = -1;       // toolbar clipboard buttons (0 cut,1 copy,2 paste)
        public int PalettePick = -1;      // instruction picked from the palette (Pick* codes)
        public int SettingsAction = -1;   // callback index for Settings menu
        public int CommsAction = -1;      // callback index for Comms menu
        public int HelpAction = -1;       // callback index for Help menu
        public int SubMenu = -1;          // menu index of the open submenu parent
        public int SubItem = -1;          // item index within that menu
        public int SubPick = -1;          // child index picked in the submenu
        public string[] SimLabNames = null;

        // palette pick codes (the unambiguous glyphs)
        public const int PickXic = 1;
        public const int PickXio = 2;
        public const int PickCoil = 3;
        public const int PickOsr = 4;

        // debug trace of menu/toolbar clicks (written next to the exe)
        private static void Mark(string s)
        {
            try
            {
                System.IO.File.AppendAllText(
                    System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.Combine(UnityEngine.Application.dataPath, ".."), "debug_markers.txt")),
                    s + "\n");
            }
            catch
            {
            }
        }

        // ---- menu bar ----
        private static readonly int[] MenuX = new int[] { 14, 44, 80, 163, 215, 268 };

        public void DrawMenuBar(Rect area)
        {
            LpSkin.Fill(area, LpSkin.MenuBar);
            for (int i = 0; i < MenuTitles.Length; i++)
            {
                float x = MenuX[i];
                Rect r = new Rect(x, area.y + 1, 12 + MenuTitles[i].Length * 7, area.height - 2);
                if (OpenMenu == i) LpSkin.Fill(r, new Color(0.2f, 0.35f, 0.7f));
                GUI.Label(r, MenuTitles[i], LpUi.Black12);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                {
                    OpenMenu = (OpenMenu == i) ? -1 : i;
                    Mark("menu-toggle " + OpenMenu);
                    Event.current.Use();
                }
            }
            // click elsewhere closes (but not inside the open dropdown)
            if (OpenMenu >= 0 && Event.current.type == EventType.MouseDown)
            {
                Vector3 mp = Event.current.mousePosition;
                Rect any = new Rect(0, 0, Screen.width, area.yMax);
                if (!any.Contains(mp) && !DropRect(area).Contains(mp)) OpenMenu = -1;
            }
        }

        private Rect DropRect(Rect menuArea)
        {
            if (OpenMenu < 0) return new Rect(0, 0, 0, 0);
            MenuItem[] items = ItemsFor(OpenMenu);
            return new Rect(MenuX[OpenMenu], menuArea.yMax, DropW(items), items.Length * 18 + 2);
        }

        private static float DropW(MenuItem[] items)
        {
            float w = 110;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].Separator) continue;
                float need = 46 + items[i].Text.Length * 7;
                if (items[i].Accel != null) need += items[i].Accel.Length * 7 + 20;
                w = Mathf.Max(w, need);
            }
            return w;
        }

        private MenuItem[] ItemsFor(int menu)
        {
            if (menu == 0) return FileItems;
            if (menu == 1) return EditItems;
            if (menu == 2) return SimItems;
            if (menu == 3) return SettingsItems;
            if (menu == 4) return CommsItems;
            return HelpItems;
        }

        public void DrawOpenDropdown(Rect menuArea)
        {
            if (OpenMenu < 0) return;
            MenuItem[] items = ItemsFor(OpenMenu);

            float x = MenuX[OpenMenu];
            float y = menuArea.yMax;
            float w = DropW(items);
            float h = items.Length * 18 + 2;
            Rect box = new Rect(x, y, w, h);
            LpSkin.Fill(box, Color.white);
            LpSkin.Sunken(box);
            Vector3 mp = Event.current.mousePosition;
            for (int i = 0; i < items.Length; i++)
            {
                Rect r = new Rect(x + 1, y + 1 + i * 18, w - 2, 18);
                MenuItem it = items[i];
                if (it.Separator) { LpSkin.HLine(r.x + 6, r.y + 9, r.width - 12, new Color32(0xC0, 0xC0, 0xC0, 0xFF)); continue; }
                bool hover = r.Contains(mp);
                if (hover) LpSkin.Fill(r, new Color(0.2f, 0.35f, 0.7f));
                GUI.Label(new Rect(r.x + 24, r.y + 2, r.width - 4, 16), it.Text, LpUi.Black12);
                if (it.Accel != null)
                    GUI.Label(new Rect(r.xMax - 64, r.y + 2, 60, 16), it.Accel, LpUi.Black10);
                if (it.Checked)
                {
                    LpSkin.Fill(new Rect(r.x + 8, r.y + 9, 2, 2), LpSkin.Black);
                    LpSkin.Fill(new Rect(r.x + 10, r.y + 11, 2, 2), LpSkin.Black);
                    LpSkin.Fill(new Rect(r.x + 12, r.y + 7, 2, 2), LpSkin.Black);
                }
                if (it.HasChildren)
                    LpSkin.Fill(new Rect(r.xMax - 10, r.y + 6, 2, 2), LpSkin.Black);
                if (Event.current.type == EventType.MouseDown && hover)
                {
                    if (it.HasChildren)
                    {
                        SubMenu = OpenMenu;
                        SubItem = i;
                        SubPick = -1;
                    }
                    else
                    {
                        DispatchItem(OpenMenu, i);
                        OpenMenu = -1;
                        SubMenu = -1;
                    }
                    Event.current.Use();
                }
            }

            // submenu flyout
            if (SubMenu == OpenMenu && SubItem >= 0 && SubItem < items.Length && items[SubItem].HasChildren)
            {
                MenuItem par = items[SubItem];
                float sw = 110;
                for (int i = 0; i < par.Children.Length; i++)
                    sw = Mathf.Max(sw, 24 + par.Children[i].Text.Length * 7);
                Rect fr = new Rect(box.xMax - 2, box.y + 1 + SubItem * 18, sw, par.Children.Length * 18 + 2);
                LpSkin.Fill(fr, Color.white);
                LpSkin.Sunken(fr);
                for (int i = 0; i < par.Children.Length; i++)
                {
                    Rect cr = new Rect(fr.x + 1, fr.y + 1 + i * 18, fr.width - 2, 18);
                    bool hover = cr.Contains(mp);
                    if (hover) LpSkin.Fill(cr, new Color(0.2f, 0.35f, 0.7f));
                    GUI.Label(new Rect(cr.x + 8, cr.y + 2, cr.width - 10, 16), par.Children[i].Text, LpUi.Black12);
                    if (Event.current.type == EventType.MouseDown && hover)
                    {
                        SubPick = i;
                        OpenMenu = -1;
                        SubMenu = -1;
                        SubItem = -1;
                        Event.current.Use();
                    }
                }
            }
        }

        // ---- right-click canvas popups (rung / instruction / force) ----
        // The original shows these on a right click in the ladder view; the
        // item lists below are verbatim from the 1.87 string table.
        public int CanvasPopup = -1;          // 0 rung, 1 instruction, 2 force
        public Vector2 CanvasPopupPos;
        public int CanvasPopupPick = -1;      // last item picked (consumed by MainApp)

        private static readonly string[] RungPopupItems = new string[]
        {
            "Cut Rung", "Copy Rung", "Paste Rung Above", "Paste Rung Below",
            "Paste Instruction", "Edit Rung Comment",
        };
        private static readonly string[] InstrPopupItems = new string[]
        {
            "Copy", "Paste Left", "Paste Right", "Edit Symbol",
            "Change to XIC --] [--", "Change to XIO --]/[--", "Change to OTE --( )--",
            "Change to OTL --(L)--", "Change to OTU --(U)--",
            "Change to EQU (=)", "Change to NEQ (<>)", "Change to LES (<)",
            "Change to LEQ (<=)", "Change to GRT (>)", "Change to GEQ (=>)",
            "Goto DataTable",
        };
        private static readonly string[] ForcePopupItems = new string[]
        {
            "Force Bit On", "Force Bit Off", "Goto DataTable", "Goto Force Table",
        };

        public void OpenCanvasPopup(int kind, Vector2 screenPos)
        {
            CanvasPopup = kind;
            CanvasPopupPos = screenPos;
            CanvasPopupPick = -1;
        }

        private string[] CanvasPopupItems(int kind)
        {
            return kind == 0 ? RungPopupItems : (kind == 1 ? InstrPopupItems : ForcePopupItems);
        }

        public Rect CanvasPopupBox()
        {
            string[] items = CanvasPopupItems(CanvasPopup);
            float w = 150f;
            for (int i = 0; i < items.Length; i++) w = Mathf.Max(w, 22 + items[i].Length * 7);
            float h = items.Length * 18 + 2;
            float x = Mathf.Min(CanvasPopupPos.x, Screen.width - w - 2f);
            float y = Mathf.Min(CanvasPopupPos.y, Screen.height - h - 2f);
            if (x < 0f) x = 0f;
            if (y < 0f) y = 0f;
            return new Rect(x, y, w, h);
        }

        // -1 = outside the popup, >= 0 = item row under the point
        public int CanvasPopupItemAt(Vector2 p)
        {
            if (CanvasPopup < 0) return -1;
            Rect box = CanvasPopupBox();
            if (!box.Contains(p)) return -1;
            int row = Mathf.FloorToInt((p.y - box.y - 1f) / 18f);
            int n = CanvasPopupItems(CanvasPopup).Length;
            if (row < 0 || row >= n) return -1;
            return row;
        }

        // Painted last, above the rest of the chrome.
        public void DrawCanvasPopup()
        {
            if (CanvasPopup < 0) return;
            string[] items = CanvasPopupItems(CanvasPopup);
            Rect box = CanvasPopupBox();
            LpSkin.Fill(box, Color.white);
            LpSkin.Sunken(box);
            Vector3 mp = Event.current.mousePosition;
            for (int i = 0; i < items.Length; i++)
            {
                Rect r = new Rect(box.x + 1, box.y + 1 + i * 18, box.width - 2, 18);
                bool hover = r.Contains(mp);
                if (hover) LpSkin.Fill(r, new Color(0.2f, 0.35f, 0.7f));
                GUI.Label(new Rect(r.x + 18, r.y + 2, r.width - 20, 16), items[i], LpUi.Black12);
            }
        }

        // leaf click routing: per-menu action channels (consumed by MainApp)
        private void DispatchItem(int menu, int i)
        {
            Mark("menu-item " + menu + "/" + i);
            if (menu == 2) OpenSimLab = i;
            else if (menu == 0) FileAction = i;
            else if (menu == 1) EditAction = i;
            else if (menu == 3) SettingsAction = i;
            else if (menu == 4) CommsAction = i;
            else if (menu == 5) HelpAction = i;
        }

        // toolbar file icons: 0 new, 1 open, 2 save, 3 print, 4 wrench (stub)
        public int Tb1Action = -1;
        // zoom buttons: 1 = in, -1 = out (consumed, reset to 0)
        public int Tb1Zoom = 0;
        // combo popups drawn over the chrome stamp
        public int ComboOpen = -1;
        public string[] ComboValues = new string[] { "OFFLINE", "No Forces", "No Edits", "Forces Disabled" };
        // resting values baked into the pixel-exact chrome stamp; only a
        // changed value is painted again above it (startup frame unchanged)
        private static readonly string[] ComboDefaults = new string[] { "OFFLINE", "No Forces", "No Edits", "Forces Disabled" };
        private static readonly string[][] ComboOptions = new string[][]
        {
            new string[] { "Offline", "DDE Link", "DF1" },
            new string[] { "No Forces", "Forces Exist" },
            new string[] { "No Edits", "Live Edits" },
            new string[] { "Forces Disabled", "Forces Enabled" },
        };
        private Rect[] _comboRects = new Rect[4];
        private string _chipText = "";
        private float _chipUntil;

        public void SetChip(string text, float seconds)
        {
            _chipText = text;
            _chipUntil = Time.unscaledTime + seconds;
        }

        // ---- toolbar row 1 ----
        public void DrawToolbar1(Rect area)
        {
            LpSkin.Fill(area, LpSkin.Chrome);
            float x = 20;
            string[] kinds = new string[] { "new", "open", "save", "print", "", "cut", "copy", "paste" };
            foreach (string k in kinds)
            {
                if (k.Length == 0) { x += 8; continue; }
                Rect r = new Rect(x, area.y + 4, 22, 20);
                if (r.Contains(Event.current.mousePosition)) LpSkin.Raised(r);
                // clipboard icons are disabled (gray) in the original's startup state
                Color tint = (k == "cut" || k == "copy" || k == "paste") ? LpSkin.DarkGray : LpSkin.Black;
                DrawIcon(k, r, tint);
                if (k == "new" || k == "open" || k == "save" || k == "print")
                {
                    if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                    {
                        Tb1Action = k == "new" ? 0 : (k == "open" ? 1 : (k == "save" ? 2 : 3));
                        Event.current.Use();
                    }
                }
                // ...but they are live: they act on the selected ladder rung
                if (k == "cut" || k == "copy" || k == "paste")
                {
                    if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                    {
                        ClipAction = k == "cut" ? 0 : (k == "copy" ? 1 : 2);
                        Mark("toolbar-clip " + ClipAction);
                        Event.current.Use();
                    }
                }
                x += 24;
            }
            // text combo field (original metrics: 208..425)
            Rect combo = new Rect(208, area.y + 4, 217, 20);
            LpSkin.Fill(combo, Color.white);
            LpSkin.Sunken(combo);
            GUI.Label(new Rect(combo.x + 4, combo.y + 3, combo.width - 8, 16), "Text1", LpUi.Black12);
            Rect wr = new Rect(427, area.y + 4, 22, 20); DrawIcon("wrench", wr, LpSkin.Black);
            Rect zi = new Rect(457, area.y + 4, 22, 20); DrawIcon("zoomin", zi, LpSkin.Black);
            Rect zo = new Rect(485, area.y + 4, 22, 20); DrawIcon("zoomout", zo, LpSkin.Black);
            if (Event.current.type == EventType.MouseDown)
            {
                Vector3 mp = Event.current.mousePosition;
                if (wr.Contains(mp)) { Tb1Action = 4; Event.current.Use(); }
                else if (zi.Contains(mp)) { Tb1Zoom = 1; Event.current.Use(); }
                else if (zo.Contains(mp)) { Tb1Zoom = -1; Event.current.Use(); }
            }
        }

        // ---- toolbar row 2 ----
        public void DrawToolbar2(Rect area)
        {
            LpSkin.Fill(area, LpSkin.Chrome);

            // etched group frame around the comm/force block
            Etch(new Rect(4, area.y + 1, 220, 44));

            DrawCombo(0, new Rect(10, area.y + 9, 104, 18));
            DrawCombo(1, new Rect(118, area.y + 9, 96, 18));
            DrawCombo(2, new Rect(10, area.y + 34, 104, 18));
            DrawCombo(3, new Rect(118, area.y + 34, 96, 18));

            // color grid widget: black panel with swatches and yellow ladder rails
            Rect grid = new Rect(228, area.y + 2, 54, 44);
            LpSkin.Fill(grid, Color.black);
            Color[] pal = new Color[]
            {
                new Color32(0x00,0x80,0x00,0xFF), new Color32(0x80,0x00,0x00,0xFF), new Color32(0xFF,0xFF,0x00,0xFF), new Color32(0x00,0x80,0x80,0xFF),
                new Color32(0xFF,0x00,0x00,0xFF), new Color32(0x00,0x00,0xFF,0xFF), new Color32(0xC0,0xC0,0xC0,0xFF), Color.white,
                new Color32(0x80,0x80,0x00,0xFF), new Color32(0x00,0x00,0x80,0xFF), new Color32(0x80,0x00,0x80,0xFF), new Color32(0x00,0xFF,0xFF,0xFF),
                new Color32(0xFF,0x80,0x00,0xFF), new Color32(0x80,0x80,0x80,0xFF), new Color32(0x40,0x40,0x40,0xFF), Color.black
            };
            for (int i = 0; i < 16; i++)
            {
                int cx = i % 4, cy = i / 4;
                LpSkin.Fill(new Rect(grid.x + 3 + cx * 12, grid.y + 4 + cy * 9, 11, 8), pal[i]);
            }
            // yellow ladder rails over the swatches
            LpSkin.Fill(new Rect(grid.x + 16, grid.y, 3, grid.height), new Color32(0xE0, 0xC0, 0x20, 0xFF));
            LpSkin.Fill(new Rect(grid.x + 34, grid.y, 3, grid.height), new Color32(0xE0, 0xC0, 0x20, 0xFF));
            GUI.Label(new Rect(241, area.y + 55, 60, 14), "Node: lo", LpUi.Black10);

            // small round-arrow reset button at the top right of toolbar 2
            Rect rb = new Rect(622, area.y + 4, 18, 12);
            LpSkin.Raised(rb);
            LpSkin.Fill(new Rect(rb.x + 5, rb.y + 3, 8, 1), LpSkin.LogicBlue);
            LpSkin.Fill(new Rect(rb.x + 12, rb.y + 4, 1, 5), LpSkin.LogicBlue);
            LpSkin.Fill(new Rect(rb.x + 5, rb.y + 8, 7, 1), LpSkin.LogicBlue);
            LpSkin.Fill(new Rect(rb.x + 4, rb.y + 7, 1, 4), LpSkin.LogicBlue);

            // instruction buttons
            float bx = 332;
            string[] glyphs = new string[] { "hline", "box", "pipe", "arrow", "coil", "xic", "xio", "osr" };
            foreach (string g in glyphs)
            {
                float w = g == "osr" ? 30 : 24;
                Rect r = new Rect(bx, area.y + 6, w, 22);
                if (r.Contains(Event.current.mousePosition)) LpSkin.Raised(r); else LpSkin.Raised(r);
                DrawInstrGlyph(g, r);
                // the four unambiguous glyphs are live: clicking picks the
                // instruction, the next ladder-canvas click places it
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                {
                    if (g == "xic") PalettePick = PickXic;
                    else if (g == "xio") PalettePick = PickXio;
                    else if (g == "coil") PalettePick = PickCoil;
                    else if (g == "osr") PalettePick = PickOsr;
                    if (PalettePick >= 0) Mark("toolbar-palette " + PalettePick);
                    Event.current.Use();
                }
                bx += w + 2;
            }

            // category tabs (white faces, like the original)
            float tx = 286;
            string[] tabs = new string[] { "User", "Bit", "Timer/Counter", "Input/Output", "Compare", "Con" };
            foreach (string t in tabs)
            {
                float w = 10 + t.Length * 7;
                Rect r = new Rect(tx, area.y + 41, w, 20);
                LpSkin.Fill(r, Color.white);
                LpSkin.Fill(new Rect(r.x, r.y, r.width, 1), LpSkin.LightEdge);
                LpSkin.Fill(new Rect(r.x, r.y, 1, r.height), LpSkin.LightEdge);
                LpSkin.Fill(new Rect(r.x, r.yMax - 1, r.width, 1), LpSkin.DarkGray);
                LpSkin.Fill(new Rect(r.xMax - 1, r.y, 1, r.height), LpSkin.DarkGray);
                GUI.Label(new Rect(r.x + 5, r.y + 2, r.width - 6, 14), t, LpUi.Black10);
                tx += w;
            }
            Rect sp = new Rect(tx + 2, area.y + 41, 14, 20);
            LpSkin.Raised(sp);
            DrawTri(sp, "left");
            Rect sp2 = new Rect(sp.xMax, area.y + 41, 14, 20);
            LpSkin.Raised(sp2);
            DrawTri(sp2, "right");
        }

        // Small etched (sunken-look) group border.
        private void Etch(Rect r)
        {
            LpSkin.Fill(new Rect(r.x, r.y, r.width, 1), LpSkin.DarkGray);
            LpSkin.Fill(new Rect(r.x, r.y, 1, r.height), LpSkin.DarkGray);
            LpSkin.Fill(new Rect(r.x, r.yMax - 1, r.width, 1), LpSkin.LightEdge);
            LpSkin.Fill(new Rect(r.xMax - 1, r.y, 1, r.height), LpSkin.LightEdge);
        }

        private void DrawTri(Rect r, string dir)
        {
            float cy = r.y + r.height / 2f;
            float cx = r.x + r.width / 2f;
            for (int i = 0; i <= 2; i++)
            {
                int h = 1 + i * 2;
                float x = dir == "left" ? cx - 2 + i : cx + 1 - i;
                LpSkin.Fill(new Rect(x, cy - h / 2f + 0.5f, 1, h), LpSkin.Black);
            }
        }

        private void DrawCombo(int idx, Rect r)
        {
            _comboRects[idx] = r;
            LpSkin.Fill(r, Color.white);
            LpSkin.Sunken(r);
            GUI.Label(new Rect(r.x + 3, r.y + 2, r.width - 20, 14), ComboValues[idx], LpUi.Black10);
            Rect arrow = new Rect(r.xMax - 16, r.y, 16, r.height);
            LpSkin.Raised(arrow);
            GUI.Label(new Rect(arrow.x + 4, arrow.y + 1, arrow.width - 4, 14), "v", LpUi.Black10);
            // While a combo popup is open it covers the other combos: only the
            // open one's header may react (it toggles the list closed).
            if (ComboOpen >= 0 && ComboOpen != idx) return;
            if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
            {
                ComboOpen = (ComboOpen == idx) ? -1 : idx;
                Mark("combo-toggle " + idx + " -> " + ComboOpen + " rect " + r.x + "," + r.y);
                Event.current.Use();
            }
        }

        // Overlays painted above the chrome stamp: combo popups and the
        // transient status chip (startup frame unaffected: nothing open).
        public void DrawOverlays(Rect tb2)
        {
            // repaint combo text that differs from the stamped resting state
            for (int i = 0; i < 4; i++)
            {
                if (ComboValues[i] == ComboDefaults[i]) continue;
                Rect r = _comboRects[i];
                Rect inner = new Rect(r.x + 2, r.y + 2, r.width - 19, r.height - 4);
                LpSkin.Fill(inner, Color.white);
                GUI.Label(new Rect(r.x + 3, r.y + 2, r.width - 20, 14), ComboValues[i], LpUi.Black10);
            }
            if (ComboOpen >= 0 && ComboOpen < 4)
            {
                Rect cr = _comboRects[ComboOpen];
                string[] opts = ComboOptions[ComboOpen];
                float w = 110;
                for (int i = 0; i < opts.Length; i++) w = Mathf.Max(w, 24 + opts[i].Length * 7);
                Rect box = new Rect(cr.x, cr.yMax, w, opts.Length * 18 + 2);
                LpSkin.Fill(box, Color.white);
                LpSkin.Sunken(box);
                for (int i = 0; i < opts.Length; i++)
                {
                    Rect r = new Rect(box.x + 1, box.y + 1 + i * 18, box.width - 2, 18);
                    bool hover = r.Contains(Event.current.mousePosition);
                    if (hover) LpSkin.Fill(r, new Color(0.2f, 0.35f, 0.7f));
                    GUI.Label(new Rect(r.x + 20, r.y + 2, r.width - 22, 16), opts[i], LpUi.Black12);
                    if (opts[i] == ComboValues[ComboOpen])
                    {
                        LpSkin.Fill(new Rect(r.x + 8, r.y + 9, 2, 2), LpSkin.Black);
                        LpSkin.Fill(new Rect(r.x + 10, r.y + 11, 2, 2), LpSkin.Black);
                        LpSkin.Fill(new Rect(r.x + 12, r.y + 7, 2, 2), LpSkin.Black);
                    }
                    if (hover && Event.current.type == EventType.MouseDown)
                    {
                        string picked = opts[i];
                        Mark("combo-pick " + ComboOpen + "=" + picked);
                        ComboValues[ComboOpen] = picked;
                        ComboOpen = -1;
                        SetChip(picked, 2.5f);
                        Event.current.Use();
                        break;
                    }
                }
                if (Event.current.type == EventType.MouseDown && !box.Contains(Event.current.mousePosition))
                {
                    Mark("combo-close " + ComboOpen + " at " + Event.current.mousePosition.x + "," + Event.current.mousePosition.y);
                    ComboOpen = -1;
                }
            }
            if (_chipText.Length > 0 && Time.unscaledTime < _chipUntil)
            {
                // status chip sits in the empty right half of toolbar row 2
                Rect chip = new Rect(tb2.xMax - 320, tb2.y + 30, 300, 16);
                LpSkin.Fill(chip, Color.white);
                LpSkin.Sunken(chip);
                GUI.Label(new Rect(chip.x + 4, chip.y + 1, chip.width - 8, 14), _chipText, LpUi.Black10);
            }
        }

        // The driver label sits at the bottom-left of toolbar row 2, on the tab row.
        public void DrawDriverLabel(Rect area)
        {
            GUI.Label(new Rect(20, area.y + 55, 200, 12), "Driver: CSS DDE-Link", LpUi.Black10);
        }

        // ---- status bar ----
        public void DrawStatusBar(Rect area, string hint, string[] fileTabs, string scanField, string modeField)
        {
            LpSkin.Fill(area, LpSkin.Chrome);
            LpSkin.HLine(area.x, area.y, area.width, LpSkin.DarkGray);
            GUI.Label(new Rect(6, area.y + 4, 300, 16), hint, LpUi.Black10);
            float x = 265;
            foreach (string t in fileTabs)
            {
                Rect r = new Rect(x, area.y + 2, 10 + t.Length * 7, area.height - 4);
                LpSkin.Raised(r);
                GUI.Label(new Rect(r.x + 5, r.y + 1, r.width - 6, 16), t, LpUi.Black10);
                x += r.width;
            }
            x += 14;
            Rect f1 = new Rect(x, area.y + 2, 44, area.height - 4);
            LpSkin.Sunken(f1);
            GUI.Label(new Rect(f1.x + 4, f1.y + 1, f1.width - 6, 16), scanField, LpUi.Black10);
            x += f1.width + 10;
            Rect f2 = new Rect(x, area.y + 2, 26, area.height - 4);
            LpSkin.Sunken(f2);
            GUI.Label(new Rect(f2.x + 4, f2.y + 1, f2.width - 6, 16), modeField, LpUi.Black10);
        }

        // ---- MDI child title bar ----
        // Measured off the original: the sim child carries two 646464 top rows
        // (115..116) and a 24-row gradient (119..142); the ladder child one
        // 646464 row (116) and a 29-row gradient (119..147). Both gradients
        // start at row 119 after a 4D4D4D row and an E2E6EF row.
        public void DrawChildTitle(Rect area, string title, int darkTop, int[] grad,
            float gradX, float gradXMax, out Rect content)
        {
            int gradH = grad.Length;
            Color c64 = new Color32(0x64, 0x64, 0x64, 0xFF);
            Color c4D = new Color32(0x4D, 0x4D, 0x4D, 0xFF);
            Color cE2 = new Color32(0xE2, 0xE6, 0xEF, 0xFF);
            for (int i = 0; i < darkTop; i++)
                LpSkin.Fill(new Rect(area.x, area.y + i, area.width, 1), c64);
            float gradY = area.y + darkTop + 2;
            LpSkin.Fill(new Rect(area.x, area.y + darkTop, area.width, 1), c4D);
            LpSkin.Fill(new Rect(area.x, area.y + darkTop + 1, area.width, 1), cE2);
            Rect titleBar = new Rect(gradX, gradY, gradXMax - gradX + 1, gradH);
            GUI.DrawTexture(titleBar, BandTables.GradTexture(grad), ScaleMode.StretchToFill);
            // icon: cyan / black / white bars; ladder child's sits 2px lower
            float iconY = titleBar.y + (darkTop == 1 ? 8 : 6);
            LpSkin.Fill(new Rect(titleBar.x + 8, iconY, 2, 12), new Color32(0x00, 0xFF, 0xFF, 0xFF));
            LpSkin.Fill(new Rect(titleBar.x + 10, iconY, 4, 12), Color.black);
            LpSkin.Fill(new Rect(titleBar.x + 14, iconY, 4, 12), Color.white);
            GUI.Label(new Rect(titleBar.x + 19, titleBar.y + 6, titleBar.width - 130, 16), title, LpUi.Black10);
            // caption buttons: 32x18, right-aligned with 4px margin
            float by = titleBar.y + 4;
            DrawTitleButton(new Rect(titleBar.xMax - 36, by, 32, 18), "close");
            DrawTitleButton(new Rect(titleBar.xMax - 70, by, 32, 18), "max");
            DrawTitleButton(new Rect(titleBar.xMax - 104, by, 32, 18), "min");
            content = new Rect(area.x + 3, gradY + gradH, area.width - 6, area.height - (gradY + gradH - area.y));
        }

        private void DrawTitleButton(Rect r, string kind)
        {
            // gradient face with soft edges, grey glyph (measured)
            LpSkin.Fill(r, new Color32(0xCB, 0xD8, 0xE7, 0xFF));
            LpSkin.Fill(new Rect(r.x, r.y, r.width, 1), new Color32(0x96, 0xA0, 0xAB, 0xFF));
            LpSkin.Fill(new Rect(r.x, r.yMax - 1, r.width, 1), new Color32(0xA7, 0xB1, 0xBC, 0xFF));
            Color g = new Color32(0x63, 0x63, 0x63, 0xFF);
            if (kind == "min") LpSkin.Fill(new Rect(r.x + 12, r.y + 10, 8, 2), g);
            else if (kind == "max")
            {
                LpSkin.Fill(new Rect(r.x + 11, r.y + 5, 10, 1), g);
                LpSkin.Fill(new Rect(r.x + 11, r.y + 12, 10, 1), g);
                LpSkin.Fill(new Rect(r.x + 11, r.y + 5, 1, 8), g);
                LpSkin.Fill(new Rect(r.x + 20, r.y + 5, 1, 8), g);
            }
            else
            {
                for (int i = 0; i < 8; i++)
                {
                    LpSkin.Fill(new Rect(r.x + 12 + i, r.y + 5 + i, 1, 1), g);
                    LpSkin.Fill(new Rect(r.x + 19 - i, r.y + 5 + i, 1, 1), g);
                }
            }
        }

        // ---- Win9x scroll bars ----
        public float ScrollV(Rect rect, float scroll, float viewH, float contentH)
        {
            LpSkin.Fill(rect, LpSkin.Chrome);
            DrawScrollArrow(new Rect(rect.x, rect.y, rect.width, 16), "up");
            DrawScrollArrow(new Rect(rect.x, rect.yMax - 16, rect.width, 16), "down");
            float trackY = rect.y + 16;
            float trackH = rect.height - 32;

            if (contentH <= viewH)
            {
                // fits: full-length thumb, no scrolling
                LpSkin.Fill(new Rect(rect.x + 1, trackY, rect.width - 2, trackH), LpSkin.FaceGray);
                return 0;
            }

            float thumbH = Mathf.Max(20, trackH * viewH / contentH);
            float maxScroll = contentH - viewH;
            float thumbY = trackY + (trackH - thumbH) * (scroll / maxScroll);
            Rect thumb = new Rect(rect.x + 1, thumbY, rect.width - 2, thumbH);
            LpSkin.Fill(thumb, LpSkin.FaceGray);
            if (Event.current.type == EventType.MouseDown && thumb.Contains(Event.current.mousePosition))
            {
                _dragV = true; _dragVOffset = Event.current.mousePosition.y - thumbY; _dragVViewH = viewH; _dragVContentH = contentH; _dragVTrackY = trackY; _dragVTrackH = trackH; _dragVThumbH = thumbH;
                Event.current.Use();
            }
            if (_dragV && Event.current.type == EventType.MouseDrag)
            {
                float ny = Event.current.mousePosition.y - _dragVOffset;
                scroll = (ny - _dragVTrackY) / (_dragVTrackH - _dragVThumbH) * (_dragVContentH - _dragVViewH);
                scroll = Mathf.Clamp(scroll, 0, _dragVContentH - _dragVViewH);
                Event.current.Use();
            }
            if (Event.current.type == EventType.MouseUp && _dragV) { _dragV = false; Event.current.Use(); }
            return scroll;
        }

        private bool _dragV;
        private float _dragVOffset, _dragVViewH, _dragVContentH, _dragVTrackY, _dragVTrackH, _dragVThumbH;

        // Static horizontal scrollbar (content fits): arrows + full-length thumb.
        public void ScrollHStatic(Rect rect)
        {
            LpSkin.Fill(rect, LpSkin.Chrome);
            LpSkin.Raised(new Rect(rect.x, rect.y, 16, rect.height));
            LpSkin.Raised(new Rect(rect.xMax - 16, rect.y, 16, rect.height));
            float cy = rect.y + rect.height / 2f;
            float lcx = rect.x + 8;
            for (int i = 0; i <= 3; i++)
            {
                int h = 1 + i * 2;
                LpSkin.Fill(new Rect(lcx - 3 + i, cy - h / 2f + 0.5f, 1, h), LpSkin.Black);
            }
            float rcx = rect.xMax - 8;
            for (int i = 0; i <= 3; i++)
            {
                int h = 1 + i * 2;
                LpSkin.Fill(new Rect(rcx + 2 - i, cy - h / 2f + 0.5f, 1, h), LpSkin.Black);
            }
            Rect thumb = new Rect(rect.x + 17, rect.y + 1, rect.width - 34, rect.height - 2);
            LpSkin.Fill(thumb, LpSkin.FaceGray);
        }

        private void DrawScrollArrow(Rect r, string dir)
        {
            LpSkin.Raised(r);
            float cx = r.x + r.width / 2;
            float cy = r.y + r.height / 2;
            for (int i = 0; i < 4; i++)
            {
                float w = 8 - i * 2;
                if (dir == "up") LpSkin.Fill(new Rect(cx - w / 2, cy + 2 - i, w, 1), LpSkin.Black);
                else LpSkin.Fill(new Rect(cx - w / 2, cy - 3 + i, w, 1), LpSkin.Black);
            }
        }

        // ---- toolbar icons ----
        private void DrawIcon(string kind, Rect r, Color k)
        {
            switch (kind)
            {
                case "new":
                    LpSkin.Fill(new Rect(r.x + 6, r.y + 3, 10, 14), Color.white);
                    LpSkin.VLine(r.x + 6, r.y + 3, 14, k); LpSkin.VLine(r.x + 15, r.y + 3, 14, k);
                    LpSkin.HLine(r.x + 6, r.y + 3, 10, k); LpSkin.HLine(r.x + 6, r.y + 16, 10, k);
                    LpSkin.Fill(new Rect(r.x + 12, r.y + 3, 4, 4), LpSkin.Chrome);
                    LpSkin.HLine(r.x + 12, r.y + 3, 4, k); LpSkin.VLine(r.x + 12, r.y + 3, 4, k);
                    break;
                case "open":
                    LpSkin.Fill(new Rect(r.x + 4, r.y + 7, 14, 9), new Color32(0xFF, 0xD0, 0x60, 0xFF));
                    LpSkin.Fill(new Rect(r.x + 4, r.y + 5, 6, 3), new Color32(0xFF, 0xD0, 0x60, 0xFF));
                    LpSkin.HLine(r.x + 4, r.y + 7, 14, k); LpSkin.VLine(r.x + 4, r.y + 7, 9, k);
                    LpSkin.VLine(r.x + 17, r.y + 7, 9, k); LpSkin.HLine(r.x + 4, r.y + 15, 14, k);
                    break;
                case "save":
                    LpSkin.Fill(new Rect(r.x + 4, r.y + 4, 14, 14), new Color32(0x60, 0x60, 0x90, 0xFF));
                    LpSkin.Fill(new Rect(r.x + 7, r.y + 4, 8, 6), Color.white);
                    LpSkin.Fill(new Rect(r.x + 13, r.y + 5, 2, 4), new Color32(0x60, 0x60, 0x90, 0xFF));
                    LpSkin.Fill(new Rect(r.x + 7, r.y + 12, 8, 5), Color.white);
                    break;
                case "print":
                    LpSkin.Fill(new Rect(r.x + 5, r.y + 8, 12, 6), LpSkin.DarkGray);
                    LpSkin.Fill(new Rect(r.x + 7, r.y + 4, 8, 5), Color.white);
                    LpSkin.Fill(new Rect(r.x + 7, r.y + 13, 8, 5), Color.white);
                    LpSkin.HLine(r.x + 5, r.y + 8, 12, k);
                    break;
                case "cut":
                    LpSkin.Fill(new Rect(r.x + 6, r.y + 5, 3, 8), k);
                    LpSkin.Fill(new Rect(r.x + 12, r.y + 5, 3, 8), k);
                    LpSkin.Fill(new Rect(r.x + 8, r.y + 12, 5, 3), k);
                    break;
                case "copy":
                    LpSkin.Fill(new Rect(r.x + 5, r.y + 4, 9, 11), Color.white);
                    LpSkin.VLine(r.x + 5, r.y + 4, 11, k); LpSkin.HLine(r.x + 5, r.y + 4, 9, k); LpSkin.VLine(r.x + 13, r.y + 4, 11, k); LpSkin.HLine(r.x + 5, r.y + 14, 9, k);
                    LpSkin.Fill(new Rect(r.x + 9, r.y + 7, 8, 10), Color.white);
                    LpSkin.VLine(r.x + 9, r.y + 7, 10, k); LpSkin.HLine(r.x + 9, r.y + 7, 8, k); LpSkin.VLine(r.x + 16, r.y + 7, 10, k); LpSkin.HLine(r.x + 9, r.y + 16, 8, k);
                    break;
                case "paste":
                    LpSkin.Fill(new Rect(r.x + 5, r.y + 5, 10, 12), new Color32(0xC0, 0x80, 0x40, 0xFF));
                    LpSkin.Fill(new Rect(r.x + 8, r.y + 3, 6, 4), LpSkin.DarkGray);
                    LpSkin.Fill(new Rect(r.x + 9, r.y + 8, 8, 9), Color.white);
                    LpSkin.VLine(r.x + 9, r.y + 8, 9, k); LpSkin.HLine(r.x + 9, r.y + 8, 8, k); LpSkin.VLine(r.x + 16, r.y + 8, 9, k); LpSkin.HLine(r.x + 9, r.y + 16, 8, k);
                    break;
                case "wrench":
                    for (int i = 0; i < 10; i++) LpSkin.Fill(new Rect(r.x + 6 + i, r.y + 14 - i, 2, 2), LpSkin.DarkGray);
                    LpSkin.Fill(new Rect(r.x + 12, r.y + 3, 6, 5), LpSkin.DarkGray);
                    LpSkin.Fill(new Rect(r.x + 14, r.y + 4, 3, 3), LpSkin.Chrome);
                    break;
                case "zoomin":
                case "zoomout":
                    DrawRing(r.x + 6, r.y + 4, 8, k);
                    for (int i = 0; i < 5; i++) LpSkin.Fill(new Rect(r.x + 13 + i, r.y + 12 + i, 2, 1), k);
                    if (kind == "zoomin") { LpSkin.Fill(new Rect(r.x + 9, r.y + 7, 3, 1), k); LpSkin.Fill(new Rect(r.x + 10, r.y + 6, 1, 3), k); }
                    else { LpSkin.Fill(new Rect(r.x + 9, r.y + 7, 3, 1), k); }
                    break;
            }
        }

        private void DrawRing(float cx, float cy, int d, Color c)
        {
            LpSkin.Fill(new Rect(cx + 2, cy, d - 4, 1), c);
            LpSkin.Fill(new Rect(cx + 2, cy + d - 1, d - 4, 1), c);
            LpSkin.Fill(new Rect(cx, cy + 2, 1, d - 4), c);
            LpSkin.Fill(new Rect(cx + d - 1, cy + 2, 1, d - 4), c);
            LpSkin.Fill(new Rect(cx + 1, cy + 1, 1, 1), c);
            LpSkin.Fill(new Rect(cx + d - 2, cy + 1, 1, 1), c);
            LpSkin.Fill(new Rect(cx + 1, cy + d - 2, 1, 1), c);
            LpSkin.Fill(new Rect(cx + d - 2, cy + d - 2, 1, 1), c);
        }

        private void DrawInstrGlyph(string g, Rect r)
        {
            float cx = r.x + r.width / 2;
            float cy = r.y + r.height / 2;
            switch (g)
            {
                // first two palette glyphs render blue (selected-instruction highlight)
                case "hline": LpSkin.HLine(r.x + 4, cy, r.width - 8, LpSkin.LogicBlue); break;
                case "box":
                    LpSkin.Fill(new Rect(cx - 5, cy - 4, 10, 8), Color.white);
                    LpSkin.HLine(cx - 5, cy - 4, 10, LpSkin.LogicBlue); LpSkin.HLine(cx - 5, cy + 3, 10, LpSkin.LogicBlue);
                    LpSkin.VLine(cx - 5, cy - 4, 8, LpSkin.LogicBlue); LpSkin.VLine(cx + 4, cy - 4, 8, LpSkin.LogicBlue);
                    break;
                case "pipe":
                    LpSkin.VLine(cx - 5, cy - 5, 10, LpSkin.Black); LpSkin.VLine(cx + 4, cy - 5, 10, LpSkin.Black);
                    LpSkin.HLine(cx - 2, cy, 4, LpSkin.Black);
                    break;
                case "arrow":
                    LpSkin.HLine(cx - 6, cy, 8, LpSkin.Black);
                    LpSkin.Fill(new Rect(cx + 2, cy - 2, 1, 5), LpSkin.Black);
                    LpSkin.Fill(new Rect(cx + 1, cy - 1, 1, 3), LpSkin.Black);
                    LpSkin.VLine(cx + 5, cy - 5, 10, LpSkin.Black);
                    break;
                case "coil":
                    LpSkin.HLine(cx - 7, cy, 4, LpSkin.Black); LpSkin.HLine(cx + 3, cy, 4, LpSkin.Black);
                    LpSkin.Fill(new Rect(cx - 3, cy - 4, 1, 8), LpSkin.Black);
                    LpSkin.Fill(new Rect(cx + 2, cy - 4, 1, 8), LpSkin.Black);
                    break;
                case "xic":
                case "xio":
                    LpSkin.HLine(cx - 7, cy, 4, LpSkin.Black); LpSkin.HLine(cx + 3, cy, 4, LpSkin.Black);
                    LpSkin.Fill(new Rect(cx - 3, cy - 4, 2, 8), LpSkin.Black);
                    LpSkin.Fill(new Rect(cx - 3, cy - 4, 3, 1), LpSkin.Black);
                    LpSkin.Fill(new Rect(cx - 3, cy + 3, 3, 1), LpSkin.Black);
                    LpSkin.Fill(new Rect(cx + 2, cy - 4, 2, 8), LpSkin.Black);
                    LpSkin.Fill(new Rect(cx + 1, cy - 4, 3, 1), LpSkin.Black);
                    LpSkin.Fill(new Rect(cx + 1, cy + 3, 3, 1), LpSkin.Black);
                    if (g == "xio") for (int i = 0; i < 6; i++) LpSkin.Fill(new Rect(cx - 2 + i, cy + 3 - i, 1, 1), LpSkin.Black);
                    break;
                case "osr":
                    GUI.Label(new Rect(r.x + 2, r.y + 3, r.width - 3, 16), "OSR", LpUi.Black10);
                    break;
            }
        }
    }
}