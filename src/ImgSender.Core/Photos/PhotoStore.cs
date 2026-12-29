namespace ImgSender.Core.Photos;

public sealed record Photo(string Path, string ThumbnailPath);

/// <summary>Photos in a folder private to the app, so gallery and cloud backup apps never see them.</summary>
public sealed class PhotoStore
{
    private readonly string _folder;
    private readonly string _thumbnails;

    public PhotoStore(string folder)
    {
        _folder = folder;
        _thumbnails = Path.Combine(folder, "thumbs");
        Directory.CreateDirectory(_thumbnails);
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

    public void Delete(Photo photo)
    {
        File.Delete(photo.Path);
        File.Delete(photo.ThumbnailPath);
    }

    public void Empty()
    {
        foreach (var folder in new[] { _folder, _thumbnails })
            foreach (var file in Directory.EnumerateFiles(folder))
                File.Delete(file);
    }

    private Photo ForName(string name) => new(Path.Combine(_folder, name), Path.Combine(_thumbnails, name));
}
