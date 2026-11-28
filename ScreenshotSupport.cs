using System.Drawing.Imaging;

namespace YMH219.ChatApp;

internal static class ScreenshotSupport
{
    public static void Save(Form form, string path)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-2000, -2000);
        form.ShowInTaskbar = false;
        if (!form.Visible) form.Show();
        Application.DoEvents();
        form.PerformLayout();
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        image.Save(path, ImageFormat.Png);
        form.Hide();
        form.Close();
        Application.DoEvents();
    }
}
