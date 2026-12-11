// SLC 500 process-image + data-table memory model.
// Pure C# (no UnityEngine). Word-based files grow on demand; timers/counters are typed elements.
using System;
using System.Collections.Generic;

namespace LadderSim.Engine
{
    public sealed class TimerElement
    {
        public int Preset;          // PRE
        public int Accumulated;     // AC / ACC
        public double TimeBaseSeconds = 0.1;
        public bool En;             // enable bit
        public bool Tt;             // timing bit
        public bool Dn;             // done bit
        public double AccFrac;      // transient: sub-tick accumulation remainder

        public TimerElement Clone()
        {
            TimerElement t = new TimerElement();
            t.Preset = Preset; t.Accumulated = Accumulated; t.TimeBaseSeconds = TimeBaseSeconds;
            t.En = En; t.Tt = Tt; t.Dn = Dn; t.AccFrac = AccFrac;
            return t;
        }
    }

    public sealed class CounterElement
    {
        public int Preset;          // PRE
        public int Accumulated;     // AC / ACC
        public bool Cu;             // count-up input state (reflects CU condition)
        public bool Cd;             // count-down input state
        public bool Dn;             // done bit
        public bool Ov;             // overflow (CTD below -32768) / underflow

        public CounterElement Clone()
        {
            CounterElement c = new CounterElement();
            c.Preset = Preset; c.Accumulated = Accumulated; c.Cu = Cu; c.Cd = Cd; c.Dn = Dn; c.Ov = Ov;
            return c;
        }
    }

    public sealed class PlcMemory
    {
        // Word files: fileType ('I','O','B','N','R') -> fileNumber -> word array (each 16-bit).
        private readonly Dictionary<char, Dictionary<int, ushort[]>> _words = new Dictionary<char, Dictionary<int, ushort[]>>();
        // Timers: fileNumber -> element array.
        private readonly Dictionary<int, TimerElement[]> _timers = new Dictionary<int, TimerElement[]>();
        // Counters: fileNumber -> element array.
        private readonly Dictionary<int, CounterElement[]> _counters = new Dictionary<int, CounterElement[]>();
        // Real files: fileNumber -> float array.
        private readonly Dictionary<int, float[]> _reals = new Dictionary<int, float[]>();

        private const int DefaultElementCount = 64;

        private ushort[] EnsureWordFile(char fileType, int fileNumber, int element)
        {
            Dictionary<int, ushort[]> byNum;
            if (!_words.TryGetValue(fileType, out byNum))
            {
                byNum = new Dictionary<int, ushort[]>();
                _words[fileType] = byNum;
            }
            ushort[] arr;
            if (!byNum.TryGetValue(fileNumber, out arr))
            {
                arr = new ushort[DefaultElementCount];
                byNum[fileNumber] = arr;
            }
            if (element >= arr.Length) Array.Resize(ref arr, NextPowerOfTwo(element + 1));
            byNum[fileNumber] = arr;
            return arr;
        }

        private TimerElement[] EnsureTimers(int fileNumber, int element)
        {
            TimerElement[] arr;
            if (!_timers.TryGetValue(fileNumber, out arr))
            {
                arr = new TimerElement[DefaultElementCount];
                _timers[fileNumber] = arr;
            }
            if (element >= arr.Length) Array.Resize(ref arr, NextPowerOfTwo(element + 1));
            _timers[fileNumber] = arr;
            return arr;
        }

        private CounterElement[] EnsureCounters(int fileNumber, int element)
        {
            CounterElement[] arr;
            if (!_counters.TryGetValue(fileNumber, out arr))
            {
                arr = new CounterElement[DefaultElementCount];
                _counters[fileNumber] = arr;
            }
            if (element >= arr.Length) Array.Resize(ref arr, NextPowerOfTwo(element + 1));
            _counters[fileNumber] = arr;
            return arr;
        }

        private float[] EnsureReals(int fileNumber, int element)
        {
            float[] arr;
            if (!_reals.TryGetValue(fileNumber, out arr))
            {
                arr = new float[DefaultElementCount];
                _reals[fileNumber] = arr;
            }
            if (element >= arr.Length) Array.Resize(ref arr, NextPowerOfTwo(element + 1));
            _reals[fileNumber] = arr;
            return arr;
        }

        private static int NextPowerOfTwo(int n)
        {
            int p = 16;
            while (p < n) p <<= 1;
            return p;
        }

        // ---- Timer / Counter element access ----

        public TimerElement GetTimer(int fileNumber, int element)
        {
            TimerElement[] arr = EnsureTimers(fileNumber, element);
            if (arr[element] == null) arr[element] = new TimerElement();
            return arr[element];
        }

        public CounterElement GetCounter(int fileNumber, int element)
        {
            CounterElement[] arr = EnsureCounters(fileNumber, element);
            if (arr[element] == null) arr[element] = new CounterElement();
            return arr[element];
        }

        // ---- Word access ----

