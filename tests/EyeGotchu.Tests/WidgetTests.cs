using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using EyeGotchu;
using Xunit;

public class WidgetTests
{
    class Clock : TimeProvider
    {
        public DateTimeOffset At = new(2026, 12, 28, 9, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => At;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    public class TestApp : App
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApp>().UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }

    [Fact]
    public async Task No_break_is_called_while_the_screen_is_locked()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        new Storage(dir).Save(new Settings(Sound: false));
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        try
        {
            await session.Dispatch(() =>
            {
                var (clock, locked, asked) = (new Clock(), false, 0);
                var w = new WidgetWindow(new Storage(dir), clock, locked: () => { asked++; return Task.FromResult(locked); });
                w.Show();
                void Advance(double seconds) { for (var s = 0.0; s < seconds; s++) { clock.At = clock.At.AddSeconds(1); w.Tick(); } }

                Advance(10 * 60);
                locked = true;
                Assert.Equal(0, asked);                                  // no break due, no need to ask
                Advance(9 * 60 * 60);
                Assert.False(w.Showing.Away);
                Assert.Single(new Storage(dir).Load());                  // nothing happened all night
                locked = false;
                Advance(6);
                Assert.Equal((false, "20"), (w.Showing.Away, w.Showing.Big)); // a fresh round
                Advance(20 * 60); Assert.True(w.Showing.Away);
                Advance(20); Assert.False(w.Showing.Away);

                // Locked for a moment just as the break is due: it comes when you're back.
                Advance(19 * 60 + 50); locked = true; Advance(20); Assert.False(w.Showing.Away);
                locked = false; Advance(6); Assert.True(w.Showing.Away);
                w.Close();
            }, CancellationToken.None);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Quiet_hours_are_set_in_the_menu_and_shown_on_the_porthole()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        new Storage(dir).Save(new Settings(Sound: false));
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        try
        {
            await session.Dispatch(() =>
            {
                var clock = new Clock { At = new(2026, 12, 28, 21, 50, 0, TimeSpan.Zero) };
                var w = new WidgetWindow(new Storage(dir), clock, locked: () => Task.FromResult(false));
                w.Show();
                void Advance(double minutes) { for (var s = 0.0; s < minutes * 60; s += 10) { clock.At = clock.At.AddSeconds(10); w.Tick(); } }
                void Shot(string name) { if (Environment.GetEnvironmentVariable("SHOTS") is { } to) { Directory.CreateDirectory(to); w.CaptureRenderedFrame()!.Save(Path.Combine(to, name + ".png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions()); } }
                void Choose(params string[] path)
                {
                    w.FillMenu();
                    var items = w.ContextMenu!.Items;
                    MenuItem? item = null;
                    foreach (var part in path) { item = items.OfType<MenuItem>().First(i => (i.Header as string)!.StartsWith(part)); items = item.Items; }
                    item!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
                }
                Choose("Quiet hours", "No breaks");                      // 22:00 to 07:00 unless you say otherwise
                Advance(5); Assert.Equal(("15", "min"), (w.Showing.Big, w.Showing.Small));
                Advance(10); Assert.Equal(("quiet", "until 07:00", false), (w.Showing.Big, w.Showing.Small, w.Showing.Away)); Shot("quiet");
                w.Use("Plain"); Shot("quiet-plain"); w.Use("Sea");
                Choose("Quiet 22:00 to 07:00", "Until", "06:00"); Assert.Equal("until 06:00", w.Showing.Small);
                Advance(8 * 60 - 5); Assert.Equal("20", w.Showing.Big); // 06:00: a fresh round
                Assert.DoesNotContain(new Storage(dir).Load(), e => e is BreakCalled);
                Advance(20); Assert.True(w.Showing.Away);
                Advance(1); clock.At = clock.At.Date.AddHours(23) is var night ? new(night, TimeSpan.Zero) : default; w.Tick(); Assert.Equal("quiet", w.Showing.Big);
                Choose("Quiet 22:00 to 06:00", "No breaks"); w.Tick(); Assert.Equal("20", w.Showing.Big);
                Choose("Quiet hours", "No breaks"); Assert.Equal("until 06:00", w.Showing.Small); // it remembers your hours
                w.Close();
            }, CancellationToken.None);
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>With the real clock and the real timer: 0.4.0 stopped ticking after a night behind a locked screen, and the tests that call Tick themselves couldn't see it.</summary>
    [Fact]
    public async Task It_keeps_ticking_by_itself_behind_a_locked_screen()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        new Storage(dir).Save(new Settings(Sound: false));
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        try
        {
            await session.Dispatch(async () =>
            {
                var (locked, asked) = (true, 0);
                // A slow answer, as from a busy computer: it may not hold up the window.
                var w = new WidgetWindow(new Storage(dir), TimeProvider.System, 0.02, async () => { asked++; await Task.Delay(100); return locked; });
                w.Show();
                async Task Until(Func<bool> done, string what) { for (var i = 0; i < 300 && !done(); i++) await Task.Delay(10); Assert.True(done(), what); }
                await Until(() => asked >= 4, "it goes on asking");
                Assert.False(w.Showing.Away);
                Assert.Equal("0", w.Showing.Big);
                w.StopWindowTimer();                       // what seems to have happened that night
                var before = asked;
                await Until(() => asked >= before + 3, "it goes on without the window's own timer");
                locked = false;
                await Until(() => w.Showing.Away, "the break comes when you're back");
                w.Close();
                return true;
            }, CancellationToken.None);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task A_lock_question_that_never_gets_an_answer_doesnt_stop_the_breaks()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        new Storage(dir).Save(new Settings(Sound: false));
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        try
        {
            await session.Dispatch(() =>
            {
                var clock = new Clock();
                var w = new WidgetWindow(new Storage(dir), clock, locked: () => new TaskCompletionSource<bool>().Task);
                w.Show();
                for (var s = 0; s < 20 * 60 + 15; s++) { clock.At = clock.At.AddSeconds(1); w.Tick(); }
                Assert.True(w.Showing.Away);
                w.Close();
            }, CancellationToken.None);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task The_widget_counts_down_grows_for_the_break_and_shrinks_back()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        new Storage(dir).Save(new Settings(Sound: false));
        using var session = HeadlessUnitTestSession.StartNew(typeof(TestApp));
        try
        {
            await session.Dispatch(() =>
            {
                var clock = new Clock();
                var w = new WidgetWindow(new Storage(dir), clock, locked: () => Task.FromResult(false));
                w.Show();
                void Advance(double seconds) { for (var s = 0.0; s < seconds; s += 10) { clock.At = clock.At.AddSeconds(Math.Min(10, seconds - s)); w.Tick(); } }
                void Shot(string name)
                {
                    if (Environment.GetEnvironmentVariable("SHOTS") is not { } to) return;
                    Directory.CreateDirectory(to);
                    w.CaptureRenderedFrame()!.Save(Path.Combine(to, name + ".png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                }
                int Brightness(int x, int y)
                {
                    using var png = new MemoryStream();
                    w.CaptureRenderedFrame()!.Save(png, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                    using var pixels = SkiaSharp.SKBitmap.Decode(png.ToArray());
                    var p = pixels.GetPixel(x, y);
                    return (p.Red + p.Green + p.Blue) / 3;
                }
                Assert.Equal(("20", "min", 150d), (w.Showing.Big, w.Showing.Small, w.Width)); Shot("1-start");
                Advance(13 * 60); Assert.Equal("7", w.Showing.Big); Shot("2-later");
                w.PauseOrGo(); Advance(600); Assert.Equal(("7", "paused"), (w.Showing.Big, w.Showing.Small)); Shot("3-paused");
                w.PauseOrGo(); Advance(7 * 60);
                Assert.True(w.Showing.Away); Assert.Equal(("20", 420d), (w.Showing.Big, w.Width)); Shot("4-away");
                Advance(20);
                Assert.False(w.Showing.Away); Assert.Equal(("20", 150d), (w.Showing.Big, w.Width));
                foreach (var theme in Porthole.Themes)
                {
                    w.Use(theme);
                    Advance(12 * 60); Shot(theme + "-small");
                    w.ToggleTiny(); Assert.Equal(44d, w.Width); Shot(theme + "-tiny");
                    // 8 of 20 minutes left: the ring is lit on the right (elapsed goes dark from the left).
                    var (lit, spent) = (Brightness(40, 22), Brightness(3, 22));
                    Assert.True(lit > spent + 60, $"{theme}: ring {lit} against {spent}");
                    Advance(8 * 60); Assert.Equal((true, 420d), (w.Showing.Away, w.Width)); Shot(theme + "-away");
                    Advance(20); Assert.Equal((true, 44d), (w.Showing.Dot, w.Width));
                    w.ToggleTiny(); Assert.Equal(150d, w.Width);
                }
                w.UsePicture(new MemoryStream("not a picture"u8.ToArray()));
                Assert.Equal(("Plain", "can't read it"), (w.Showing.Theme, w.Showing.Small));
                w.UsePicture(new MemoryStream(PictureTests.SidewaysPhoto()));
                Advance(12 * 60); Assert.Equal((Porthole.Mine, "min"), (w.Showing.Theme, w.Showing.Small)); Shot("Mine-small");
                w.ToggleTiny(); Shot("Mine-tiny"); w.ToggleTiny();
                Advance(8 * 60); Shot("Mine-away"); Advance(20);
                Assert.NotNull(new Storage(dir).LoadPicture());
                w.Use("Plain");
                w.ToggleTiny();
                Assert.Equal(("Plain", true), (new Storage(dir).LoadSettings().Theme, new Storage(dir).LoadSettings().Tiny));
                w.Close();
                return true;
            }, CancellationToken.None);
        }
        finally { Directory.Delete(dir, true); }
    }
}
