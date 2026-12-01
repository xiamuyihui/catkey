using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace KeyPaw
{
    internal sealed class KeyLabels
    {
        private const int Shift = 0x10, Ctrl = 0x11, Alt = 0x12, Caps = 0x14, Num = 0x90;
        private const int LeftWin = 0x5B, RightWin = 0x5C;
        private const int LeftShift = 0xA0, RightShift = 0xA1, LeftCtrl = 0xA2, RightCtrl = 0xA3;
        private const int LeftAlt = 0xA4, RightAlt = 0xA5;
        private static readonly int[] Modifiers = { LeftShift, RightShift, LeftCtrl, RightCtrl, LeftAlt, RightAlt, LeftWin, RightWin };
        private static readonly Dictionary<int, string> Names = new Dictionary<int, string>
        {
            {0x08, "Backspace"}, {0x09, "Tab"}, {0x0D, "Enter"}, {0x13, "Pause"}, {Caps, "Caps Lock"},
            {0x1B, "Esc"}, {0x20, "空格"}, {0x21, "Page Up"}, {0x22, "Page Down"}, {0x23, "End"},
            {0x24, "Home"}, {0x25, "←"}, {0x26, "↑"}, {0x27, "→"}, {0x28, "↓"}, {0x2C, "Print Screen"},
            {0x2D, "Insert"}, {0x2E, "Delete"}, {0x5D, "菜单键"}, {Num, "Num Lock"}, {0x91, "Scroll Lock"},
            {Shift, "Shift"}, {Ctrl, "Ctrl"}, {Alt, "Alt"}, {LeftShift, "Shift"}, {RightShift, "Shift"},
            {LeftCtrl, "Ctrl"}, {RightCtrl, "Ctrl"}, {LeftAlt, "Alt"}, {RightAlt, "Alt"}, {LeftWin, "Win"}, {RightWin, "Win"},
            {0xBA, ";"}, {0xBB, "="}, {0xBC, ","}, {0xBD, "-"}, {0xBE, "."}, {0xBF, "/"},
            {0xC0, "`"}, {0xDB, "["}, {0xDC, "\\"}, {0xDD, "]"}, {0xDE, "'"}, {0xE2, "\\"},
            {0xAD, "静音"}, {0xAE, "音量 −"}, {0xAF, "音量 +"}, {0xB0, "下一曲"},
            {0xB1, "上一曲"}, {0xB2, "停止播放"}, {0xB3, "播放／暂停"}
        };

        private readonly byte[] state = new byte[256];
        private readonly StringBuilder text = new StringBuilder(16);

        internal void Reset()
        {
            Array.Clear(state, 0, state.Length);
            foreach (int code in Modifiers)
                if ((GetAsyncKeyState(code) & 0x8000) != 0)
                    state[code] = 0x80;
            state[Caps] = (byte)(GetKeyState(Caps) & 1);
            state[Num] = (byte)(GetKeyState(Num) & 1);
        }

        internal void Track(KeyStroke key)
        {
            int code = Normalize(key);
            if (code == Caps || code == Num)
            {
                if (!key.Released && (state[code] & 0x80) == 0)
                    state[code] ^= 1;
                state[code] = (byte)((state[code] & 1) | (key.Released ? 0 : 0x80));
            }
            else if ((code >= LeftShift && code <= RightAlt) || code == LeftWin || code == RightWin)
                state[code] = key.Released ? (byte)0 : (byte)0x80;
        }

        internal string Describe(KeyStroke key, out bool printable)
        {
            printable = false;
            int code = Normalize(key);
            string label = Label(code);
            if ((code >= LeftShift && code <= RightAlt) || code == LeftWin || code == RightWin)
                return label;

            state[Shift] = (byte)(state[LeftShift] | state[RightShift]);
            state[Ctrl] = (byte)(state[LeftCtrl] | state[RightCtrl]);
            state[Alt] = (byte)(state[LeftAlt] | state[RightAlt]);
            bool win = (state[LeftWin] | state[RightWin]) != 0;
            bool shifted = state[Shift] != 0;
            bool control = state[Ctrl] != 0;
            bool alt = state[Alt] != 0;
            bool altGr = state[RightAlt] != 0 && state[LeftAlt] == 0;

            if (!win && ((!control && !alt) || altGr) && code != 0x20)
            {
                string value = Translate(code, key.Scan);
                if (value != null)
                {
                    printable = true;
                    return value;
                }
            }

            string prefix = (control ? "Ctrl + " : "") + (alt ? "Alt + " : "") +
                (shifted ? "Shift + " : "") + (win ? "Win + " : "");
            return prefix + label;
        }

        private string Translate(int code, int scan)
        {
            IntPtr foreground = GetForegroundWindow();
            uint foregroundThread = foreground == IntPtr.Zero ? 0 : GetWindowThreadProcessId(foreground, IntPtr.Zero);
            text.Clear();
            // Bit 2 reads the active layout without changing its dead-key state.
            int length = ToUnicodeEx((uint)code, (uint)scan, state, text, text.Capacity, 4, GetKeyboardLayout(foregroundThread));
            if (length == 0)
                return null;

            string value = text.ToString();
            if (value.Length == 0 || char.IsControl(value, 0))
                return null;
            return length < 0 ? value.Substring(0, 1) : value.Substring(0, Math.Min(length, value.Length));
        }

        private static string Label(int code)
        {
            string label;
            if (Names.TryGetValue(code, out label))
                return label;
            if ((code >= 0x30 && code <= 0x39) || (code >= 0x41 && code <= 0x5A))
                return ((char)code).ToString();
            if (code >= 0x60 && code <= 0x69)
                return "小键盘 " + (code - 0x60).ToString(CultureInfo.InvariantCulture);
            if (code >= 0x70 && code <= 0x87)
                return "F" + (code - 0x6F).ToString(CultureInfo.InvariantCulture);
            return "键 " + code.ToString("X2", CultureInfo.InvariantCulture);
        }

        private static int Normalize(KeyStroke key)
        {
            if (key.Code == Shift)
                return key.Scan == 0x36 ? RightShift : LeftShift;
            if (key.Code == Ctrl)
                return key.Extended ? RightCtrl : LeftCtrl;
            if (key.Code == Alt)
                return key.Extended ? RightAlt : LeftAlt;
            return key.Code;
        }

        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int code);
        [DllImport("user32.dll")] private static extern short GetKeyState(int code);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, IntPtr processId);
        [DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(uint threadId);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int ToUnicodeEx(uint code, uint scan, byte[] state, [Out] StringBuilder buffer, int capacity, uint flags, IntPtr layout);
    }
}
