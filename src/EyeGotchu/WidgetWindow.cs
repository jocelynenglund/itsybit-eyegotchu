using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace EyeGotchu;

public class WidgetWindow : Window
{
    const double Dot = 44, Small = 150, Large = 420;
    readonly Porthole porthole = new();
    readonly Storage storage;
    readonly TimeProvider clock;
    readonly double minuteSeconds;
    readonly Func<Task<bool>> locked;
    readonly List<Event> events;
    readonly DispatcherTimer timer;
    Settings settings;
    Rhythm rhythm;
    DateTimeOffset lastTick;
    readonly Timer heartbeat;
    Task<bool>? asking;         // is the screen locked?
    DateTimeOffset askedAt;
    bool nobody;                // what the last answer was
    PixelPoint home;      // where it rests between breaks
    bool placed;
    DateTimeOffset sorryUntil;
    PointerPressedEventArgs? press;
    Point pressedAt;

    public WidgetWindow(Storage storage, TimeProvider clock, double minuteSeconds = 60, Func<Task<bool>>? locked = null)
    {
        (this.storage, this.clock, this.minuteSeconds, this.locked) = (storage, clock, minuteSeconds, locked ?? Desk.Locked);
        settings = storage.LoadSettings();
        events = storage.Load();
        rhythm = Rhythm.Project(events, minuteSeconds);
        lastTick = Now;

        Title = "Eye Gotchu";
        Width = Height = Rest;
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Cursor = new Cursor(StandardCursorType.Hand);
        Content = porthole;
        ContextMenu = new ContextMenu();
        ContextMenu.Opening += (_, _) => FillMenu();
        FillMenu();

        if (storage.LoadPicture() is { } png) TryShow(png);
        Record(new Started(Now));
        timer = new DispatcherTimer(TimeSpan.FromMilliseconds(minuteSeconds < 60 ? 250 : 500), DispatcherPriority.Normal, (_, _) => Tick());
        // A second way to tick. In 0.4.0 the window's own timer stopped one night, and we never found out why.
        heartbeat = new Timer(_ => Dispatcher.UIThread.Post(() => { if (IsVisible) Tick(); }));
        Opened += (_, _) => { Place(); timer.Start(); var every = Quick ? 250 : 2000; heartbeat.Change(every, every); };
        Closed += (_, _) => { timer.Stop(); heartbeat.Dispose(); };
    }

    bool Quick => minuteSeconds < 60;
    /// <summary>For the test that shows the heartbeat is enough.</summary>
    public void StopWindowTimer() => timer.Stop();

    double Rest => settings.Tiny ? Dot : Small;
    DateTimeOffset Now => clock.GetLocalNow();
    public PortholeView Showing => porthole.View;

    public void Tick()
    {
        var now = Now;
        var e = rhythm.Tick(now, lastTick);
        // Nobody to remind: stand still as if the computer slept, so coming back starts a fresh round.
        if (e is not null && rhythm.Phase == Phase.Working && NobodyThere(now)) { Draw(); return; }
        lastTick = now;
        RememberPlace();
        if (e is not null) Record(e); else Draw();
    }

    /// <summary>Asked only when a break is due, and then every five seconds. The window never waits for the answer.</summary>
    bool NobodyThere(DateTimeOffset now)
    {
        if (asking is null)
        {
            if (nobody && now - askedAt < TimeSpan.FromSeconds(Quick ? .2 : 5)) return true;
            (asking, askedAt) = (locked(), now);
        }
        if (!asking.IsCompleted && now - askedAt < TimeSpan.FromSeconds(10)) return true;
        nobody = asking.IsCompletedSuccessfully && asking.Result;
        asking = null;
        return nobody;
    }

    void Record(Event e)
    {
        var before = rhythm.Phase;
        events.Add(e);
        storage.Append(e);
        rhythm = Rhythm.Project(events, minuteSeconds);
        if (e is BreakCalled) Sound(Chime.Away);
        if (e is BreakEnded { Full: true }) Sound(Chime.Back);
        if (before != Phase.Away && rhythm.Phase == Phase.Away) Grow();
        if (before == Phase.Away && rhythm.Phase != Phase.Away) Shrink();
        Draw();
    }

    void Sound(double[] notes) { if (settings.Sound) Chime.Play(notes); }

