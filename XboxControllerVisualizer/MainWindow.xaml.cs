using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SharpDX.XInput;

namespace XboxControllerVisualizer
{
    public partial class MainWindow : Window
    {
        private Controller[] controllers;
        private Controller activeController;
        private DispatcherTimer timer;

        public MainWindow()
        {
            InitializeComponent();

            // Setup possible controllers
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

            // Setup timer (60 FPS)
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(16);
            timer.Tick += UpdateUI;
            timer.Start();
        }

        // Refresh controller list when dropdown opens
        private void ControllerSelect_DropDownOpened(object sender, EventArgs e)
        {
            ControllerSelect.Items.Clear();
            for (int i = 0; i < controllers.Length; i++)
            {
                if (controllers[i].IsConnected)
                {
                    ControllerSelect.Items.Add($"Controller {i + 1}");
                }
            }

            if (ControllerSelect.Items.Count > 0)
            {
                if (ControllerSelect.SelectedIndex == -1)
                    ControllerSelect.SelectedIndex = 0;
            }
            else
            {
                ControllerSelect.Items.Add("No controllers connected");
                ControllerSelect.SelectedIndex = 0;
            }
        }

        private void UpdateUI(object sender, EventArgs e)
        {
            if (ControllerSelect.SelectedIndex == -1 || ControllerSelect.SelectedItem.ToString().StartsWith("No"))
            {
                StickDot.Fill = System.Windows.Media.Brushes.Red;
                StickVector.Visibility = Visibility.Hidden;
                return;
            }

            // Parse controller index from text ("Controller 1" → 0)
            int index = int.Parse(ControllerSelect.SelectedItem.ToString().Split(' ')[1]) - 1;
            activeController = controllers[index];

            if (!activeController.IsConnected)
            {
                StickDot.Fill = System.Windows.Media.Brushes.Red;
                StickVector.Visibility = Visibility.Hidden;
                return;
            }

            var state = activeController.GetState();
            float x = 0, y = 0;

            if (StickSelect.SelectedIndex == 0) // Left
            {
                x = Normalize(state.Gamepad.LeftThumbX);
                y = Normalize(state.Gamepad.LeftThumbY);
            }
            else // Right
            {
                x = Normalize(state.Gamepad.RightThumbX);
                y = Normalize(state.Gamepad.RightThumbY);
            }

            // Map (-1..1, -1..1) to circle radius 150 px
            double centerX = 250;
            double centerY = 170;
            double radius = 150;

            double dotX = centerX + x * radius - StickDot.Width / 2;
            double dotY = centerY - y * radius - StickDot.Height / 2; // Y inverted

            Canvas.SetLeft(StickDot, dotX);
            Canvas.SetTop(StickDot, dotY);
            StickDot.Fill = System.Windows.Media.Brushes.Lime;

            // Update vector line
            StickVector.X1 = centerX;
            StickVector.Y1 = centerY;
            StickVector.X2 = centerX + x * radius;
            StickVector.Y2 = centerY - y * radius;
            StickVector.Visibility = Visibility.Visible;
        }


        private float Normalize(short value)
        {
            if (value < 0)
                return (float)value / 32768f;
            return (float)value / 32767f;
        }
    }
}
