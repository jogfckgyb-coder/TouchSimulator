using System;
using System.Threading;
using TouchSimulator.Native;
using System.Runtime.InteropServices;
using static TouchSimulator.Native.TouchApi;

namespace TouchSimulator.Services
{
    public static class TouchInjector
    {
        private static uint _nextPointerId = 1;
        private static uint _nextFrameId   = 1;
        private static bool _initialized;

        public static void EnsureInitialized()
        {
            if (_initialized) return;

            // Try with the absolute minimum first
            bool success = InitializeTouchInjection(1, 3); // 3 = TOUCH_FEEDBACK_NONE

            if (!success)
            {
                int errorCode = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                
                // Try once more with different parameters
                success = InitializeTouchInjection(5, 1); // 1 = TOUCH_FEEDBACK_DEFAULT
                
                if (!success)
                {
                    errorCode = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                    
                    throw new InvalidOperationException(
                        $"InitializeTouchInjection failed. \n" +
                        $"Win32 Error Code: {errorCode}\n" +
                        $"Tried (1, 3) and (5, 1) - both failed.\n" +
                        $"This usually means:\n" +
                        $"1. Not running as Administrator\n" +
                        $"2. Another app has locked the touch injection API\n" +
                        $"3. Windows Touch service is disabled\n\n" +
                        $"Try: Restart PC, then immediately run as Admin before opening other apps.");
                }
            }
            
            _initialized = true;
        }
        /// <summary>
        /// Performs a single tap at (x,y) in screen pixels with the given pointer id.
        /// </summary>
        public static void Tap(int pointerId, int x, int y, int contactRadius = 20)
        {
            EnsureInitialized();

            // 1) DOWN — finger touches the surface
            Inject(pointerId, x, y, contactRadius,
                POINTER_FLAGS.POINTER_FLAG_NEW |
                POINTER_FLAGS.POINTER_FLAG_INRANGE |
                POINTER_FLAGS.POINTER_FLAG_INCONTACT |
                POINTER_FLAGS.POINTER_FLAG_DOWN);

            Thread.Sleep(30); // small gap so the OS registers the contact

            // 2) UP — finger lifts
            Inject(pointerId, x, y, contactRadius,
                POINTER_FLAGS.POINTER_FLAG_UP);
        }

        /// <summary>
        /// Presses a finger down at (x,y) and holds it.
        /// </summary>
        public static void TouchDown(int pointerId, int x, int y, int contactRadius = 20)
        {
            EnsureInitialized();
            Inject(pointerId, x, y, contactRadius,
                POINTER_FLAGS.POINTER_FLAG_NEW |
                POINTER_FLAGS.POINTER_FLAG_INRANGE |
                POINTER_FLAGS.POINTER_FLAG_INCONTACT |
                POINTER_FLAGS.POINTER_FLAG_DOWN);
        }

        /// <summary>
        /// Moves an already pressed finger to a new (x,y). (Ready for Step 4!)
        /// </summary>
        public static void TouchMove(int pointerId, int x, int y, int contactRadius = 20)
        {
            EnsureInitialized();
            Inject(pointerId, x, y, contactRadius,
                POINTER_FLAGS.POINTER_FLAG_INRANGE |
                POINTER_FLAGS.POINTER_FLAG_INCONTACT |
                POINTER_FLAGS.POINTER_FLAG_UPDATE);
        }

        /// <summary>
        /// Releases a finger that was pressed at (x,y).
        /// </summary>
        public static void TouchUp(int pointerId, int x, int y, int contactRadius = 20)
        {
            EnsureInitialized();
            Inject(pointerId, x, y, contactRadius,
                POINTER_FLAGS.POINTER_FLAG_UP);
        }
        private static void Inject(int pointerId, int x, int y, int radius, POINTER_FLAGS flags)
        {
            var touch = new POINTER_TOUCH_INFO
            {
                pointerInfo = new POINTER_INFO
                {
                    pointerType    = POINTER_INPUT_TYPE.PT_TOUCH,
                    pointerId      = (uint)pointerId,
                    frameId        = _nextFrameId++,
                    pointerFlags   = flags,
                    ptPixelLocation = new POINT { X = x, Y = y },
                    ptPixelLocationRaw = new POINT { X = x, Y = y },
                },
                touchFlags = TOUCH_FLAGS.TOUCH_FLAG_NONE,
                touchMask  = TOUCH_MASK.TOUCH_MASK_CONTACTAREA |
                             TOUCH_MASK.TOUCH_MASK_ORIENTATION |
                             TOUCH_MASK.TOUCH_MASK_PRESSURE,
                rcContact = new RECT
                {
                    Left   = x - radius,
                    Right  = x + radius,
                    Top    = y - radius,
                    Bottom = y + radius,
                },
                rcContactRaw = new RECT
                {
                    Left   = x - radius,
                    Right  = x + radius,
                    Top    = y - radius,
                    Bottom = y + radius,
                },
                orientation = 90,
                pressure    = 1024,
            };

            if (!InjectTouchInput(1, new[] { touch }))
                throw new InvalidOperationException(
                    $"InjectTouchInput failed. Win32 error: {Marshal.GetLastWin32Error()}");
        }
    }
}