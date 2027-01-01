using EyeGotchu;
using Xunit;

public class MoveInTests
{
    [Fact]
    public void Settings_from_when_it_was_called_Look_away_come_along_once()
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var (old, now) = (Path.Combine(root, "LookAway"), Path.Combine(root, "EyeGotchu"));
            Storage.MoveIn(old, now); Assert.False(Directory.Exists(now));       // nothing to bring
            new Storage(old).Save(new Settings(Theme: "Mountains"));
            new Storage(old).Append(new Started(DateTimeOffset.UnixEpoch));
            Storage.MoveIn(old, now);
            Assert.Equal("Mountains", new Storage(now).LoadSettings().Theme);
            Assert.Single(new Storage(now).Load());
            new Storage(old).Save(new Settings(Theme: "Plain"));
            Storage.MoveIn(old, now);
            Assert.Equal("Mountains", new Storage(now).LoadSettings().Theme);    // what's newer stays
        }
        finally { Directory.Delete(root, true); }
    }
}
