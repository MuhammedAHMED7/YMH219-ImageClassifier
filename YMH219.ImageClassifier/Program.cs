namespace YMH219.ImageClassifier;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, eventArgs) =>
            MessageBox.Show(
                $"Beklenmeyen bir arayüz hatası oluştu.\n\n{eventArgs.Exception.Message}",
                "Surface Lab",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }    
}
