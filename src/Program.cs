using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

[assembly: AssemblyTitle("CueReplay")]
[assembly: AssemblyDescription("Local replay, frame search, step guides and GIF export for Windows")]
[assembly: AssemblyProduct("CueReplay")]
[assembly: AssemblyCompany("CueReplay contributors")]
[assembly: AssemblyVersion("0.5.0.0")]
[assembly: AssemblyFileVersion("0.5.0.0")]

namespace CueReplay
{
    internal static class UI
    {
        public static Stream Resource(string key)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(key);
        }

        public static T Load<T>(string key)
        {
            using (var stream = Resource(key)) return (T)XamlReader.Load(stream);
        }

        public static BitmapFrame Logo()
        {
            using (var stream = Resource("Logo.png"))
                return BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }

        public static Style Style(string key) { return (Style)Application.Current.FindResource(key); }
        public static Brush Brush(string key) { return (Brush)Application.Current.FindResource(key); }
        public static void Visible(UIElement item, bool show)
        {
            item.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        }

        public static Button Button(string text, string style, Action call)
        {
            var button = new Button { Content = text, Style = Style(style) };
            button.Click += delegate { call(); };
            return button;
        }

        public static string Time(long ms)
        {
            long seconds = Math.Max(0, ms / 1000);
            return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }

        public static void Fit(Window window)
        {
            Rect work = SystemParameters.WorkArea;
            window.MinWidth = Math.Min(window.MinWidth, work.Width);
            window.MinHeight = Math.Min(window.MinHeight, work.Height);
            window.Width = Math.Min(window.Width, work.Width - 10);
            if (window.SizeToContent == SizeToContent.Manual)
                window.Height = Math.Min(window.Height, work.Height - 10);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                app.Resources = UI.Load<ResourceDictionary>("Theme.xaml");
                var studio = new Studio(Preferences.Read());
                app.MainWindow = studio.Main;
                studio.Start();
                app.Run(studio.Main);
            }
            catch (Exception e)
            {
                string hint = "CueReplay could not continue. Windows x64 and .NET Framework 4.8 are required.";
                MessageBox.Show(hint + "\n0x" + e.GetBaseException().HResult.ToString("X8"),
                    "CueReplay", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
