// Small Windows entry point for the self-contained download.
// The embedded data is exactly the portable ZIP published alongside this EXE.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;

internal static class Player
{
    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            string cache = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "Vroom", "Players");
            Directory.CreateDirectory(cache);
            string folder;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Vroom.Windows.zip"))
            using (var sha = SHA256.Create())
            {
                string id = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
                folder = Path.Combine(cache, id);
                if (!Directory.Exists(folder))
                {
                    string stage = Path.Combine(cache, Guid.NewGuid().ToString("N"));
                    stream.Position = 0;
                    using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
                        zip.ExtractToDirectory(stage);
                    // Concurrent first launches can both unpack. Publish one complete copy.
                    try { Directory.Move(stage, folder); }
                    catch (IOException)
                    {
                        if (!Directory.Exists(folder)) throw;
                        Directory.Delete(stage, true);
                    }
                }
            }
            string game = Path.Combine(folder, "Vroom");
            var start = new ProcessStartInfo(Path.Combine(game, "Vroom.exe"));
            start.WorkingDirectory = game;
            start.UseShellExecute = false;
            // Use the same integration suite as the native Unity build when packaging.
            if (args.Length == 2 && args[0] == "-vroomTest")
            {
                start.WindowStyle = ProcessWindowStyle.Hidden;
                string output = Path.GetFullPath(args[1]);
                Directory.CreateDirectory(output);
                start.Arguments = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile \"" +
                    Path.Combine(output, "player.log") + "\" -vroomTest \"" + output.TrimEnd('\\') + "\"";
            }
            using (var player = Process.Start(start))
            {
                player.WaitForExit();
                return player.ExitCode;
            }
        }
        catch (Exception error)
        {
            MessageBox.Show("Vroom could not start.\n\n" + error.Message +
                "\n\nYou can also extract Vroom-Windows.zip and run Vroom.exe from the Vroom folder.",
                "Vroom", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
