using System.Collections.ObjectModel;
using ImgSender.Core.Photos;

namespace ImgSender.Services;

/// <summary>The photos lined up for the next message, shared between pages.</summary>
public sealed class Draft
{
    public ObservableCollection<Photo> Photos { get; } = [];

    /// <summary>Result of the last send, shown on the camera page until the next photo.</summary>
    public string Notice { get; set; } = "";
}
