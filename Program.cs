namespace YMH219.ChatApp;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Length == 2 && args[0] == "--capture-readme")
        {
            string directory = Path.GetFullPath(args[1]);
            Directory.CreateDirectory(directory);
            using var disconnected = new MainForm();
            ScreenshotSupport.Save(disconnected, Path.Combine(directory, "01-baglanti.png"));
            using var chat = new MainForm();
            chat.ShowInTaskbar = false;
            chat.StartPosition = FormStartPosition.Manual;
            chat.Location = new Point(-2000, -2000);
            chat.Show();
            Application.DoEvents();
            chat.PrepareDemoScreenshot();
            ScreenshotSupport.Save(chat, Path.Combine(directory, "02-sohbet.png"));
            return;
        }
        Application.Run(new MainForm());
    }
}
