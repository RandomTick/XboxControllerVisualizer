using System;
using System.Windows;
using System.Windows.Forms; // for ColorDialog
using System.Windows.Media;

namespace XboxControllerVisualizer
{
    public partial class SettingsWindow : Window
    {
        public SettingsWindow()
        {
            InitializeComponent();

            var s = Properties.Settings.Default;
            BgHex.Text = s.BackgroundHex;
            LineHex.Text = s.LineHex;
            DotHex.Text = s.DotHex;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            // Basic validation: try to parse colors
            if (!TryParse(BgHex.Text) || !TryParse(LineHex.Text) || !TryParse(DotHex.Text))
            {
                System.Windows.MessageBox.Show("Please enter valid hex colors like #1e1e1e or #00FF00.", "Invalid color", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var s = Properties.Settings.Default;
            s.BackgroundHex = BgHex.Text;
            s.LineHex = LineHex.Text;
            s.DotHex = DotHex.Text;
            s.Save();

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private static bool TryParse(string hex)
        {
            try
            {
                var _ = (Color)ColorConverter.ConvertFromString(hex);
                return true;
            }
            catch { return false; }
        }

        private void PickBg_Click(object sender, RoutedEventArgs e) => PickInto(BgHex);
        private void PickLine_Click(object sender, RoutedEventArgs e) => PickInto(LineHex);
        private void PickDot_Click(object sender, RoutedEventArgs e) => PickInto(DotHex);

        private void PickInto(System.Windows.Controls.TextBox tb)
        {
            using (var dlg = new ColorDialog())
            {
                dlg.FullOpen = true;
                dlg.AnyColor = true;

                // Try to seed dialog with current color
                try
                {
                    var c = (Color)ColorConverter.ConvertFromString(tb.Text);
                    dlg.Color = System.Drawing.Color.FromArgb(c.A, c.R, c.G, c.B);
                }
                catch { /* ignore */ }

                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    var c = dlg.Color;
                    tb.Text = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
                }
            }
        }
    }
}
