namespace ImgSender.Core.Photos;

public static class JpegFitter
{
    private static readonly int[] Edges = [2048, 1600, 1280, 1024, 800, 640, 480];
    private static readonly int[] Qualities = [85, 75, 65];

    /// <summary>Finds the largest, best-quality encoding that fits in <paramref name="maxBytes"/>.</summary>
    /// <param name="encode">Encodes the photo for a given longest edge (pixels) and JPEG quality.</param>
    public static byte[] Fit(int maxBytes, Func<int, int, byte[]> encode)
    {
        foreach (var edge in Edges)
            foreach (var quality in Qualities)
            {
                var jpeg = encode(edge, quality);
                if (jpeg.Length <= maxBytes)
                    return jpeg;
            }

        throw new InvalidOperationException($"The photo can't be made smaller than the carrier's limit ({maxBytes / 1024} KB).");
    }
}