        public ushort GetWord(SlcAddress addr)
        {
            ushort[] arr = EnsureWordFile(addr.FileType, addr.FileNumber, addr.Element);
            return arr[addr.Element];
        }

        public void SetWord(SlcAddress addr, ushort value)
        {
            ushort[] arr = EnsureWordFile(addr.FileType, addr.FileNumber, addr.Element);
            arr[addr.Element] = value;
        }

        // Signed 16-bit interpretation (N7 arithmetic).
        public short GetInt16(SlcAddress addr)
        {
            return unchecked((short)GetWord(addr));
        }

        public void SetInt16(SlcAddress addr, short value)
        {
            SetWord(addr, unchecked((ushort)value));
        }

        public float GetReal(int fileNumber, int element)
        {
            float[] arr = EnsureReals(fileNumber, element);
            return arr[element];
        }

        public void SetReal(int fileNumber, int element, float value)
        {
            float[] arr = EnsureReals(fileNumber, element);
            arr[element] = value;
        }

        // ---- Bit access ----

        public bool GetBit(SlcAddress addr)
        {
            // Timer/counter named bits.
            if (addr.BitName != null)
            {
                if (addr.FileType == 'T')
                {
                    TimerElement t = GetTimer(addr.FileNumber, addr.Element);
                    return GetTimerBit(t, addr.BitName);
                }
                if (addr.FileType == 'C')
                {
                    CounterElement c = GetCounter(addr.FileNumber, addr.Element);
                    return GetCounterBit(c, addr.BitName);
                }
                return false;
            }

            int bitIndex = addr.Bit;
            if (bitIndex < 0)
            {
                // Whole-word as boolean: non-zero => true.
                return GetWord(addr) != 0;
            }

            ushort[] arr = EnsureWordFile(addr.FileType, addr.FileNumber, addr.Element);
            ushort w = arr[addr.Element];
            return ((w >> bitIndex) & 1) != 0;
        }

        public void SetBit(SlcAddress addr, bool value)
        {
            if (addr.BitName != null)
            {
                if (addr.FileType == 'T')
                {
                    TimerElement t = GetTimer(addr.FileNumber, addr.Element);
                    SetTimerBit(t, addr.BitName, value);
                    return;
                }
                if (addr.FileType == 'C')
                {
                    CounterElement c = GetCounter(addr.FileNumber, addr.Element);
                    SetCounterBit(c, addr.BitName, value);
                    return;
                }
                return;
            }

            int bitIndex = addr.Bit;
            if (bitIndex < 0)
            {
                SetWord(addr, value ? (ushort)1 : (ushort)0);
                return;
            }

            ushort[] arr = EnsureWordFile(addr.FileType, addr.FileNumber, addr.Element);
            ushort w = arr[addr.Element];
            if (value) w |= (ushort)(1u << bitIndex);
            else w &= unchecked((ushort)~(1u << bitIndex));
            arr[addr.Element] = w;
        }

        private static bool GetTimerBit(TimerElement t, string name)
        {
            switch (name)
            {
                case "EN": return t.En;
                case "TT": return t.Tt;
                case "DN": return t.Dn;
                default: return false;
            }
        }

        private static void SetTimerBit(TimerElement t, string name, bool v)
        {
            switch (name)
            {
                case "EN": t.En = v; break;
                case "TT": t.Tt = v; break;
                case "DN": t.Dn = v; break;
            }
        }

        private static bool GetCounterBit(CounterElement c, string name)
        {
            switch (name)
            {
                case "CU": return c.Cu;
                case "CD": return c.Cd;
                case "DN": return c.Dn;
                case "OV": return c.Ov;
                default: return false;
            }
        }

        private static void SetCounterBit(CounterElement c, string name, bool v)
        {
            switch (name)
            {
                case "CU": c.Cu = v; break;
                case "CD": c.Cd = v; break;
                case "DN": c.Dn = v; break;
                case "OV": c.Ov = v; break;
            }
        }

        // Clear everything (Clear Data Table) — zeroes word files, timers, counters, reals.
        public void ClearAll()
        {
            foreach (KeyValuePair<char, Dictionary<int, ushort[]>> kv in _words)
            {
                foreach (KeyValuePair<int, ushort[]> kv2 in kv.Value)
                {
                    Array.Clear(kv2.Value, 0, kv2.Value.Length);
                }
            }
            foreach (KeyValuePair<int, TimerElement[]> kv in _timers)
            {
                foreach (TimerElement t in kv.Value)
                {
                    if (t != null) { t.En = false; t.Tt = false; t.Dn = false; t.Accumulated = 0; t.AccFrac = 0; }
                }
            }
            foreach (KeyValuePair<int, CounterElement[]> kv in _counters)
            {
                foreach (CounterElement c in kv.Value)
                {
                    if (c != null) { c.Cu = false; c.Cd = false; c.Dn = false; c.Accumulated = 0; c.Ov = false; }
                }
            }
            foreach (KeyValuePair<int, float[]> kv in _reals)
            {
                Array.Clear(kv.Value, 0, kv.Value.Length);
            }
        }
    }
}