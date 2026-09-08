using System;
using System.Windows;
using System.Windows.Controls;

namespace WindowsAlgicIme
{
    public class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Construct your interactive interface canvas directly inside raw C# memory
            Window mainWindow = new Window
            {
                Title = "Algic IME Configuration Panel (necrose99)",
                Width = 500,
                Height = 300,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(20) };

            TextBlock label = new TextBlock 
            { 
                Text = "Active Ingestion Testing Input Zone:", 
                Margin = new Thickness(0, 0, 0, 10),
                FontWeight = FontWeights.Bold
            };

            TextBox inputField = new TextBox { Height = 40, FontSize = 16 };
            
            // Core wiring loop connects your text inputs straight to your external file listener
            Interceptor interceptor = new Interceptor();
            inputField.PreviewKeyDown += interceptor.AlgicDynamicKeyInterceptor;

            panel.Children.Add(label);
            panel.Children.Add(inputField);
            mainWindow.Content = panel;

            mainWindow.Show();
        }
    }
}
