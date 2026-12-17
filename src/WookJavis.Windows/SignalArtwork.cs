using System.Windows;
using System.Windows.Media;

namespace WookJavis.Windows;

// A fixed vector illustration, independent of the live microphone meter.
public sealed class SignalArtwork : FrameworkElement
{
    private static readonly DrawingGroup Artwork = CreateArtwork();

    protected override void OnRender(DrawingContext context)
    {
        context.PushTransform(new ScaleTransform(ActualWidth / 500, ActualHeight / 112));
        context.DrawDrawing(Artwork);
        context.Pop();
    }

    private static DrawingGroup CreateArtwork()
    {
        var artwork = new DrawingGroup();
        using (var drawing = artwork.Open())
        {
            var violet = Color.FromRgb(166, 99, 255);
            var blue = Color.FromRgb(93, 145, 255);
            var cyan = Color.FromRgb(65, 244, 238);
            var clear = Color.FromArgb(0, 36, 39, 95);
            drawing.PushOpacity(.32);
            drawing.DrawEllipse(new RadialGradientBrush(violet, clear), null, new Point(208, 58), 164, 58);
            drawing.DrawEllipse(new RadialGradientBrush(blue, clear), null, new Point(345, 54), 155, 59);
            drawing.Pop();

            var ink = new LinearGradientBrush
            {
                StartPoint = new(0, 0), EndPoint = new(1, 0),
                GradientStops = { new(clear, 0), new(violet, .27), new(blue, .55), new(cyan, .75), new(clear, 1) }
            };
            // Two overlapping ribbons. Varying the phase separates the strands at the crests.
            for (int band = 0; band < 2; band++)
            for (int i = 0; i <= 24; i++)
            {
                double phase = i / 24d;
                var strand = new StreamGeometry();
                using (var line = strand.Open())
                {
                    line.BeginFigure(new Point(0, 56), false, false);
                    for (int x = 2; x <= 500; x += 2)
                    {
                        double u = x * Math.PI / 500;
                        double envelope = Math.Pow(Math.Sin(u), 1.6);
                        double wave = band == 0
                            ? (42 - 11 * phase) * Math.Sin(5.6 * u + 1.65 * phase - .8)
                            : (27 - 10 * phase) * Math.Sin(6.1 * u - 1.9 * phase + 2.15);
                        double y = 56 + envelope * (wave + 8 * Math.Sin(3.7 * u));
                        line.LineTo(new Point(x, y), true, true);
                    }
                }
                bool edge = i == 0;
                drawing.PushOpacity(edge ? .96 : .37 - phase * .26);
                drawing.DrawGeometry(null, new Pen(ink, edge ? 1.55 : .9), strand);
                drawing.Pop();
            }
        }
        artwork.Freeze();
        return artwork;
    }
}
