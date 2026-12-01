using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace KeyPaw
{
    [Flags]
    internal enum MouseButtons : ushort
    {
        Left = 0x0001,
        Right = 0x0004,
        Middle = 0x0010,
        Back = 0x0040,
        Forward = 0x0100,
        VerticalWheel = 0x0400,
        HorizontalWheel = 0x0800
    }

    internal struct KeyStroke
    {
        internal int Code;
        internal int Scan;
        internal int Flags;

        internal bool Released { get { return (Flags & 1) != 0; } }
        internal bool Extended { get { return (Flags & 2) != 0; } }
    }

    internal sealed class RawInput : IDisposable
    {
        private const int WmInput = 0x00FF;
        private const uint ReadInput = 0x10000003;
        private const uint InputSink = 0x00000100;
        private const uint Remove = 0x00000001;
        private const int Mouse = 0;
        private const int Keyboard = 1;
        private const int KeyboardPacketSize = 16;
        private const int MousePacketSize = 24;
        private readonly uint headerSize = (uint)Marshal.SizeOf(typeof(InputHeader));
        private readonly HwndSource window;
        private readonly Action<KeyStroke> onKey;
        private readonly Action<int, int, MouseButtons, short> onMouse;
        private readonly IntPtr packet;
        private bool enabled;
        private bool disposed;
        private bool haveAbsolutePosition;
        private int absoluteX, absoluteY;

        internal RawInput(HwndSource window, Action<KeyStroke> onKey, Action<int, int, MouseButtons, short> onMouse)
        {
            this.window = window;
            this.onKey = onKey;
            this.onMouse = onMouse;
            packet = Marshal.AllocHGlobal((int)headerSize + MousePacketSize);
            window.AddHook(WindowProcedure);
        }

        internal bool SetEnabled(bool requested)
        {
            if (requested == enabled)
                return true;

            uint flags = requested ? InputSink : Remove;
            IntPtr target = requested ? window.Handle : IntPtr.Zero;
            var registrations = new[]
            {
                new InputDevice { UsagePage = 1, Usage = 6, Flags = flags, Window = target },
                new InputDevice { UsagePage = 1, Usage = 2, Flags = flags, Window = target }
            };
            if (!RegisterRawInputDevices(registrations, (uint)registrations.Length, (uint)Marshal.SizeOf(typeof(InputDevice))))
                return false;
            haveAbsolutePosition = false;
            enabled = requested;
            return true;
        }

        private IntPtr WindowProcedure(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message != WmInput || !enabled)
                return IntPtr.Zero;

            uint size = headerSize + MousePacketSize;
            uint bytes = GetRawInputData(lParam, ReadInput, packet, ref size, headerSize);
            if (bytes != uint.MaxValue && bytes >= headerSize)
                DecodePacket(bytes);
            return IntPtr.Zero;
        }

        private void DecodePacket(uint bytes)
        {

            IntPtr data = IntPtr.Add(packet, (int)headerSize);
            int type = Marshal.ReadInt32(packet);
            if (type == Keyboard && bytes >= headerSize + KeyboardPacketSize)
            {
                var key = new KeyStroke
                {
                    Scan = (ushort)Marshal.ReadInt16(data, 0),
                    Flags = (ushort)Marshal.ReadInt16(data, 2),
                    Code = (ushort)Marshal.ReadInt16(data, 6)
                };
                if (key.Code > 0 && key.Code < 0xFF)
                    onKey(key);
            }
            else if (type == Mouse && bytes >= headerSize + MousePacketSize)
            {
                int x = Marshal.ReadInt32(data, 12);
                int y = Marshal.ReadInt32(data, 16);
                if ((Marshal.ReadInt16(data) & 1) != 0)
                {
                    int previousX = haveAbsolutePosition ? absoluteX : x;
                    int previousY = haveAbsolutePosition ? absoluteY : y;
                    absoluteX = x;
                    absoluteY = y;
                    haveAbsolutePosition = true;
                    x = ScaleAbsolute(x - previousX);
                    y = ScaleAbsolute(y - previousY);
                }
                var buttons = (MouseButtons)(ushort)Marshal.ReadInt16(data, 4);
                onMouse(x, y, buttons, Marshal.ReadInt16(data, 6));
            }
        }

        private static int ScaleAbsolute(int difference)
        {
            return Math.Sign(difference) * (int)Math.Ceiling(Math.Abs(difference / 32.0));
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            SetEnabled(false);
            if (!window.IsDisposed)
                window.RemoveHook(WindowProcedure);
            Marshal.FreeHGlobal(packet);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct InputDevice
        {
            public ushort UsagePage;
            public ushort Usage;
            public uint Flags;
            public IntPtr Window;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct InputHeader
        {
            public uint Type;
            public uint Size;
            public IntPtr Device;
            public IntPtr Parameter;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterRawInputDevices([In] InputDevice[] devices, uint count, uint size);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(IntPtr input, uint command, IntPtr data, ref uint size, uint headerSize);
    }
}
