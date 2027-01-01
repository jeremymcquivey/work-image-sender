using ImgSender.Core.Photos;
using ImgSender.Services;

namespace ImgSender.Pages;

/// <summary>One photo, full screen. Pinch to zoom, drag to pan, tap it or go back to close.</summary>
public sealed class PhotoViewPage : ContentPage
{
    private readonly Photo _photo;
    private readonly IPhotoResizer _resizer;
    private readonly Image _image = new() { Aspect = Aspect.AspectFit };
    private readonly Label _error = new()
    {
        TextColor = Colors.White, IsVisible = false,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
    };
    private readonly Grid _root;
    private readonly PhotoZoom _zoom = new();
    private Size _photoSize;
    private Point? _lastPan;
    private bool _closing;

    public PhotoViewPage(Photo photo, IPhotoResizer resizer)
    {
        (_photo, _resizer) = (photo, resizer);
        BackgroundColor = Colors.Black;
        SemanticProperties.SetDescription(_image, "Photo. Pinch to zoom, tap to close.");

        _root = new Grid { BackgroundColor = Colors.Black, IsClippedToBounds = true, Children = { _image, _error } };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (_closing)
                return;
            _closing = true;
            await Navigation.PopModalAsync();
        };

        // On the root rather than the image, so that moving the image doesn't shift the touch coordinates.
        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += OnPinch;
        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnPan;
        _root.GestureRecognizers.Add(tap);
        _root.GestureRecognizers.Add(pinch);
        _root.GestureRecognizers.Add(pan);
        _root.SizeChanged += (_, _) => ResetZoom();
        Content = _root;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            // Sharp enough to zoom into; decoding the original would use far more memory.
            var (jpeg, size) = await Task.Run(() =>
            {
                var bytes = _resizer.Resize(_photo.Path, 3200, 90);
                return (bytes, _resizer.Measure(bytes));
            });
            _photoSize = size;
            ResetZoom();
            _image.Source = ImageSource.FromStream(() => new MemoryStream(jpeg));
        }
        catch (Exception ex)
        {
            (_error.Text, _error.IsVisible) = ($"Couldn't open the photo: {ex.Message}", true);
        }
    }

    private bool IsReady => _photoSize.Width > 0 && _photoSize.Height > 0 && _root.Width > 0 && _root.Height > 0;

    private void ResetZoom()
    {
        if (!IsReady)
            return;
        _zoom.Reset(_root.Width, _root.Height, _photoSize.Width, _photoSize.Height);
        ApplyZoom();
    }

    private void OnPinch(object? sender, PinchGestureUpdatedEventArgs e)
    {
        _lastPan = null;
        if (!IsReady || e.Status != GestureStatus.Running)
            return;
        _zoom.ZoomBy(e.Scale, e.ScaleOrigin.X * _root.Width, e.ScaleOrigin.Y * _root.Height);
        ApplyZoom();
    }

    private void OnPan(object? sender, PanUpdatedEventArgs e)
    {
        if (!IsReady || e.StatusType != GestureStatus.Running)
        {
            _lastPan = null;
            return;
        }

        // Totals count from the first touch, which may be before a pinch. Moving by the change since
        // the last update keeps the photo from jumping when a pinch turns into a drag.
        var total = new Point(e.TotalX, e.TotalY);
        if (_lastPan is { } last)
        {
            _zoom.PanBy(total.X - last.X, total.Y - last.Y);
            ApplyZoom();
        }
        _lastPan = total;
    }

    private void ApplyZoom()
    {
        _image.Scale = _zoom.Scale;
        (_image.TranslationX, _image.TranslationY) = (_zoom.X, _zoom.Y);
    }
}
