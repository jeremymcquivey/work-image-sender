using CommunityToolkit.Maui.Core;
using ImgSender.Core.Photos;
using ImgSender.Services;

namespace ImgSender.Pages;

public partial class CameraPage : ContentPage
{
    private readonly PhotoStore _photos;
    private readonly Draft _draft;
    private readonly IPhotoResizer _resizer;
    private bool _visible;

    public CameraPage(PhotoStore photos, Draft draft, IPhotoResizer resizer)
    {
        InitializeComponent();
        (_photos, _draft, _resizer) = (photos, draft, resizer);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _visible = true;
        Status.Text = _draft.Notice;
        UpdateSendButton();

        try
        {
            if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
            {
                Status.Text = "Image Sender needs the camera permission. Allow it in Android's app settings.";
                return;
            }

            if (Camera.SelectedCamera?.Position != CameraPosition.Rear)
            {
                var cameras = await Camera.GetAvailableCameras(CancellationToken.None);
                Camera.SelectedCamera = cameras.FirstOrDefault(c => c.Position == CameraPosition.Rear) ?? cameras.FirstOrDefault();
            }

            // Without a handler yet, the view starts its own preview once it's shown.
            if (_visible && Camera.Handler is not null)
                await Camera.StartCameraPreview(CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // Left the page before the preview started.
        }
        catch (Exception ex)
        {
            Status.Text = $"Camera problem: {ex.Message}";
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _visible = false;
        if (Camera.Handler is not null)
            Camera.StopCameraPreview();
    }

    private async void OnShutterClicked(object? sender, EventArgs e)
    {
        Shutter.IsEnabled = false;
        try
        {
            await using var jpeg = await Camera.CaptureImage(CancellationToken.None);
            var photo = await _photos.AddAsync(jpeg, path => _resizer.Resize(path, 600, 80));
            _draft.Photos.Add(photo);
            _draft.Notice = Status.Text = "";
            Haptics.Try(HapticFeedbackType.Click);
        }
        catch (Exception ex)
        {
            Status.Text = $"Photo not saved: {ex.Message}";
        }
        finally
        {
            Shutter.IsEnabled = true;
            UpdateSendButton();
        }
    }

    private void OnLightClicked(object? sender, EventArgs e)
    {
        // Off -> flash -> steady light -> off
        if (Camera.IsTorchOn)
            (Camera.IsTorchOn, LightButton.Text) = (false, "Flash off");
        else if (Camera.CameraFlashMode == CameraFlashMode.Off)
            (Camera.CameraFlashMode, LightButton.Text) = (CameraFlashMode.On, "Flash on");
        else
            (Camera.CameraFlashMode, Camera.IsTorchOn, LightButton.Text) = (CameraFlashMode.Off, true, "Light on");
    }

    private void OnZoomClicked(object? sender, EventArgs e)
    {
        var zoom = Camera.ZoomFactor switch { < 2 => 2f, < 4 => 4f, _ => 1f };
        Camera.ZoomFactor = zoom;
        ZoomButton.Text = $"{zoom:0}×";
    }

    private async void OnSendClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("send");

    private void OnCameraError(object? sender, EventArgs e) =>
        Status.Text = "The camera couldn't start. Close other apps that use it, then reopen this tab.";

    private void UpdateSendButton()
    {
        SendButton.Text = $"Send ({_draft.Photos.Count})";
        SendButton.IsEnabled = _draft.Photos.Count > 0;
    }
}
