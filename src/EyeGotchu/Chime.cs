using System.Diagnostics;
using System.Runtime.InteropServices;

namespace EyeGotchu;

/// <summary>Soft bells, written as a WAV and handed to whatever player the system has.</summary>
public static class Chime
{
    public static readonly double[] Away = [523.25, 392], Back = [392, 523.25, 659.25];

    public static void Play(double[] notes) => Task.Run(() =>
    {
        try
        {
            var file = Path.Combine(Path.GetTempPath(), $"eyegotchu-{Environment.UserName}-{notes.Length}.wav");
            File.WriteAllBytes(file, Wav(notes));
            if (OperatingSystem.IsWindows()) { PlaySound(file, 0, 0x20000); return; }
            foreach (var player in OperatingSystem.IsMacOS() ? new[] { "/usr/bin/afplay" } : ["pw-play", "paplay", "aplay"])
                try
                {
                    using var p = Process.Start(new ProcessStartInfo(player, [file]) { RedirectStandardError = true });
                    p!.WaitForExit();
                    if (p.ExitCode == 0) return;
                }
                catch (System.ComponentModel.Win32Exception) { /* not installed, try the next */ }
        }
        catch (Exception e) { Console.Error.WriteLine($"No sound: {e.Message}"); }
    });

    public static byte[] Wav(double[] notes)
    {
        const int rate = 44100;
        var samples = new double[(int)(rate * (notes.Length * 0.28 + 1.6))];
        for (var n = 0; n < notes.Length; n++)
            for (int start = (int)(n * 0.28 * rate), i = 0; i < rate * 1.6 && start + i < samples.Length; i++)
            {
                var t = i / (double)rate;
                var envelope = Math.Min(1, t / 0.01) * Math.Exp(-4 * t) * Math.Min(1, (1.6 - t) / 0.05);
                samples[start + i] += envelope * (0.25 * Math.Sin(Math.Tau * notes[n] * t) + 0.05 * Math.Sin(Math.Tau * notes[n] * 2.76 * t));
            }
        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        w.Write("RIFF"u8); w.Write(36 + samples.Length * 2); w.Write("WAVEfmt "u8);
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(samples.Length * 2);
        foreach (var s in samples) w.Write((short)(Math.Clamp(s, -1, 1) * short.MaxValue));
        w.Flush();
        return stream.ToArray();
    }

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW", CharSet = CharSet.Unicode)]
    static extern bool PlaySound(string file, nint module, uint flags);
}
