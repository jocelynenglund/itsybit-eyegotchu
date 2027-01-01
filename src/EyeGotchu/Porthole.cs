using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.Imaging;

namespace EyeGotchu;

/// <summary>What the porthole shows. Sun: 0 is high in the sky, 1 is touching the sea.</summary>
public record PortholeView(double Sun, string Big, string Small, bool Away, string Theme = "Sea", bool Dot = false);

/// <summary>Draws a PortholeView on a 200 × 200 plate, scaled to its size.</summary>
public class Porthole : Control
{
    record Light(Color High, Color Low, Color Sun, Color Sea, Color Far);
    public static readonly string[] Themes = ["Sea", "Mountains", "Plain"];
    static readonly Light[] SeaDay =
    [
        new(Rgb(0x5CB2D0), Rgb(0xFBE9BE), Rgb(0xFFD662), Rgb(0x3F8F9C), Rgb(0x5F9D9A)),
        new(Rgb(0x6896BE), Rgb(0xFFC476), Rgb(0xFFA43E), Rgb(0x347486), Rgb(0x547D86)),
        new(Rgb(0x3A3E74), Rgb(0xFA7A58), Rgb(0xF44E34), Rgb(0x284866), Rgb(0x3E4A6C)),
    ];
    static readonly Light[] MountainDay =
    [
        new(Rgb(0x79B8E8), Rgb(0xEAF3F2), Rgb(0xFFE07A), Rgb(0x6E93AE), Rgb(0xA9C3D3)),
        new(Rgb(0x8C9BD0), Rgb(0xFFD9B8), Rgb(0xFFB35C), Rgb(0x66749C), Rgb(0xA99BBB)),
        new(Rgb(0x2E2A5C), Rgb(0xE8728C), Rgb(0xFFD08A), Rgb(0x3A3767), Rgb(0x6B4F86)),
    ];
    static readonly IBrush Ground = new ImmutableSolidColorBrush(Rgb(0x0F3039)), Ink = new ImmutableSolidColorBrush(Rgb(0xFFF3DF));
    static readonly Geometry
        Coast = Geometry.Parse("M0 104V96C22 88 48 90 66 104Z M200 104H128C140 100 148 93 160 93 176 92 190 91 200 92Z"),
        Tower = Geometry.Parse("M161 94L162.5 80H167.5L169 94Z M161.5 77L165 73 168.5 77Z"),
        Beam = Geometry.Parse("M165 78.500L40 56V88Z"),
        Peaks = Geometry.Parse("M0 112L28 78 46 94 78 52 104 88 122 72 152 100 172 82 200 108V140H0Z"),
        Snow = Geometry.Parse("M78 52L89 67 82 65 77 71 71 65 67 66.500Z M122 72L129 78.500 123 78 118 81 115 79Z"),
        Ridge = Geometry.Parse("M0 124L34 104 62 116 96 98 132 118 164 102 200 122V150H0Z"),
        Near = Geometry.Parse("M0 200V122C40 112 70 116 100 121 140 127 170 124 200 114V200Z");

    static readonly IBrush Glow = new LinearGradientBrush
    {
        StartPoint = new(1, 0, RelativeUnit.Relative), EndPoint = new(0, 0, RelativeUnit.Relative),
        GradientStops = { new(Color.FromArgb(170, 255, 233, 168), 0), new(Color.FromArgb(0, 255, 233, 168), 1) },
    }.ToImmutable();

    PortholeView view = new(0, "20", "min", false);
    public PortholeView View { get => view; set { if (view == value) return; view = value; InvalidateVisual(); } }

    public const string Mine = "My picture";
    Bitmap? picture;
    public Bitmap? Picture { get => picture; set { picture = value; InvalidateVisual(); } }
    static readonly IBrush Shade = new LinearGradientBrush
    {
        StartPoint = new(0, 0, RelativeUnit.Relative), EndPoint = new(0, 1, RelativeUnit.Relative),
        GradientStops = { new(Color.FromArgb(0, 10, 20, 25), 0.4), new(Color.FromArgb(215, 10, 20, 25), 0.72) },
    }.ToImmutable();

