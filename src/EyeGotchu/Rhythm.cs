namespace EyeGotchu;

// The rules, with no window in them: events in, state out.
public abstract record Event(DateTimeOffset At);
public record Started(DateTimeOffset At) : Event(At);
public record StartedOver(DateTimeOffset At) : Event(At);
public record BreakCalled(DateTimeOffset At) : Event(At);
public record BreakEnded(DateTimeOffset At, bool Full) : Event(At);
public record Paused(DateTimeOffset At) : Event(At);
public record Resumed(DateTimeOffset At) : Event(At);
public record RhythmChanged(DateTimeOffset At, int Minutes, int Seconds) : Event(At);
public record QuietHoursSet(DateTimeOffset At, TimeOnly From, TimeOnly Until) : Event(At);
public record QuietHoursTurnedOff(DateTimeOffset At) : Event(At);

/// <summary>From is quiet, Until isn't any more. Past midnight when From is the later one.</summary>
public record Quiet(TimeOnly From, TimeOnly Until)
{
    public bool At(DateTimeOffset now) => TimeOnly.FromDateTime(now.DateTime).IsBetween(From, Until);

    /// <summary>When it last stopped being quiet.</summary>
    public DateTimeOffset LastEnd(DateTimeOffset now)
    {
        var today = new DateTimeOffset(now.Date + Until.ToTimeSpan(), now.Offset);
        return today <= now ? today : today.AddDays(-1);
    }
}

public enum Phase { Working, Paused, Away }

public record Rhythm(Phase Phase, int Minutes, int Seconds, DateTimeOffset Until, TimeSpan Left, DateTimeOffset Since = default, TimeSpan Full = default, Quiet? Quiet = null)
{
    /// <summary>A break this overdue, or this long without a tick, means the computer slept.</summary>
    static readonly TimeSpan Late = TimeSpan.FromMinutes(1), Gap = TimeSpan.FromMinutes(5);

    public static Rhythm Project(IEnumerable<Event> history, double minuteSeconds = 60)
    {
        var s = new Rhythm(Phase.Paused, 20, 20, default, TimeSpan.FromSeconds(20 * minuteSeconds));
        TimeSpan Full() => TimeSpan.FromSeconds(s.Minutes * minuteSeconds);
        foreach (var e in history)
        {
            s = e switch
            {
                Started or StartedOver or BreakEnded => s with { Phase = Phase.Working, Until = e.At + Full(), Since = e.At },
                BreakCalled => s with { Phase = Phase.Away, Until = e.At.AddSeconds(s.Seconds) },
                Paused => s with { Phase = Phase.Paused, Left = s.Remaining(e.At) },
                Resumed => s with { Phase = Phase.Working, Until = e.At + s.Left, Since = e.At },
                RhythmChanged r => Changed(s with { Minutes = r.Minutes, Seconds = r.Seconds }, r.At),
                QuietHoursSet q => s with { Quiet = new(q.From, q.Until) },
                QuietHoursTurnedOff => s with { Quiet = null },
                _ => s,
            };
        }
        return s with { Full = Full() };

        Rhythm Changed(Rhythm next, DateTimeOffset at)
        {
            var full = TimeSpan.FromSeconds(next.Minutes * minuteSeconds);
            return next.Phase switch
            {
                Phase.Working => next with { Until = at + full, Since = at },
                Phase.Paused => next with { Left = full },
                _ => next,
            };
        }
    }

    public TimeSpan Remaining(DateTimeOffset now) =>
        Phase == Phase.Paused ? Left : Due(now) > now ? Due(now) - now : TimeSpan.Zero;

    /// <summary>A round that quiet hours interrupted starts again when they end.</summary>
    DateTimeOffset Due(DateTimeOffset now) =>
        Phase == Phase.Working && Quiet?.LastEnd(now) is { } end && end > Since ? end + Full : Until;

    /// <summary>A break you're already in goes on, and a pause stays a pause.</summary>
    public bool IsQuiet(DateTimeOffset now) => Phase == Phase.Working && Quiet?.At(now) == true;

    public static (Event? Event, string? Refusal) SetQuietHours(TimeOnly from, TimeOnly until, DateTimeOffset now) =>
        from == until ? (null, "Pick two different times.") : (new QuietHoursSet(now, from, until), null);

    /// <summary>What the passing of time causes, if anything.</summary>
    public Event? Tick(DateTimeOffset now, DateTimeOffset lastTick) => Phase switch
    {
        Phase.Away when now >= Until => new BreakEnded(now, true),
        Phase.Working when IsQuiet(now) => null,
        Phase.Working when now - lastTick > Gap || now - Due(now) > Late => new StartedOver(now),
        Phase.Working when now >= Due(now) => new BreakCalled(now),
        _ => null,
    };

    public static int BreaksOn(DateTime day, IEnumerable<Event> history) =>
        history.Count(e => e is BreakEnded { Full: true } && e.At.LocalDateTime.Date == day.Date);
}
