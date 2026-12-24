using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
namespace Drywall;

public partial class App : Application
{
    FileStream? exclusive;
    public static Stream SampleStream() => typeof(App).Assembly.GetManifestResourceStream("Practice.pdf")!;
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-CA");
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        // The wheel over a closed list, of boards for example, scrolls what is around it. Windows would change the choice without a word when that list was the last thing used.
        EventManager.RegisterClassHandler(typeof(ComboBox), UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler((s, wheel) =>
        {
            if (s is not ComboBox { IsDropDownOpen: false } box || VisualTreeHelper.GetParent(box) is not UIElement above) return;
            wheel.Handled = true;
            above.RaiseEvent(new MouseWheelEventArgs(wheel.MouseDevice, wheel.Timestamp, wheel.Delta) { RoutedEvent = UIElement.MouseWheelEvent });
        }));
        bool test = e.Args.Contains("--smoke") || e.Args.Contains("--ocr-measure");
        string home = test ? Path.Combine(Path.GetTempPath(), "Drywall-test-" + Guid.NewGuid()) :
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DrywallEstimatorPro");
        string path = Path.Combine(home, "projects.db");
        try
        {
            Directory.CreateDirectory(home);
            exclusive = new FileStream(Path.Combine(home, "session.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            Store db; string[] notes;
            try { db = new Store(path); notes = db.UpgradeNotes; }
            catch (Exception ex) when (!test)
            {
                if (MessageBox.Show(ex.Message + "\nRestore a verified backup? A copy of the old database will be kept.", "Project storage", MessageBoxButton.YesNo) != MessageBoxResult.Yes) { Shutdown(1); return; }
                var pick = new OpenFileDialog { Filter = "Project backup|*.depbackup" };
                if (pick.ShowDialog() != true) { Shutdown(1); return; }
                Store.Restore(pick.FileName, path, out notes); db = new Store(path);
            }
            if (notes.Length > 0)
                MessageBox.Show(string.Join("\n\n", notes) + (db.UpgradeCopy == null ? "" : "\n\nAn untouched copy of the file is kept. The test build can still restore it:\n" + db.UpgradeCopy), "Project storage");
            var main = new Main(db); MainWindow = main;
            if (test)
            {
                main.Testing = true;
                if (e.Args.Contains("--ocr-measure")) await main.OcrValidation();
                else { main.Show(); await main.Smoke(home); }
                main.Close(); exclusive.Dispose();
                Directory.Delete(home, true); Shutdown(0); return;
            }
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            main.Show();
        }
        catch (Exception ex)
        {
            if (test) File.WriteAllText(Path.Combine(Path.GetTempPath(), "DrywallEstimatorPro-smoke.log"), ex.ToString());
            else MessageBox.Show("Could not start. Close any other copy and check local storage.\n" + ex.Message, "Drywall Estimator Pro");
            Shutdown(1);
        }
    }
    protected override void OnExit(ExitEventArgs e) { exclusive?.Dispose(); base.OnExit(e); }
}
