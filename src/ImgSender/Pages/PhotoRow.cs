using ImgSender.Core.Photos;

namespace ImgSender.Pages;

public sealed class PhotoRow(Photo photo) : BindableObject
{
    private bool _isSelected;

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
}
