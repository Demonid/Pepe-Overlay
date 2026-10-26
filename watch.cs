using System;
using System.Diagnostics;
using System.IO;

public class Watcher {
    public static void Main() {
        var psi = new ProcessStartInfo("MoneyOverlay.exe");
        psi.RedirectStandardError = true;
        psi.RedirectStandardOutput = true;
        psi.UseShellExecute = false;
        var p = Process.Start(psi);
        p.WaitForExit();
        Console.WriteLine("Exit Code: " + p.ExitCode);
        Console.WriteLine("STDOUT: " + p.StandardOutput.ReadToEnd());
        Console.WriteLine("STDERR: " + p.StandardError.ReadToEnd());
    }
}
