// SLC 500 address model + parser/formatter.
// Pure C# (no UnityEngine) so it can be unit-tested with dotnet and compiled by Unity 4.5.
//
// Grammar:  <Letter><FileNumber?> : <Element> ( / <BitOrName> )?
//   I:1/0     -> Input image, slot(element) 1, bit 0        (no file number)
//   O:2/2     -> Output image, element 2, bit 2
//   B3:0/5    -> Bit file B3, element 0, bit 5
//   N7:0      -> Integer file N7, element 0 (word)
//   T4:1      -> Timer file T4, element 1
//   T4:1/DN   -> Timer T4:1 done bit
//   C5:1      -> Counter file C5, element 1
//   R6:0      -> Control file R6, element 0
//   F8:0      -> Real file F8, element 0
using System;
using System.Globalization;
using System.Text;

namespace LadderSim.Engine
{
    public struct SlcAddress
    {
        public char FileType;      // I,O,B,N,T,C,R,F,S,A
        public int FileNumber;     // 3 for B3, 7 for N7, 4 for T4; 0 for I/O (I:, O:)
        public int Element;        // word/element index; for I/O this is the slot
        public int Bit;            // 0..15 bit index, or -1 when not bit-level
        public string BitName;     // named bit (DN/EN/TT/CU/CD) or null

        public SlcAddress(char fileType, int fileNumber, int element, int bit, string bitName)
        {
            FileType = fileType;
            FileNumber = fileNumber;
            Element = element;
            Bit = bit;
            BitName = bitName;
        }

        public bool IsBitLevel
        {
            get { return Bit >= 0 || BitName != null; }
        }

        public bool IsValid
        {
            get { return FileType != '\0'; }
        }

        // Canonical text form, e.g. "I:1/0", "B3:0/5", "N7:0", "T4:1/DN".
        public string ToText()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(FileType);
            if (FileNumber > 0)
            {
                // I/O files never carry a file number in LogixPro/RSLogix text.
                sb.Append(FileNumber.ToString(CultureInfo.InvariantCulture));
            }
            sb.Append(':');
            sb.Append(Element.ToString(CultureInfo.InvariantCulture));
            if (BitName != null)
            {
                sb.Append('/');
                sb.Append(BitName);
            }
            else if (Bit >= 0)
            {
                sb.Append('/');
                sb.Append(Bit.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public override string ToString()
        {
            return ToText();
        }

        public static bool TryParse(string text, out SlcAddress result)
        {
            result = new SlcAddress();
            if (text == null) return false;
            text = text.Trim();
            if (text.Length < 3) return false;

            int i = 0;
            char fileType = text[i];
            if (!IsFileTypeChar(fileType)) return false;
            i++;

            // Optional file number digits (B3, N7, T4, C5, R6, F8). I/O have none.
            int fileNumber = 0;
            int numStart = i;
            while (i < text.Length && text[i] >= '0' && text[i] <= '9') { i++; }
            if (i > numStart)
            {
                if (!int.TryParse(text.Substring(numStart, i - numStart), NumberStyles.Integer, CultureInfo.InvariantCulture, out fileNumber))
                    return false;
            }

            if (i >= text.Length || text[i] != ':') return false;
            i++; // skip ':'

            // Element
            int elemStart = i;
            while (i < text.Length && text[i] >= '0' && text[i] <= '9') { i++; }
            if (i == elemStart) return false;
            int element;
            if (!int.TryParse(text.Substring(elemStart, i - elemStart), NumberStyles.Integer, CultureInfo.InvariantCulture, out element))
                return false;

            int bit = -1;
            string bitName = null;

            if (i < text.Length && text[i] == '/')
            {
                i++;
                int subStart = i;
                while (i < text.Length && IsSubChar(text[i])) { i++; }
                string sub = text.Substring(subStart, i - subStart);
                if (sub.Length == 0) return false;
                bool allDigits = true;
                for (int k = 0; k < sub.Length; k++)
                {
                    if (sub[k] < '0' || sub[k] > '9') { allDigits = false; break; }
                }
                if (allDigits)
                {
                    if (!int.TryParse(sub, NumberStyles.Integer, CultureInfo.InvariantCulture, out bit)) return false;
                    if (bit < 0 || bit > 63) return false;
                }
                else
                {
                    bitName = sub.ToUpperInvariant();
                }
            }

            result = new SlcAddress(fileType, fileNumber, element, bit, bitName);
            return true;
        }

        public static SlcAddress Parse(string text)
        {
            SlcAddress a;
            if (!TryParse(text, out a))
                throw new FormatException("Invalid SLC address: " + text);
            return a;
        }

        public static bool TryValidate(string text)
        {
            SlcAddress a;
            return TryParse(text, out a);
        }

        private static bool IsFileTypeChar(char c)
        {
            switch (c)
            {
                case 'I': case 'O': case 'B': case 'N': case 'T':
                case 'C': case 'R': case 'F': case 'S': case 'A':
                case 'M': case 'D':
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsSubChar(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }
    }
}