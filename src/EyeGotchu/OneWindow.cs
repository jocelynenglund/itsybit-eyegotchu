namespace EyeGotchu;

/// <summary>The mark that says Eye Gotchu is open: a file in its own folder that is held for as long as it runs.
/// A named Mutex won't do: on Linux it is kept per login session, so one opened from the app menu and one from a terminal don't see each other.</summary>
public static class OneWindow
{
    /// <summary>Hold on to what you get until you close. Null: another one is open already.</summary>
    public static IDisposable? Open(string folder)
    {
        Directory.CreateDirectory(folder);
        // A few tries, because asking IsOpen holds the file for a moment too.
        for (var tries = 0; tries < 5; tries++)
        {
            if (Hold(folder) is { } held) return held;
            Thread.Sleep(50);
        }
        return null;
    }

    public static bool IsOpen(string folder)
    {
        if (!Directory.Exists(folder)) return false;
        using var held = Hold(folder);
        return held is null;
    }

    static FileStream? Hold(string folder)
    {
        try { return new FileStream(Path.Combine(folder, "open.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException) { return null; }
    }
}
