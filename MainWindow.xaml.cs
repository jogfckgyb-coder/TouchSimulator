using System;
using System.Windows;
using System.Windows.Controls; // This fixes the 'Canvas' error
using System.Windows.Input;    // This is needed for mouse events
using System.Windows.Threading;
using System.Collections.Generic;
using System.Windows.Media;
using TouchSimulator.Services;


namespace TouchSimulator
{
    public partial class MainWindow : Window
    {
        private List<Finger> _fingers = new List<Finger>();
        private int _activeFingerCount = 1;
        private bool _dragging;
        private readonly List<System.Windows.Shapes.Ellipse> _markers = new();

        public MainWindow()
        {
            InitializeComponent();
            InitializeFingers();

            // Try to initialize injection at startup so we surface errors early.
            try { TouchInjector.EnsureInitialized(); StatusLabel.Text = "Ready."; }
            catch (Exception ex) { StatusLabel.Text = "Init failed: " + ex.Message; }
        }

        // --- Drag the finger dot around the canvas ---
        private void ScreenCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragging = true;
            FingerDot.CaptureMouse();
            MoveFingerTo(e.GetPosition(ScreenCanvas));
        }

        private void ScreenCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            MoveFingerTo(e.GetPosition(ScreenCanvas));
        }

        private void ScreenCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _dragging = false;
            FingerDot.ReleaseMouseCapture();

            // 1. Mark all active fingers as no longer being held down
            for (int i = 0; i < _activeFingerCount; i++)
            {
                _fingers[i].IsActive = false;
            }

            // 2. Redraw the markers so they visually "release" 
            // (opacity drops, thick black border disappears)
            DrawFingerMarkers();
        }

        private void MoveFingerTo(Point p)
        {
            // 1. Calculate base clamped position (for the primary finger)
            double baseX = Math.Max(0, Math.Min(ScreenCanvas.ActualWidth - 40, p.X - 20));
            double baseY = Math.Max(0, Math.Min(ScreenCanvas.ActualHeight - 40, p.Y - 20));

            // 2. Keep your original FingerDot following the primary finger
            Canvas.SetLeft(FingerDot, baseX);
            Canvas.SetTop(FingerDot, baseY);

            // 3. Read the hold duration from the UI
                if (int.TryParse(TxtHoldDuration.Text, out int duration))
                {
                    foreach (var f in _fingers) f.HoldDurationMs = duration;
                }

            // 4. Update our Finger model list for ALL active fingers
            for (int i = 0; i < _activeFingerCount; i++)
            {
                // Space them out horizontally by 50 pixels each
                double offsetX = i * 50; 
                double offsetY = 0;

                double fingerX = baseX + offsetX;
                double fingerY = baseY + offsetY;

                // Update the model
                _fingers[i].X = fingerX;
                _fingers[i].Y = fingerY;
                _fingers[i].IsActive = _dragging; // Active while dragging
            }

            // 5. Update the UI text based on the primary finger (Finger 1)
            int sx = (int)(baseX * (SystemParameters.PrimaryScreenWidth / ScreenCanvas.ActualWidth));
            int sy = (int)(baseY * (SystemParameters.PrimaryScreenHeight / ScreenCanvas.ActualHeight));
            
            TxtX.Text = sx.ToString();
            TxtY.Text = sy.ToString();
            CoordsLabel.Text = $"Screen: ({sx}, {sy})"; 

            // 6. Redraw the visual markers for all active fingers
            DrawFingerMarkers();
        }

        private void DrawFingerMarkers()
        {
            if (ScreenCanvas == null) return;

            // Remove old markers
            foreach (var m in _markers) 
            {
                ScreenCanvas.Children.Remove(m);
            }
            _markers.Clear();

            // Draw new markers for each active finger
            for (int i = 0; i < _activeFingerCount && i < _fingers.Count; i++)
            {
                var f = _fingers[i];
                var circle = new System.Windows.Shapes.Ellipse
                {
                    Width = 40, 
                    Height = 40,
                    Fill = f.Color,
                    Opacity = f.IsActive ? 0.9 : 0.5, // Brighter when held down
                    IsHitTestVisible = false // Lets mouse clicks pass through to the canvas
                };
                
                // Add a thick black border ONLY when the finger is actively held down
                if (f.IsActive)
                {
                    circle.Stroke = Brushes.Black;
                    circle.StrokeThickness = 3;
                }


                ScreenCanvas.Children.Add(circle);
                
                // Position the marker based on the finger's updated X/Y
                Canvas.SetLeft(circle, f.X);
                Canvas.SetTop(circle, f.Y);
                
                _markers.Add(circle);
            }
        }

        // --- Execute the tap ---
        private void OnExecuteTap(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtX.Text, out int x) ||
                !int.TryParse(TxtY.Text, out int y) ||
                !int.TryParse(TxtTapCount.Text, out int count) || count < 1)
            {
                StatusLabel.Text = "Invalid input.";
                return;
            }

            try
            {
                for (int i = 0; i < count; i++)
                {
                    TouchInjector.Tap(pointerId: 1, x: x, y: y);
                    if (i < count - 1)
                        Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
                        // yield so the OS processes each tap
                    System.Threading.Thread.Sleep(80);
                }
                StatusLabel.Text = $"Tapped {count}x at ({x},{y}).";
            }
            catch (Exception ex)
            {
                StatusLabel.Text = "Error: " + ex.Message;
            }
        }
        
        private void OnExecuteHold(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtHoldDuration.Text, out int duration) || duration < 0)
            {
                StatusLabel.Text = "Invalid hold duration.";
                return;
            }

            try
            {
                StatusLabel.Text = $"Holding {_activeFingerCount} finger(s) for {duration}ms...";
                
                // Force the UI to update the text before we freeze the thread with Sleep
                Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);

                // 1. Send POINTER DOWN for all active fingers
                for (int i = 0; i < _activeFingerCount; i++)
                {
                    var f = _fingers[i];
                    
                    // Convert canvas coordinates to actual screen coordinates
                    int sx = (int)(f.X * (SystemParameters.PrimaryScreenWidth / ScreenCanvas.ActualWidth));
                    int sy = (int)(f.Y * (SystemParameters.PrimaryScreenHeight / ScreenCanvas.ActualHeight));
                    
                    // Inject the touch down event using the finger's unique ID
                    TouchInjector.TouchDown(f.PointerId, sx, sy); 
                }

                // 2. Wait for the specified duration
                System.Threading.Thread.Sleep(duration);

                // 3. Send POINTER UP for all active fingers
                for (int i = 0; i < _activeFingerCount; i++)
                {
                    var f = _fingers[i];
                    
                    int sx = (int)(f.X * (SystemParameters.PrimaryScreenWidth / ScreenCanvas.ActualWidth));
                    int sy = (int)(f.Y * (SystemParameters.PrimaryScreenHeight / ScreenCanvas.ActualHeight));
                    
                    // Inject the touch up event
                    TouchInjector.TouchUp(f.PointerId, sx, sy);
                }

                StatusLabel.Text = $"Hold complete for {duration}ms.";
            }
            catch (Exception ex)
            {
                StatusLabel.Text = "Error: " + ex.Message;
            }
        }
        
        private void InitializeFingers()
        {
            var colors = new[] { Brushes.Red, Brushes.Blue, Brushes.Green, Brushes.Orange, Brushes.Purple };

            for (int i = 0; i < 5; i++)
            {
                _fingers.Add(new Finger
                {
                    PointerId = i + 1,
                    Color = colors[i],
                    IsActive = false
                });
            }
        }

        private void FingerCountCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // IMPORTANT: this fires during InitializeComponent, before StatusLabel exists
            if (StatusLabel == null || FingerCountCombo == null) return;

            if (FingerCountCombo.SelectedItem is ComboBoxItem item &&
                int.TryParse(item.Content?.ToString(), out int count))
            {
                _activeFingerCount = count;
                FingerHeader.Text = count == 1 ? "Finger #1" : $"Fingers #1–#{count}";
                StatusLabel.Text = $"Using {count} finger(s), pointer IDs 1–{count}.";
                DrawFingerMarkers();
            }
        }       
    }
}