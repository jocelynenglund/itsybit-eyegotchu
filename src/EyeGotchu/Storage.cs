using System.Text.Json;

namespace EyeGotchu;

public record Settings(bool Sound = true, int? X = null, int? Y = null, bool Tiny = false, string Theme = "Sea");

/// <summary>One line per event in the user's own app-data folder. Nothing leaves the computer.</summary>
public class Storage(string folder)
{
    static readonly Type[] Types = [typeof(Started), typeof(StartedOver), typeof(BreakCalled), typeof(BreakEnded),
        typeof(Paused), typeof(Resumed), typeof(RhythmChanged), typeof(QuietHoursSet), typeof(QuietHoursTurnedOff)];
    string EventsFile => Path.Combine(folder, "events.jsonl");
    string SettingsFile => Path.Combine(folder, "settings.json");

    /// <summary>The folder had another name before 0.6.0. It moves once, and never over something newer.</summary>
    public static void MoveIn(string old, string now)
    {
        try { if (Directory.Exists(old) && !Directory.Exists(now)) Directory.Move(old, now); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine(e.Message); }
    }

    string PictureFile => Path.Combine(folder, "picture.png");

    public byte[]? LoadPicture()
    {
        try { return File.Exists(PictureFile) ? File.ReadAllBytes(PictureFile) : null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public void SavePicture(byte[] png) => Quietly(() => File.WriteAllBytes(PictureFile, png));

    public List<Event> Load()
    {
        var events = new List<Event>();
        if (!File.Exists(EventsFile)) return events;
        foreach (var line in File.ReadLines(EventsFile))
        {
            var cut = line.IndexOf(' ');
            if (cut < 0 || Types.FirstOrDefault(t => t.Name == line[..cut]) is not { } type) continue;
            try { events.Add((Event)JsonSerializer.Deserialize(line[(cut + 1)..], type)!); }
            catch (JsonException) { /* half a line, from a power cut */ }
        }
        return events;
    }

    public void Append(Event e) => Quietly(() =>
        File.AppendAllText(EventsFile, $"{e.GetType().Name} {JsonSerializer.Serialize(e, e.GetType())}\n"));

    public Settings LoadSettings()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsFile)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    public void Save(Settings s) => Quietly(() => File.WriteAllText(SettingsFile, JsonSerializer.Serialize(s)));

    void Quietly(Action write)
    {
        try { Directory.CreateDirectory(folder); write(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine(e.Message); }
    }
}