    void Draw()
    {
        var left = rhythm.Remaining(Now);
        var minutes = left.TotalSeconds / minuteSeconds;
        PortholeView view = rhythm.Phase switch
        {
            Phase.Away => new(1, $"{Math.Ceiling(left.TotalSeconds)}", "Look far away", true),
            Phase.Working when rhythm.IsQuiet(Now) => new(1, "quiet", $"until {rhythm.Quiet!.Until:HH:mm}", false),
            Phase.Paused => new(1 - minutes / rhythm.Minutes, $"{Math.Ceiling(minutes)}", "paused", false),
            _ => new(Math.Round(1 - minutes / rhythm.Minutes, 2), $"{Math.Ceiling(minutes)}", "min", false),
        };
        if (Now < sorryUntil) view = view with { Small = "can't read it" };
        porthole.View = view with { Theme = settings.Theme, Dot = settings.Tiny && !view.Away };
        ToolTip.SetTip(porthole, porthole.View.Dot ? view.Big == "quiet" ? $"quiet {view.Small}" : $"{view.Big} {(view.Small == "paused" ? "min left, paused" : "min")}" : null);
        Fade();
    }

    // ---- Where it sits: small in its corner, large around the same spot during a break
    void Place()
    {
        if (settings is { X: { } x, Y: { } y } && Screens.All.Any(s => s.WorkingArea.Contains(new PixelPoint(x + 20, y + 20))))
            Position = new(x, y);
        else if (Screens.Primary is { } s)
            Position = s.WorkingArea.BottomRight - Pixels(Rest + 24, s.Scaling);
        home = Position;
        placed = true;
    }

    static PixelPoint Pixels(double size, double scaling) => new((int)(size * scaling), (int)(size * scaling));

    void Grow()
    {
        if (placed) home = Position;
        if ((Screens.ScreenFromPoint(home) ?? Screens.Primary) is not { } s) return;
        var (area, size, shift) = (s.WorkingArea, Pixels(Large, s.Scaling), Pixels((Large - Rest) / 2, s.Scaling));
        Resize(Large, new(Math.Clamp(home.X - shift.X, area.X, Math.Max(area.X, area.Right - size.X)),
            Math.Clamp(home.Y - shift.Y, area.Y, Math.Max(area.Y, area.Bottom - size.Y))));
    }

    void Shrink() => Resize(Rest, home);

    void Resize(double size, PixelPoint to)
    {
        Width = Height = size;
        Position = to;
        // Some window managers drop a move that arrives together with a resize, so ask again.
        foreach (var ms in new[] { 30, 150 })
            DispatcherTimer.RunOnce(() => { if (Width == size && Position != to && press is null) Position = to; }, TimeSpan.FromMilliseconds(ms));
    }

    /// <summary>Double-click: between the porthole and a small dot, around the same middle.</summary>
    public void ToggleTiny()
    {
        var before = Rest;
        settings = settings with { Tiny = !settings.Tiny };
        home = Position + Pixels((before - Rest) / 2, DesktopScaling);
        Shrink();
        SaveSettings();
        Draw();
    }

    // Saved as it moves, because logging out doesn't always say goodbye.
    void RememberPlace()
    {
        if (!placed || rhythm.Phase == Phase.Away || Position == home && settings.X == home.X && settings.Y == home.Y) return;
        home = Position;
        SaveSettings();
    }

    void SaveSettings() => storage.Save(settings = placed ? settings with { X = home.X, Y = home.Y } : settings);

