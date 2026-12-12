// LpUi: lazily-created GUI styles for the replica chrome.
using UnityEngine;

namespace LadderSim.Unity
{
    public static class LpUi
    {
        public static GUIStyle Black10;
        public static GUIStyle Black12;
        public static GUIStyle Blue10;
        public static GUIStyle Blue12;
        public static GUIStyle Tag10;
        public static GUIStyle Art8;
        public static GUIStyle Art8Right;
        public static GUIStyle Art8White;
        public static GUIStyle Art8Center;
        public static GUIStyle Art8WhiteShadow;
        public static GUIStyle Art7;
        public static GUIStyle Art7White;

        private static bool _ready;
        private static GUIStyle _art8WhiteCenter;

        // White, centered variant of the 8px art face (canvas captions/strips).
        public static GUIStyle Art8WhiteCenter()
        {
            if (_art8WhiteCenter == null)
            {
                GUIStyle basis = Art8 != null ? Art8 : GUI.skin.label;
                _art8WhiteCenter = new GUIStyle(basis);
                _art8WhiteCenter.normal.textColor = Color.white;
                _art8WhiteCenter.alignment = TextAnchor.MiddleCenter;
            }
            return _art8WhiteCenter;
        }

        public static void Ensure()
        {
            if (_ready) return;
            _ready = true;

            Black10 = new GUIStyle(GUI.skin.label);
            Black10.fontSize = 10;
            Black10.normal.textColor = Color.black;
            Black10.alignment = TextAnchor.MiddleLeft;
            Black10.wordWrap = false;

            Black12 = new GUIStyle(GUI.skin.label);
            Black12.fontSize = 12;
            Black12.normal.textColor = Color.black;
            Black12.alignment = TextAnchor.MiddleLeft;

            Blue10 = new GUIStyle(Black10);
            Blue10.normal.textColor = new Color32(0x00, 0x00, 0xFF, 0xFF);
            Blue10.alignment = TextAnchor.MiddleCenter;

            Blue12 = new GUIStyle(Blue10);
            Blue12.fontSize = 12;

            Tag10 = new GUIStyle(GUI.skin.label);
            Tag10.fontSize = 10;
            Tag10.normal.textColor = Color.black;
            Tag10.alignment = TextAnchor.MiddleCenter;

            Art8 = new GUIStyle(GUI.skin.label);
            Art8.fontSize = 10;
            Art8.normal.textColor = Color.black;
            Art8.alignment = TextAnchor.MiddleLeft;

            Art8Right = new GUIStyle(Art8);
            Art8Right.alignment = TextAnchor.MiddleRight;

            Art8White = new GUIStyle(Art8);
            Art8White.normal.textColor = Color.white;

            Art8Center = new GUIStyle(Art8);
            Art8Center.alignment = TextAnchor.MiddleCenter;

            // Small face for the door panel / operator-button labels.
            Art7 = new GUIStyle(GUI.skin.label);
            Art7.fontSize = 7;
            Art7.normal.textColor = Color.black;
            Art7.alignment = TextAnchor.MiddleLeft;

            Art7White = new GUIStyle(Art7);
            Art7White.normal.textColor = Color.white;

            // offset shadow copy of the white art font (canvas label outlines)
            Art8WhiteShadow = new GUIStyle(Art8White);
            Art8WhiteShadow.padding = new RectOffset(0, 0, 0, 0);
        }
    }
}