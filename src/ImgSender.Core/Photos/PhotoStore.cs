namespace ImgSender.Core.Photos;

public sealed record Photo(string Path, string ThumbnailPath);

/// <summary>Photos in a folder private to the app, so gallery and cloud backup apps never see them.</summary>
public sealed class PhotoStore
{
    private readonly string _folder;
    private readonly string _thumbnails;
    private readonly string _pins; // An empty file per pinned photo, with the photo's name.

    public PhotoStore(string folder)
    {
        _folder = folder;
        _thumbnails = Path.Combine(folder, "thumbs");
        _pins = Path.Combine(folder, "pins");
        Directory.CreateDirectory(_thumbnails);
        Directory.CreateDirectory(_pins);
    }

    /// <param name="makeThumbnail">Given the saved photo's path, returns a small JPEG of it.</param>
    public async Task<Photo> AddAsync(Stream jpeg, Func<string, byte[]> makeThumbnail)
    {
        var name = $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid().ToString("N")[..4]}.jpg";
        var photo = ForName(name);
        try
        {
            await using (var file = File.Create(photo.Path))
                await jpeg.CopyToAsync(file);
            await File.WriteAllBytesAsync(photo.ThumbnailPath, await Task.Run(() => makeThumbnail(photo.Path)));
            return photo;
        }
        catch
        {
            Delete(photo);
            throw;
        }
    }

    /// <summary>Newest first.</summary>
    public IReadOnlyList<Photo> All =>
        Directory.EnumerateFiles(_folder, "*.jpg")
            .Select(p => Path.GetFileName(p))
            .OrderDescending(StringComparer.Ordinal)
            .Select(ForName)
            .ToList();

    public bool IsPinned(Photo photo) => File.Exists(PinPath(photo));

    /// <summary>Pinned photos survive <see cref="Empty"/>, but can still be deleted one by one.</summary>
    public void SetPinned(Photo photo, bool pinned)
    {
        if (pinned)
            File.WriteAllBytes(PinPath(photo), []);
        else
            File.Delete(PinPath(photo));
    }

    public void Delete(Photo photo)
    {
        File.Delete(photo.Path);
        File.Delete(photo.ThumbnailPath);
        File.Delete(PinPath(photo));
    }

    /// <summary>Deletes everything except pinned photos.</summary>
    public void Empty()
    {
        var pinned = Directory.EnumerateFiles(_pins).Select(p => Path.GetFileName(p)).ToHashSet();
        foreach (var folder in new[] { _folder, _thumbnails })
            foreach (var file in Directory.EnumerateFiles(folder))
                if (!pinned.Contains(Path.GetFileName(file)))
                    File.Delete(file);
    }

    private string PinPath(Photo photo) => Path.Combine(_pins, Path.GetFileName(photo.Path));

    private Photo ForName(string name) => new(Path.Combine(_folder, name), Path.Combine(_thumbnails, name));
}
