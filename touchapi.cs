using System;
using System.Runtime.InteropServices;

namespace TouchSimulator.Native
{
    public enum POINTER_INPUT_TYPE : uint
    {
        PT_POINTER = 1,
        PT_TOUCH   = 2,
        PT_PEN     = 3,
        PT_MOUSE   = 4,
    }

    [Flags]
    public enum POINTER_FLAGS : uint
    {
        POINTER_FLAG_NONE       = 0x0000,
        POINTER_FLAG_NEW        = 0x0001,
        POINTER_FLAG_INRANGE    = 0x0002,
        POINTER_FLAG_INCONTACT  = 0x0004,
        POINTER_FLAG_FIRSTBUTTON= 0x0010,
        POINTER_FLAG_PRIMARY    = 0x0020,
        POINTER_FLAG_CONFIDENCE = 0x0040,
        POINTER_FLAG_DOWN       = 0x0100,
        POINTER_FLAG_UPDATE     = 0x0200,
        POINTER_FLAG_UP         = 0x0400,
    }

    [Flags]
    public enum TOUCH_FLAGS : uint { TOUCH_FLAG_NONE = 0 }

    [Flags]
    public enum TOUCH_MASK : uint
    {
        TOUCH_MASK_NONE          = 0x0000,
        TOUCH_MASK_CONTACTAREA = 0x0001,
        TOUCH_MASK_ORIENTATION = 0x0002,
        TOUCH_MASK_PRESSURE    = 0x0004,
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT  { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINTER_INFO
    {
        public POINTER_INPUT_TYPE pointerType;
        public uint               pointerId;
        public uint               frameId;
        public POINTER_FLAGS      pointerFlags;
        public IntPtr             sourceDevice;
        public IntPtr             hwndTarget;
        public POINT              ptPixelLocation;
        public POINT              ptPixelLocationRaw;
        public POINT              ptHimetricLocation;
        public POINT              ptHimetricLocationRaw;
        public uint               dwTime;
        public uint               historyCount;
        public IntPtr             InputData;
        public uint               dwKeyStates;
        public ulong              PerformanceCount;
        public int                ButtonChangeType;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINTER_TOUCH_INFO
    {
        public POINTER_INFO pointerInfo;
        public TOUCH_FLAGS  touchFlags;
        public TOUCH_MASK   touchMask;
        public RECT         rcContact;
        public RECT         rcContactRaw;
        public int          orientation;
        public int          pressure;
    }

    public static class TouchApi
    {
        [DllImport("user32.dll", SetLastError = true, CallingConvention = CallingConvention.StdCall)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool InitializeTouchInjection(
            uint maxCount, 
            uint dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool InjectTouchInput(
            int count,
            [MarshalAs(UnmanagedType.LPArray), In] POINTER_TOUCH_INFO[] contacts);
    }
}