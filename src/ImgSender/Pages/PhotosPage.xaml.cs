using ImgSender.Core.Photos;
using ImgSender.Services;

namespace ImgSender.Pages;

/// <summary>Tap opens a photo; long-press starts selecting, after which taps add or remove photos.</summary>
public partial class PhotosPage : ContentPage
{
    private readonly PhotoStore _photos;
    private readonly Draft _draft;
    private readonly IPhotoResizer _resizer;
    private List<PhotoRow> _rows = [];
    private bool _opening;

    public PhotosPage(PhotoStore photos, Draft draft, IPhotoResizer resizer)
    {
        InitializeComponent();
        (_photos, _draft, _resizer) = (photos, draft, resizer);
    }

    private List<Photo> Selected => _rows.Where(r => r.IsSelected).Select(r => r.Photo).ToList();

    private bool AllSelectedPinned => Selected.Count > 0 && _rows.Where(r => r.IsSelected).All(r => r.IsPinned);

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Keep the grid, and its scroll position, when coming back from a photo.
        if (!_rows.Select(r => r.Photo).SequenceEqual(_photos.All))
            Refresh();
        else
            ClearSelection();
    }

    protected override bool OnBackButtonPressed()
    {
        if (Selected.Count == 0)
            return base.OnBackButtonPressed();
        ClearSelection();
        return true;
    }

    private void Refresh()
    {
        List.ItemsSource = _rows = _photos.All.Select(p => new PhotoRow(p, _photos.IsPinned(p))).ToList();
        UpdateButtons();
    }

    private void ClearSelection()
    {
        foreach (var row in _rows)
            row.IsSelected = false;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var count = Selected.Count;
        DeleteButton.IsEnabled = PinButton.IsEnabled = SendButton.IsEnabled = count > 0;
        PinButton.Text = AllSelectedPinned ? "Unpin" : "Pin";
        Hint.Text = count > 0 ? $"{count} selected" : "Tap to view, hold to select";
        Hint.IsVisible = _rows.Count > 0;
    }

    private async void OnPhotoTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not PhotoRow row)
            return;

        if (Selected.Count > 0)
        {
            Toggle(row);
            return;
        }

        if (_opening)
            return;
        _opening = true;
        try
        {
            await Navigation.PushModalAsync(new PhotoViewPage(row.Photo, _resizer));
        }
        finally
        {
            _opening = false;
        }
    }

    private void OnPhotoLongPressed(object? sender, LongPressedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not PhotoRow row)
            return;
        Haptics.Try(HapticFeedbackType.LongPress);
        Toggle(row);
    }

    private void Toggle(PhotoRow row)
    {
        row.IsSelected = !row.IsSelected;
        UpdateButtons();
    }

    private async void OnSendClicked(object? sender, EventArgs e)
    {
        var selected = Selected;
        _draft.Photos.Clear();
        // Names start with the time taken, so this is oldest first.
        foreach (var photo in selected.OrderBy(p => p.Path, StringComparer.Ordinal))
            _draft.Photos.Add(photo);
        await Shell.Current.GoToAsync("send");
    }

    private void OnPinClicked(object? sender, EventArgs e)
    {
        // With a mix of pinned and unpinned, pin them all.
        var pin = !AllSelectedPinned;
        foreach (var row in _rows.Where(r => r.IsSelected))
        {
            _photos.SetPinned(row.Photo, pin);
            row.IsPinned = pin;
        }
        ClearSelection();
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        var selected = Selected;
        var pinned = selected.Count(_photos.IsPinned);
        var note = pinned > 0 ? $" This includes {pinned} pinned." : "";
        if (!await DisplayAlertAsync("Delete photos", $"Delete {selected.Count} selected?{note}", "Delete", "Cancel"))
            return;
        foreach (var photo in selected)
        {
            _photos.Delete(photo);
            _draft.Photos.Remove(photo);
        }
        Refresh();
    }

    private async void OnEmptyClicked(object? sender, EventArgs e)
    {
        var all = _photos.All;
        var unpinned = all.Where(p => !_photos.IsPinned(p)).ToList();
        var pinned = all.Count - unpinned.Count;
        if (unpinned.Count == 0)
        {
            if (pinned > 0)
                await DisplayAlertAsync("Empty folder", "Every photo is pinned, so there's nothing to delete.", "OK");
            return;
        }

        var question = pinned == 0
            ? $"Permanently delete all {unpinned.Count} photos?"
            : $"Permanently delete {unpinned.Count} unpinned? Pinned photos ({pinned}) are kept.";
        if (!await DisplayAlertAsync("Empty folder", question, "Delete", "Cancel"))
            return;
        _photos.Empty();
        foreach (var photo in unpinned)
            _draft.Photos.Remove(photo);
        Refresh();
    }
}
