using System.Diagnostics;

namespace EyeGotchu;

/// <summary>Is anyone there? Linux and macOS keep note of a locked screen; on Windows we say it isn't locked.</summary>
public static class Desk
{
    public static Task<bool> Locked() => Task.Run(Ask);

    static bool Ask()
    {
        if (OperatingSystem.IsMacOS()) return LockedMac(Says("/usr/sbin/ioreg", "-n", "Root", "-d1"));
        return OperatingSystem.IsLinux() && Says("loginctl", "show-session", "auto", "-p", "LockedHint", "--value").Trim() == "yes";
    }

    /// <summary>The Mac's list of who is logged in has this line only while the screen is locked.</summary>
    public static bool LockedMac(string registry) => registry.Replace(" ", "").Contains("\"CGSSessionScreenIsLocked\"=Yes");

    static string Says(string program, params string[] arguments)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(program, arguments)
                { RedirectStandardOutput = true, RedirectStandardError = true })!;
            // Read first: a long answer would otherwise fill the pipe, and the program would never finish.
            var answer = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(1000)) { p.Kill(); return ""; }
            return answer.Result;
        }
        catch (System.ComponentModel.Win32Exception) { return ""; /* it isn't here */ }
    }
}
