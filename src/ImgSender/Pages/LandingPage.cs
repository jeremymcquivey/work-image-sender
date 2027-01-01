using ImgSender.Services;

namespace ImgSender.Pages;

/// <summary>Purely for show: plays the iris animation, then opens the app. Tap to skip.</summary>
public sealed class LandingPage : ContentPage
{
    private readonly IrisDrawable _iris = new();
    private readonly GraphicsView _canvas;
    private readonly VerticalStackLayout _title;
    private readonly Action _finished;
    private bool _started, _snapped, _done;

    public LandingPage(Action finished)
    {
        _finished = finished;
        BackgroundColor = Color.FromArgb("#05070D");

        _canvas = new GraphicsView { Drawable = _iris };
        _title = new VerticalStackLayout
        {
            Opacity = 0,
            Spacing = 6,
            InputTransparent = true,
            Children =
            {
                new Label
                {
                    Text = "IMAGE SENDER", FontFamily = "OpenSansSemibold", FontSize = 32, CharacterSpacing = 6,
                    TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center,
                },
                new Label
                {
                    Text = "Shoot. Send. Done.", FontSize = 16, CharacterSpacing = 2,
                    TextColor = Color.FromArgb("#FFB020"), HorizontalTextAlignment = TextAlignment.Center,
                },
            },
        };

        var root = new Grid { RowDefinitions = [new(new(72, GridUnitType.Star)), new(new(28, GridUnitType.Star))] };
        root.Add(_canvas);
        Grid.SetRowSpan(_canvas, 2);
        root.Add(_title, row: 1);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Finish();
        root.GestureRecognizers.Add(tap);
        Content = root;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_started)
            return;
        _started = true;
        new Animation(t => Step((float)t), 0, IrisDrawable.Duration)
            .Commit(this, "Landing", 16, (uint)(IrisDrawable.Duration * 1000), Easing.Linear, (_, _) => Finish());
    }

    private void Step(float time)
    {
        _iris.Time = time;
        _canvas.Invalidate();

        // The title rises in after the shutter snaps and is gone before the dive through the lens.
        var rise = Math.Clamp((time - 1.7) / 0.6, 0, 1);
        _title.Opacity = rise * (1 - Math.Clamp((time - 2.8) / 0.25, 0, 1));
        _title.TranslationY = 28 * Math.Pow(1 - rise, 3);

        if (!_snapped && time >= IrisDrawable.Snap)
        {
            _snapped = true;
            Haptics.Try(HapticFeedbackType.Click);
        }
    }

    private void Finish()
    {
        if (_done)
            return;
        _done = true;
        this.AbortAnimation("Landing");
        _finished();
    }
}
