using System.IO;

namespace HaokanStickyNotes;

public static class StartupLog
{
    public static void Write(string message, Exception? exception = null)
    {
        try
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "Logs");
            Directory.CreateDirectory(directory);
            var text = $"[{DateTime.Now:O}] {message}";
            if (exception is not null)
            {
                text += Environment.NewLine + exception;
            }

            File.AppendAllText(Path.Combine(directory, "startup.log"), text + Environment.NewLine);
        }
        catch
        {
            // Diagnostics must never block startup.
        }
    }
}
