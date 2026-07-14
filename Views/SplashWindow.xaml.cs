using System;
using System.Windows;

namespace FactureTAXI.Views
{
    public partial class SplashWindow : Window
    {
        public SplashWindow()
        {
            InitializeComponent();
        }

        public void SetProgress(double percentage, string statusMessage)
        {
            Dispatcher.Invoke(() =>
            {
                ProgBar.Value = percentage;
                TxtStatus.Text = statusMessage;
                TxtPercent.Text = $"{Math.Round(percentage)} %";
            });
        }
    }
}
