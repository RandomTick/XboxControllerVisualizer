using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SharpDX.XInput;

namespace XboxControllerVisualizer
{
    public partial class MainWindow : Window
    {
        private Controller[] controllers;
        private Controller activeController;
        private DispatcherTimer timer;

        // Cached brushes driven by settings
        private SolidColorBrush _bgBrush;
        private SolidColorBrush _lineBrush;
        private SolidColorBrush _dotBrush;

        public MainWindow()
        {
            InitializeComponent();

            // Setup controllers
            controllers = new Controller[]
            {
                new Controller(UserIndex.One),
                new Controller(UserIndex.Two),
                new Controller(UserIndex.Three),
                new Controller(UserIndex.Four)
            };

            StickSelect.Items.Add("Left Stick");
            StickSelect.Items.Add("Right Stick");
            StickSelect.SelectedIndex = 0;

            activeController = controllers[0];

            // Load user settings and apply theme
            ApplyThemeFromSettings();

            // 60 FPS timer
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += UpdateUI;
            timer.Start();
        }

        private void ApplyThemeFromSettings()
        {
            var s = Properties.Settings.Default;

            // Parse hex strings to colors with fallbacks
            Color bg = ParseHexOrFallback(s.BackgroundHex, ColorFromHex("#1e1e1e"));
            Color line = ParseHexOrFallback(s.LineHex, Colors.Lime);
            Color dot = ParseHexOrFallback(s.DotHex, Colors.Lime);

            _bgBrush = new SolidColorBrush(bg);
            _lineBrush = new SolidColorBrush(line);
            _dotBrush = new SolidColorBrush(dot);

            // Apply to UI elements that care
            StickCanvas.Background = _bgBrush;
            CrosshairHorizontal.Stroke = _lineBrush;
            CrosshairVertical.Stroke = _lineBrush;
            StickBackground.Stroke = _lineBrush;
            StickVector.Stroke = _dotBrush;
            StickDot.Fill = _dotBrush;

            // Optional: also recolor the big circle to match line color (or keep gray)
            
        }

        private static Color ParseHexOrFallback(string hex, Color fallback)
        {
            try
            {
                return ColorFromHex(hex);
            }
            catch
            {
                return fallback;
            }
        }

        private static Color ColorFromHex(string hex)
        {
            // Supports #RGB, #ARGB, #RRGGBB, #AARRGGBB
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        private void SettingsBtn_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SettingsWindow(); // see section 4
            dlg.Owner = this;
            if (dlg.ShowDialog() == true)
            {
                // Re-apply after save
                ApplyThemeFromSettings();
            }
        }

        private void ControllerSelect_DropDownOpened(object sender, EventArgs e)
        {
            // Remember which controller was selected before we rebuild the list
            int prevIndex = -1;

            if (ControllerSelect.SelectedItem != null &&
                !ControllerSelect.SelectedItem.ToString().StartsWith("No"))
            {
                // "Controller 1" -> 0
                var parts = ControllerSelect.SelectedItem.ToString().Split(' ');
                if (parts.Length == 2 && int.TryParse(parts[1], out int num))
                {
                    prevIndex = num - 1;
                }
            }

            ControllerSelect.Items.Clear();

            // Rebuild the list with only connected controllers
            for (int i = 0; i < controllers.Length; i++)
            {
                if (controllers[i].IsConnected)
                {
                    ControllerSelect.Items.Add($"Controller {i + 1}");
                }
            }

            // No connected controllers → show placeholder
            if (ControllerSelect.Items.Count == 0)
            {
                ControllerSelect.Items.Add("No controllers connected");
                ControllerSelect.SelectedIndex = 0;
                return;
            }

            // Try to restore previous selection if that controller is still connected
            if (prevIndex >= 0 && prevIndex < controllers.Length && controllers[prevIndex].IsConnected)
            {
                string label = $"Controller {prevIndex + 1}";
                ControllerSelect.SelectedItem = label;
            }
            else
            {
                // Previous controller is gone → fall back to first connected one
                if (ControllerSelect.SelectedIndex < 0)
                    ControllerSelect.SelectedIndex = 0;
            }
        }


        private void UpdateUI(object sender, EventArgs e)
        {
            if (ControllerSelect.SelectedIndex == -1 || ControllerSelect.SelectedItem.ToString().StartsWith("No"))
            {
                StickDot.Fill = Brushes.Red;
                StickVector.Visibility = Visibility.Hidden;
                return;
            }

            int index = int.Parse(ControllerSelect.SelectedItem.ToString().Split(' ')[1]) - 1;
            activeController = controllers[index];

            if (!activeController.IsConnected)
            {
                StickDot.Fill = Brushes.Red;
                StickVector.Visibility = Visibility.Hidden;
                return;
            }

            var state = activeController.GetState();
            float x, y;
            if (StickSelect.SelectedIndex == 0)
            {
                x = Normalize(state.Gamepad.LeftThumbX);
                y = Normalize(state.Gamepad.LeftThumbY);
            }
            else
            {
                x = Normalize(state.Gamepad.RightThumbX);
                y = Normalize(state.Gamepad.RightThumbY);
            }

            double centerX = 250, centerY = 170, radius = 150;
            double dotCenterX = centerX + x * radius;
            double dotCenterY = centerY - y * radius;

            Canvas.SetLeft(StickDot, dotCenterX - StickDot.Width / 2);
            Canvas.SetTop(StickDot, dotCenterY - StickDot.Height / 2);

            // Keep the dot color from settings when connected
            StickDot.Fill = _dotBrush;

            // Vector line center -> dot
            StickVector.X1 = centerX;
            StickVector.Y1 = centerY;
            StickVector.X2 = dotCenterX;
            StickVector.Y2 = dotCenterY;
            StickVector.Stroke = _dotBrush;
            StickVector.Visibility = Visibility.Visible;
        }

        private float Normalize(short value)
        {
            return value < 0 ? (float)value / 32768f : (float)value / 32767f;
        }
    }
}
