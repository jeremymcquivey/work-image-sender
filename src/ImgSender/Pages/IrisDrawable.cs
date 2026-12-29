namespace ImgSender.Pages;

/// <summary>The landing animation: a camera iris that opens, takes a shot, then swallows the screen.</summary>
public sealed class IrisDrawable : IDrawable
{
    public const float Duration = 3.5f;
    public const float Snap = 1.55f;

    private const int Blades = 8;
    private static readonly Color Amber = Color.FromArgb("#FFB020");
    private static readonly Color Background = Color.FromArgb("#05070D");

    /// <summary>Seconds since the start.</summary>
    public float Time { get; set; }

    public void Draw(ICanvas canvas, RectF area)
    {
        canvas.FillColor = Background;
        canvas.FillRectangle(area);

        var center = new PointF(area.Center.X, area.Height * 0.42f);
        var arrive = EaseOut(Phase(0, 0.6f));
        var dive = Phase(2.9f, 3.45f);
        var size = MathF.Min(area.Width, area.Height) * 0.36f;
        var outer = size * (0.8f + 0.2f * arrive) * (1 + 14 * dive * dive * dive);

        // Glow behind the lens.
        canvas.Alpha = arrive;
        FillRadial(canvas, center, outer * 1.9f, Color.FromArgb("#2B3A8C").WithAlpha(0.55f), Background.WithAlpha(0));

        DrawBarrel(canvas, center, outer, arrive);

        var iris = outer * 0.74f;
        DrawGlass(canvas, center, iris);
        var open = Openness();
        DrawBlades(canvas, center, iris, iris * open * 0.92f, turn: 1.1f * open + 0.15f * Time);

        // Rim light over the blades.
        canvas.StrokeColor = Amber;
        canvas.StrokeSize = outer * 0.018f;
        canvas.DrawCircle(center, iris);
        canvas.Alpha = 1;

        var flash = Time < Snap ? 0 : MathF.Pow(1 - Phase(Snap, Snap + 0.45f), 2);
        Cover(canvas, area, Colors.White, flash * 0.95f);
        Cover(canvas, area, Colors.Black, Phase(3.1f, 3.45f));
    }

    /// <summary>0 = shut, 1 = wide open.</summary>
    private float Openness()
    {
        if (Time < 1.4f)
            return 0.02f + 0.73f * EaseInOut(Phase(0.4f, 1.3f));
        if (Time < Snap)
            return 0.75f - 0.73f * Phase(1.4f, Snap);
        return 0.02f + 0.86f * EaseOut(Phase(Snap + 0.05f, 2.1f)) + 0.12f * Phase(2.8f, 3.1f);
    }

    private void DrawBarrel(ICanvas canvas, PointF center, float outer, float arrive)
    {
        FillRadial(canvas, center, outer, Color.FromArgb("#0A0D16"), Color.FromArgb("#2A3148"));
        canvas.StrokeColor = Color.FromArgb("#4A5578");
        canvas.StrokeSize = outer * 0.012f;
        canvas.DrawCircle(center, outer);

        // Focus-ring ticks, turning into place.
        var turn = -1.6f * (1 - arrive) + 0.25f * Time;
        for (var i = 0; i < 60; i++)
        {
            var major = i % 5 == 0;
            var angle = i * MathF.Tau / 60 + turn;
            canvas.StrokeColor = major ? Colors.White.WithAlpha(0.85f) : Colors.White.WithAlpha(0.3f);
            canvas.StrokeSize = outer * (major ? 0.014f : 0.007f);
            canvas.DrawLine(At(center, outer * (major ? 0.84f : 0.88f), angle), At(center, outer * 0.94f, angle));
        }

        canvas.FillColor = Amber;
        canvas.FillCircle(At(center, outer * 0.89f, -MathF.PI / 2), outer * 0.03f);
    }

    private static void DrawGlass(ICanvas canvas, PointF center, float radius)
    {
        FillRadial(canvas, center, radius, Color.FromArgb("#4F8BFF"), Color.FromArgb("#1A0F4D"));
        FillRadial(canvas, center, radius * 0.45f, Color.FromArgb("#05070D"), Color.FromArgb("#16307F").WithAlpha(0));
        var shine = new PointF(center.X - radius * 0.3f, center.Y - radius * 0.32f);
        FillRadial(canvas, shine, radius * 0.28f, Colors.White.WithAlpha(0.9f), Colors.White.WithAlpha(0));
        var glint = new PointF(center.X + radius * 0.3f, center.Y + radius * 0.34f);
        FillRadial(canvas, glint, radius * 0.16f, Amber.WithAlpha(0.7f), Amber.WithAlpha(0));
    }

    private static void DrawBlades(ICanvas canvas, PointF center, float outer, float hole, float turn)
    {
        const float step = MathF.Tau / Blades;
        for (var i = 0; i < Blades; i++)
        {
            // Each blade fills the gap between two neighboring edges of the hole, extended to the rim.
            var angle = turn + i * step;
            var tip = At(default, hole, angle + step);
            var start = Rim(At(default, hole, angle), angle + MathF.PI / 2 + step / 2, outer);
            var from = MathF.Atan2(start.Y, start.X);

            var blade = new PathF();
            blade.MoveTo(center.X + tip.X, center.Y + tip.Y);
            for (var k = 0; k <= 10; k++)
                blade.LineTo(At(center, outer, from + step * k / 10));
            blade.Close();

            var light = 0.5f + 0.5f * MathF.Cos(from + step / 2 + 2.2f);
            canvas.FillColor = Color.FromRgb(0.09f + 0.17f * light, 0.10f + 0.19f * light, 0.15f + 0.26f * light);
            canvas.FillPath(blade);
            canvas.StrokeColor = Colors.Black.WithAlpha(0.65f);
            canvas.StrokeSize = outer * 0.012f;
            canvas.DrawPath(blade);
        }
    }

    /// <summary>Where a line from <paramref name="point"/> meets a circle around the origin.</summary>
    private static PointF Rim(PointF point, float direction, float radius)
    {
        var (dy, dx) = MathF.SinCos(direction);
        var along = point.X * dx + point.Y * dy;
        var distance = -along + MathF.Sqrt(along * along + radius * radius - point.X * point.X - point.Y * point.Y);
        return new(point.X + dx * distance, point.Y + dy * distance);
    }

    private static PointF At(PointF center, float radius, float angle)
    {
        var (sin, cos) = MathF.SinCos(angle);
        return new(center.X + radius * cos, center.Y + radius * sin);
    }

    private static void FillRadial(ICanvas canvas, PointF center, float radius, Color inside, Color outside)
    {
        // Android keeps using a gradient for later solid fills unless the state is restored.
        canvas.SaveState();
        var bounds = new RectF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
        canvas.SetFillPaint(new RadialGradientPaint { StartColor = inside, EndColor = outside, Center = new(0.5, 0.5), Radius = 0.5 }, bounds);
        canvas.FillEllipse(bounds);
        canvas.RestoreState();
    }

    private static void Cover(ICanvas canvas, RectF area, Color color, float alpha)
    {
        if (alpha <= 0)
            return;
        canvas.FillColor = color.WithAlpha(alpha);
        canvas.FillRectangle(area);
    }

    private float Phase(float from, float to) => Math.Clamp((Time - from) / (to - from), 0, 1);
    private static float EaseOut(float t) => 1 - MathF.Pow(1 - t, 3);
    private static float EaseInOut(float t) => t * t * (3 - 2 * t);
}
