namespace ImgSender.Services;

public interface IPhotoResizer
{
    /// <summary>Re-encodes a photo upright, with its longest edge at most <paramref name="maxEdge"/> pixels.</summary>
    byte[] Resize(string path, int maxEdge, int quality);

    /// <summary>A JPEG's size in pixels, ignoring any rotation flag.</summary>
    Size Measure(byte[] jpeg);
}
