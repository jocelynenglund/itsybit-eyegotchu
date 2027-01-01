using EyeGotchu;
using Xunit;

/// <summary>The scenarios of "Look away · plan: Quiet hours" in Event Book.</summary>
public class QuietHoursTests
{
    static readonly TimeOnly Ten = new(22, 0), Seven = new(7, 0);
    static DateTimeOffset At(string time, int day = 28) => new(new DateTime(2026, 12, day) + TimeOnly.Parse(time).ToTimeSpan(), TimeSpan.FromHours(1));
    static Event Quiet(string at = "12:00") => new QuietHoursSet(At(at, 27), Ten, Seven);
    static Event? Tick(string now, params Event[] history) => Rhythm.Project(history).Tick(At(now), At(now).AddSeconds(-1));

    [Fact] public void Quiet_from_ten_to_seven() => Assert.Equal((new QuietHoursSet(At("12:00"), Ten, Seven), null), Rhythm.SetQuietHours(Ten, Seven, At("12:00")));
    [Fact] public void Quiet_hours_need_two_different_times() => Assert.Equal((null, "Pick two different times."), Rhythm.SetQuietHours(Ten, Ten, At("12:00")));

    [Fact] public void A_break_is_called_after_20_minutes() => Assert.Equal(new BreakCalled(At("21:20")), Tick("21:20", new Started(At("21:00"))));
    [Fact] public void No_break_in_quiet_hours() => Assert.Null(Tick("22:10", Quiet(), new Started(At("21:50"))));
    [Fact] public void No_break_after_midnight_either() => Assert.Null(Tick("00:30", Quiet(), new Started(At("00:10"))));
    [Fact] public void The_first_break_comes_20_minutes_after_they_end() => Assert.Equal(new BreakCalled(At("07:20")), Tick("07:20", Quiet(), new Started(At("06:50"))));
    [Fact] public void Not_before_those_20_minutes()
    {
        Assert.Null(Tick("07:10", Quiet(), new Started(At("06:50"))));
        Assert.Equal(TimeSpan.FromMinutes(10), Rhythm.Project([Quiet(), new Started(At("06:50"))]).Remaining(At("07:10")));
    }
    [Fact] public void Quiet_in_the_middle_of_the_day_works_too() =>
        Assert.Null(Tick("13:30", new QuietHoursSet(At("08:00"), new(13, 0), new(14, 0)), new Started(At("13:05"))));
    [Fact] public void Turned_off_breaks_come_again() =>
        Assert.Equal(new BreakCalled(At("22:40")), Tick("22:40", Quiet(), new QuietHoursTurnedOff(At("12:00", 27)), new Started(At("22:20"))));
    [Fact] public void A_break_you_are_in_when_they_start_ends_as_usual() =>
        Assert.Equal(new BreakEnded(At("22:01"), true), Tick("22:01", Quiet(), new Started(At("21:39")), new BreakCalled(At("21:59"))));
    [Fact] public void Quiet_hours_survive_a_restart()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try { new Storage(dir).Append(Quiet()); Assert.Equal([Quiet()], new Storage(dir).Load()); }
        finally { Directory.Delete(dir, true); }
    }
}
