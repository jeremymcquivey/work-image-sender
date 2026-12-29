using ImgSender.Core.Photos;
using ImgSender.Services;

namespace ImgSender.Pages;

/// <summary>One photo, full screen. Tap it or go back to close.</summary>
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
    private bool _closing;

    public PhotoViewPage(Photo photo, IPhotoResizer resizer)
    {
        (_photo, _resizer) = (photo, resizer);
        BackgroundColor = Colors.Black;
        SemanticProperties.SetDescription(_image, "Photo. Tap to close.");

        var root = new Grid { BackgroundColor = Colors.Black, Children = { _image, _error } };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (_closing)
                return;
            _closing = true;
            await Navigation.PopModalAsync();
        };
        root.GestureRecognizers.Add(tap);
        Content = root;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            // About the screen's own resolution; decoding the original would use far more memory.
            var jpeg = await Task.Run(() => _resizer.Resize(_photo.Path, 3200, 90));
            _image.Source = ImageSource.FromStream(() => new MemoryStream(jpeg));
        }
        catch (Exception ex)
        {
            (_error.Text, _error.IsVisible) = ($"Couldn't open the photo: {ex.Message}", true);
        }
    }
}