    static Color Rgb(uint v) => Color.FromUInt32(0xFF000000 | v);
    static Color Mix(Color a, Color b, double f) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * f), (byte)(a.G + (b.G - a.G) * f), (byte)(a.B + (b.B - a.B) * f));

    public override void Render(DrawingContext g)
    {
        using var scale = g.PushTransform(Matrix.CreateScale(Bounds.Width / 200, Bounds.Height / 200));
        if (view.Theme == "Plain") { Plain(g); return; }
        if (view.Theme == Mine && picture is not null) { Own(g, picture); return; }
        var mountains = view.Theme == "Mountains";
        var Day = mountains ? MountainDay : SeaDay;
        var at = Math.Clamp(view.Sun, 0, 0.9999) * 2;
        var (from, to, f) = (Day[(int)at], Day[(int)at + 1], at - (int)at);
        IBrush Solid(Func<Light, Color> pick) => new ImmutableSolidColorBrush(Mix(pick(from), pick(to), f));
        var sky = new LinearGradientBrush
        {
            StartPoint = new(0, 0, RelativeUnit.Relative), EndPoint = new(0, 1, RelativeUnit.Relative),
            GradientStops = { new(Mix(from.High, to.High, f), 0), new(Mix(from.Low, to.Low, f), 1) },
        };

        using (g.PushGeometryClip(new EllipseGeometry(new Rect(3, 3, 194, 194))))
        {
            if (view.Dot)
            {
                // Too small for detail or words: a sun, a waterline, and the time left as a ring.
                g.FillRectangle(sky, new Rect(0, 0, 200, 200));
                g.DrawEllipse(Solid(l => l.Sun), null, new Point(100, 66 + view.Sun * 64), 32, 32);
                g.FillRectangle(mountains ? Solid(l => l.Sea) : Ground, new Rect(0, 130, 200, 70));
                Ring(g, 86, 20, Ground);
                return;
            }
            g.FillRectangle(sky, new Rect(0, 0, 200, 104));
            if (mountains)
            {
                g.FillRectangle(Solid(l => l.Low), new Rect(0, 103, 200, 40));
                g.DrawEllipse(Solid(l => l.Sun), null, new Point(104, 34 + view.Sun * 48), 17, 17);
                g.DrawGeometry(Solid(l => l.Far), null, Peaks);
                g.DrawGeometry(Ink, null, Snow);
                g.DrawGeometry(Solid(l => l.Sea), null, Ridge);
            }
            else SeaScene(g, Solid);
            Words(g);
        }
        g.DrawEllipse(null, new Pen(view.Away ? new ImmutableSolidColorBrush(Rgb(0xFF7A4D)) : Ground, 5), new Point(100, 100), 97, 97);
    }

    void SeaScene(DrawingContext g, Func<Func<Light, Color>, IBrush> Solid)
    {
        using (g.PushClip(new Rect(0, 0, 200, 104)))
            g.DrawEllipse(Solid(l => l.Sun), null, new Point(100, 36 + view.Sun * 66), 17, 17);
        g.FillRectangle(Solid(l => l.Sea), new Rect(0, 104, 200, 30));
        g.DrawGeometry(Solid(l => l.Far), null, Coast);
        if (view.Away) g.DrawGeometry(Glow, null, Beam);
        g.DrawGeometry(Ink, null, Tower);
        g.FillRectangle(new ImmutableSolidColorBrush(Rgb(0xFFB347)), new Rect(163, 77, 4, 3.5));
        var glint = new Pen(Solid(l => l.Sun), 1.8, lineCap: PenLineCap.Round);
        g.DrawLine(glint, new(88, 108.500), new(112, 108.500));
        g.DrawLine(glint, new(93, 113.500), new(107, 113.500));
    }

    void Words(DrawingContext g)
    {
        g.DrawGeometry(Ground, null, Near);
        Text(g, view.Big, 46, FontWeight.Bold, 118);
        Text(g, view.Small, 14, FontWeight.Medium, 166);
    }

    /// <summary>Your own picture, with the time left as a ring around it.</summary>
    void Own(DrawingContext g, Bitmap image)
    {
        var (radius, width) = view.Dot ? (86.0, 20.0) : (94.0, 7.0);
        using (g.PushGeometryClip(new EllipseGeometry(new Rect(3, 3, 194, 194))))
        {
            g.DrawImage(image, new Rect(0, 0, 200, 200));
            if (!view.Dot)
            {
                g.FillRectangle(Shade, new Rect(0, 0, 200, 200));
                Text(g, view.Big, 46, FontWeight.Bold, 118);
                Text(g, view.Small, 14, FontWeight.Medium, 166);
            }
        }
        if (view.Away) g.DrawEllipse(null, new Pen(new ImmutableSolidColorBrush(Rgb(0xFF7A4D)), 5), new Point(100, 100), 97, 97);
        else Ring(g, radius, width, new ImmutableSolidColorBrush(Rgb(0x0F3039)));
    }

    /// <summary>No picture: a grey disc and a thin ring that empties.</summary>
    void Plain(DrawingContext g)
    {
        var (radius, width) = view.Dot ? (80.0, 26.0) : (90.0, 7.0);
        g.DrawEllipse(new ImmutableSolidColorBrush(Rgb(0x26282B), view.Away ? 0.95 : 0.8), null, new Point(100, 100), 98, 98);
        Ring(g, radius, width, new ImmutableSolidColorBrush(Rgb(0x55595E)));
        if (view.Dot) return;
        Text(g, view.Big, 64, FontWeight.Bold, 52);
        Text(g, view.Small, 16, FontWeight.Medium, 124);
    }

    void Ring(DrawingContext g, double radius, double width, IBrush spent)
    {
        g.DrawEllipse(null, new Pen(spent, width), new Point(100, 100), radius, radius);
        var ring = new Pen(new ImmutableSolidColorBrush(Rgb(0xE6E8EA)), width, lineCap: PenLineCap.Round);
        var left = 1 - Math.Clamp(view.Sun, 0, 1);
        if (left > 0.995) g.DrawEllipse(null, ring, new Point(100, 100), radius, radius);
        else if (left > 0)
        {
            var arc = new StreamGeometry();
            using (var c = arc.Open())
            {
                var end = left * Math.Tau;
                c.BeginFigure(new Point(100, 100 - radius), false);
                c.ArcTo(new Point(100 + radius * Math.Sin(end), 100 - radius * Math.Cos(end)), new Size(radius, radius), 0, left > 0.5, SweepDirection.Clockwise);
                c.EndFigure(false);
            }
            g.DrawGeometry(null, ring, arc);
        }
    }

    static void Text(DrawingContext g, string text, double size, FontWeight weight, double y)
    {
        var t = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface("Ubuntu, Avenir Next, Segoe UI, sans-serif", weight: weight), size, Ink);
        g.DrawText(t, new Point(100 - t.Width / 2, y));
    }
}
