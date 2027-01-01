using System.Runtime.Versioning;
using Microsoft.Win32;

namespace EyeGotchu;

/// <summary>"Start when I log in", the way each system does it.</summary>
public static class Autostart
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static string Exe => Environment.ProcessPath!;
    static string FilePath => OperatingSystem.IsMacOS()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/LaunchAgents/se.itsybit.eyegotchu.plist")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "autostart/eyegotchu.desktop");

    public static bool IsOn => OperatingSystem.IsWindows() ? InRegistry() : File.Exists(FilePath);

    public static void Set(bool on)
    {
        if (OperatingSystem.IsWindows()) { SetRegistry(on); return; }
        if (!on) { File.Delete(FilePath); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, OperatingSystem.IsMacOS() ? LaunchAgent(Exe) : $"[Desktop Entry]\nType=Application\nName=Eye Gotchu\nExec=\"{Exe}\"\n");
    }

    /// <summary>What a Mac reads at login.</summary>
    public static string LaunchAgent(string exe) => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0"><dict>
          <key>Label</key><string>se.itsybit.eyegotchu</string>
          <key>ProgramArguments</key><array><string>{System.Security.SecurityElement.Escape(exe)}</string></array>
          <key>RunAtLoad</key><true/>
        </dict></plist>
        """;

    /// <summary>On Windows nothing is installed, so the app itself carries "start when I log in" over from its old name. On Linux install.sh does.</summary>
    public static void MoveIn()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (key.GetValue("LookAway") is null) return;
        key.SetValue("EyeGotchu", $"\"{Exe}\"");
        key.DeleteValue("LookAway", false);
    }

    [SupportedOSPlatform("windows")]
    static bool InRegistry() { using var key = Registry.CurrentUser.OpenSubKey(RunKey); return key?.GetValue("EyeGotchu") is not null; }

    [SupportedOSPlatform("windows")]
    static void SetRegistry(bool on)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on) key.SetValue("EyeGotchu", $"\"{Exe}\""); else key.DeleteValue("EyeGotchu", false);
    }
}
