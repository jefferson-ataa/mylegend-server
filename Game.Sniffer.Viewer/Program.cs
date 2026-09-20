namespace Game.Sniffer.Viewer;

internal static class Program
{
    // OpenFileDialog (and other OLE-backed dialogs) require the UI thread to run in a single-
    // threaded apartment - top-level statements cannot carry this attribute (there is no explicit
    // Main to attach it to), which is why an earlier top-level-statement version of this file
    // crashed the moment "Abrir .pcap..." opened the file picker.
    [STAThread]
    private static void Main()
    {
        // .NET's default for the WinForms message loop is to let exceptions propagate (crash) -
        // this switches it to route through ThreadException instead, so a bug shows a message box
        // rather than silently killing the process with no diagnostic.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowUnhandledException(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowUnhandledException(e.ExceptionObject as Exception);

        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }

    private static void ShowUnhandledException(Exception? exception)
    {
        MessageBox.Show(
            $"Unhandled error:\n\n{exception}",
            "Game.Sniffer.Viewer",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
