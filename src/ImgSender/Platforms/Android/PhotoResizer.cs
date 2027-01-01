using Android.Graphics;
using ImgSender.Services;

namespace ImgSender.Platforms.Android;

public sealed class PhotoResizer : IPhotoResizer
{
    public byte[] Resize(string path, int maxEdge, int quality)
    {
        // ImageDecoder applies the photo's rotation flag, which the re-encoded JPEG would otherwise lose.
        using var source = ImageDecoder.CreateSource(new Java.IO.File(path));
        using var listener = new ScaleDown(maxEdge);
        using var bitmap = ImageDecoder.DecodeBitmap(source, listener);
        try
        {
            using var output = new MemoryStream();
            bitmap.Compress(Bitmap.CompressFormat.Jpeg!, quality, output);
            return output.ToArray();
        }
        finally
        {
            bitmap.Recycle();
        }
    }

    public Size Measure(byte[] jpeg)
    {
        using var options = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeByteArray(jpeg, 0, jpeg.Length, options);
        return new(options.OutWidth, options.OutHeight);
    }

    private sealed class ScaleDown(int maxEdge) : Java.Lang.Object, ImageDecoder.IOnHeaderDecodedListener
    {
        public void OnHeaderDecoded(ImageDecoder decoder, ImageDecoder.ImageInfo info, ImageDecoder.Source source)
        {
            decoder.Allocator = ImageDecoderAllocator.Software;
            var (width, height) = (info.Size.Width, info.Size.Height);
            var scale = (double)maxEdge / Math.Max(width, height);
            if (scale < 1)
                decoder.SetTargetSize(Math.Max(1, (int)(width * scale)), Math.Max(1, (int)(height * scale)));
        }
    }
}
