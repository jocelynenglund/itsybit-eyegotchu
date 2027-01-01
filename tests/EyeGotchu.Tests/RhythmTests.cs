using EyeGotchu;
using Xunit;

public class RhythmTests
{
    static readonly DateTimeOffset T = new(new DateTime(2026, 12, 28, 9, 0, 0, DateTimeKind.Local));
    static DateTimeOffset Min(double m) => T.AddMinutes(m);
    static Event? TickAt(DateTimeOffset now, params Event[] history) => Rhythm.Project(history).Tick(now, now);

    [Fact] public void Nothing_happens_before_20_minutes() => Assert.Null(TickAt(Min(19.9), new Started(T)));
    [Fact] public void At_20_minutes_a_break_is_called() => Assert.Equal(new BreakCalled(Min(20)), TickAt(Min(20), new Started(T)));
    [Fact] public void The_break_lasts_20_seconds()
    {
        Assert.Null(TickAt(Min(20).AddSeconds(19), new Started(T), new BreakCalled(Min(20))));
        Assert.Equal(new BreakEnded(Min(20).AddSeconds(20), true), TickAt(Min(20).AddSeconds(20), new Started(T), new BreakCalled(Min(20))));
    }
    [Fact] public void After_a_break_the_next_20_minutes_begin() =>
        Assert.Equal(Min(41), Rhythm.Project([new Started(T), new BreakCalled(Min(20)), new BreakEnded(Min(21), true)]).Until);
    [Fact] public void A_pause_keeps_the_time_that_was_left()
    {
        Assert.Null(TickAt(Min(90), new Started(T), new Paused(Min(5))));
        Assert.Equal(Min(75), Rhythm.Project([new Started(T), new Paused(Min(5)), new Resumed(Min(60))]).Until);
    }
    [Fact] public void Waking_the_computer_starts_over_instead_of_nagging()
    {
        Assert.IsType<StartedOver>(TickAt(Min(60), new Started(T)));
        Assert.IsType<StartedOver>(Rhythm.Project([new Started(T)]).Tick(Min(15), Min(2)));
    }
    [Fact] public void Changing_the_rhythm_starts_a_fresh_countdown()
    {
        var r = Rhythm.Project([new Started(T), new RhythmChanged(Min(5), 30, 40)]);
        Assert.Equal((Min(35), 40), (r.Until, r.Seconds));
    }
    [Fact] public void Only_full_breaks_from_today_count() => Assert.Equal(1, Rhythm.BreaksOn(T.LocalDateTime,
        [new BreakEnded(T.AddDays(-1), true), new BreakEnded(T, true), new BreakEnded(Min(1), false)]));
    [Fact] public void Events_survive_a_restart_and_a_half_written_line()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Event[] all = [new Started(T), new RhythmChanged(Min(1), 30, 40), new BreakEnded(Min(2), true)];
            foreach (var e in all) new Storage(dir).Append(e);
            File.AppendAllText(Path.Combine(dir, "events.jsonl"), "Paused {\"At\":");
            Assert.Equal(all, new Storage(dir).Load());
        }
        finally { Directory.Delete(dir, true); }
    }
}
