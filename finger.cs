using System.Windows.Media;

namespace TouchSimulator // Make sure this matches your project namespace!
{
    public class Finger
    {
        // The unique ID for this specific touch point (1 through 5)
        public int PointerId { get; set; } 
        
        // The X and Y coordinates on the screen/canvas
        public double X { get; set; } 
        public double Y { get; set; } 
        
        // Is this finger currently touching the screen?
        public bool IsActive { get; set; } 
        
        // A color just so we can see them on the screen
        public Brush Color { get; set; }

        // NEW: Placeholder for hold duration (in milliseconds)
        public int HoldDurationMs { get; set; } = 500;
    }
}