    void Fade() => porthole.Opacity = porthole.View.Dot && !IsPointerOver ? 0.75 : 1;
    protected override void OnPointerEntered(PointerEventArgs e) { base.OnPointerEntered(e); Fade(); }
    protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); Fade(); }

    // ---- What you can do: drag it, double-click for tiny, right-click for the rest
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (e.ClickCount == 2) { press = null; if (rhythm.Phase == Phase.Away) PauseOrGo(); else ToggleTiny(); return; }
        (press, pressedAt) = (e, e.GetPosition(this));
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (press is null || Point.Distance(pressedAt, e.GetPosition(this)) < 4) return;
        var start = press;
        press = null;
        BeginMoveDrag(start);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); press = null; }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        RememberPlace();
        base.OnClosing(e);
    }

    public void PauseOrGo() => Record(rhythm.Phase switch
    {
        Phase.Working => new Paused(Now),
        Phase.Paused => new Resumed(Now),
        _ => new BreakEnded(Now, false),
    });

    public void Use(string theme) { settings = settings with { Theme = theme }; SaveSettings(); Draw(); }

    async Task ChoosePicture()
    {
        var picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a picture",
            FileTypeFilter = [new FilePickerFileType("Pictures") { Patterns = ["*.jpg", "*.jpeg", "*.png", "*.webp", "*.gif", "*.bmp", "*.JPG", "*.JPEG", "*.PNG"] }],
        });
        if (picked.Count == 0) return;
        try { await using var file = await picked[0].OpenReadAsync(); UsePicture(file); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Sorry(); }
    }

    /// <summary>Keeps its own copy, so the original can move or go.</summary>
    public void UsePicture(Stream file)
    {
        if (Picture.Square(file) is not { } png || !TryShow(png)) { Sorry(); return; }
        storage.SavePicture(png);
        Use(Porthole.Mine);
    }

    void Sorry() { sorryUntil = Now.AddSeconds(4); Draw(); }

    bool TryShow(byte[] png)
    {
        try { porthole.Picture = new Bitmap(new MemoryStream(png)); return true; }
        catch (Exception) { return false; }   // a damaged copy: the Sea theme shows instead
    }

    public void FillMenu()
    {
        var n = Rhythm.BreaksOn(Now.LocalDateTime, events);
        var items = ContextMenu!.Items;
        items.Clear();
        items.Add(new MenuItem { Header = n == 1 ? "1 break today" : $"{n} breaks today", IsEnabled = false });
        items.Add(Item(rhythm.Phase switch { Phase.Working => "Pause", Phase.Paused => "Resume", _ => "Skip this break" }, PauseOrGo));
        if (rhythm.Phase != Phase.Away) items.Add(Item("Look away now", () => Record(new BreakCalled(Now))));
        items.Add(new Separator());
        items.Add(Choices("Every", "minutes", [10, 15, 20, 30, 45, 60], rhythm.Minutes, m => new RhythmChanged(Now, m, rhythm.Seconds)));
        items.Add(Choices("For", "seconds", [20, 30, 40, 60], rhythm.Seconds, s => new RhythmChanged(Now, rhythm.Minutes, s)));
        items.Add(QuietChoices());
        items.Add(Item("Sound", () => { settings = settings with { Sound = !settings.Sound }; SaveSettings(); }, settings.Sound));
        if (rhythm.Phase != Phase.Away) items.Add(Item("Tiny", ToggleTiny, settings.Tiny));
        var themes = new MenuItem { Header = "Theme" };
        foreach (var name in Porthole.Themes) themes.Items.Add(Item(name, () => Use(name), name == settings.Theme));
        if (porthole.Picture is not null) themes.Items.Add(Item(Porthole.Mine, () => Use(Porthole.Mine), settings.Theme == Porthole.Mine));
        themes.Items.Add(new Separator());
        themes.Items.Add(Item(porthole.Picture is null ? "Add my picture…" : "Change my picture…", () => _ = ChoosePicture()));
        items.Add(themes);
        items.Add(Item("Start when I log in", () => Autostart.Set(!Autostart.IsOn), Autostart.IsOn));
        items.Add(new Separator());
        items.Add(Item("Quit", Close));
    }

    MenuItem Choices(string verb, string unit, int[] options, int current, Func<int, Event> change)
    {
        var menu = new MenuItem { Header = $"{verb} {current} {unit}" };
        foreach (var o in options) menu.Items.Add(Item($"{o} {unit}", () => Record(change(o)), o == current));
        return menu;
    }

    static readonly Quiet Usual = new(new(22, 0), new(7, 0));

    /// <summary>Off, or from one whole hour until another. The hours you had are remembered while it's off.</summary>
    MenuItem QuietChoices()
    {
        var on = rhythm.Quiet;
        var last = on ?? events.OfType<QuietHoursSet>().Select(q => new Quiet(q.From, q.Until)).LastOrDefault() ?? Usual;
        void Set(TimeOnly from, TimeOnly until) { if (Rhythm.SetQuietHours(from, until, Now).Event is { } e) Record(e); }
        MenuItem Hours(string name, TimeOnly current, TimeOnly other, Action<TimeOnly> set)
        {
            var menu = new MenuItem { Header = $"{name} {current:HH:mm}" };
            for (var h = 0; h < 24; h++)
                if (new TimeOnly(h, 0) is var time && time != other) menu.Items.Add(Item($"{time:HH:mm}", () => set(time), time == current));
            return menu;
        }
        var choices = new MenuItem { Header = on is null ? "Quiet hours" : $"Quiet {on.From:HH:mm} to {on.Until:HH:mm}" };
        choices.Items.Add(Item("No breaks in quiet hours", () => { if (on is null) Set(last.From, last.Until); else Record(new QuietHoursTurnedOff(Now)); }, on is not null));
        choices.Items.Add(Hours("From", last.From, last.Until, t => Set(t, last.Until)));
        choices.Items.Add(Hours("Until", last.Until, last.From, t => Set(last.From, t)));
        return choices;
    }

    static MenuItem Item(string header, Action act, bool ticked = false)
    {
        var item = new MenuItem { Header = header, Icon = ticked ? new TextBlock { Text = "✓" } : null };
        item.Click += (_, _) => act();
        return item;
    }
}
