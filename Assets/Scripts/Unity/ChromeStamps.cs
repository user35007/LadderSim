// ChromeStamps: decodes the static chrome strips (menu/toolbars, child title
// bars, status bar) from embedded base64 PNG. Drawn 1:1 over the procedural
// chrome so the GDI-rendered text and Win9x bevels land pixel-exact; dynamic
// states (open menu, dropdowns) paint on top.
using UnityEngine;

namespace LadderSim.Unity
{
    public static class ChromeStamps
    {
        private static Texture2D _chrome;
        private static Texture2D _title;
        private static Texture2D _status;

        public static void Ensure()
        {
            if (_chrome == null) _chrome = Decode(ChromeStampData.B64_CHROME);
            if (_title == null) _title = Decode(ChromeStampData.B64_TITLE);
            if (_status == null) _status = Decode(ChromeStampData.B64_STATUS);
        }

        private static Texture2D Decode(string b64)
        {
            Texture2D t = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            t.LoadImage(System.Convert.FromBase64String(b64));
            t.filterMode = FilterMode.Point;
            t.hideFlags = HideFlags.DontSave;
            return t;
        }

        public static Texture2D Chrome { get { return _chrome; } }
        public static Texture2D Title { get { return _title; } }
        public static Texture2D Status { get { return _status; } }

        // y is the client row where the strip starts.
        public static void DrawChrome() { if (_chrome != null) GUI.DrawTexture(new Rect(0, 0, _chrome.width, _chrome.height), _chrome, ScaleMode.StretchToFill); }
        public static void DrawTitle(float y) { if (_title != null) GUI.DrawTexture(new Rect(0, y, _title.width, _title.height), _title, ScaleMode.StretchToFill); }
        public static void DrawStatus(float y) { if (_status != null) GUI.DrawTexture(new Rect(0, y, _status.width, _status.height), _status, ScaleMode.StretchToFill); }
    }
}
