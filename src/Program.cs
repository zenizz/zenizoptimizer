using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Markup;

namespace ZenizApp
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                app.DispatcherUnhandledException += delegate (object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                {
                    MessageBox.Show("Ошибка операции:\n\n" + e.Exception.Message, "Optimizer (by zeniz)", MessageBoxButton.OK, MessageBoxImage.Warning);
                    e.Handled = true;
                };

                // Load embedded Styles.xaml into global application resources
                string stylesXaml = ReadEmbeddedResource("ZenizApp.Styles.xaml");
                var stylesDict = (ResourceDictionary)XamlReader.Parse(stylesXaml);
                app.Resources.MergedDictionaries.Add(stylesDict);

                // Load embedded MainWindow.xaml
                string windowXaml = ReadEmbeddedResource("ZenizApp.MainWindow.xaml");
                var window = (Window)XamlReader.Parse(windowXaml);

                // Attach controller
                var controller = new MainWindowController(window);
                app.MainWindow = window;
                app.Run(window);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Критическая ошибка запуска Optimizer (by zeniz):\n\n" + ex.ToString(),
                    "Optimizer (by zeniz) — Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private static string ReadEmbeddedResource(string resourceName)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("Embedded resource not found: " + resourceName);
                }
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }
    }
}
