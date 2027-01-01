using ImgSender.Core.Photos;

namespace ImgSender.Pages;

public sealed class PhotoRow(Photo photo, bool isPinned) : BindableObject
{
    private bool _isSelected;
    private bool _isPinned = isPinned;

    public Photo Photo { get; } = photo;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public bool IsPinned
    {
        get => _isPinned;
        set
        {
            _isPinned = value;
            OnPropertyChanged();
        }
    }
}
