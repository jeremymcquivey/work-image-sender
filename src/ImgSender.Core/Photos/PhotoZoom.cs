namespace ImgSender.Core.Photos;

/// <summary>
/// Zoom and pan for a photo fitted inside a view. Offsets are from the view's center, in its units,
/// and are limited so the photo can't be dragged off the screen.
/// </summary>
public sealed class PhotoZoom
{
    public const double MaxScale = 6;

    private double _viewWidth, _viewHeight, _fittedWidth, _fittedHeight;

    public double Scale { get; private set; } = 1;
    public double X { get; private set; }
    public double Y { get; private set; }

    /// <summary>Starts over with the whole photo showing.</summary>
    public void Reset(double viewWidth, double viewHeight, double photoWidth, double photoHeight)
    {
        var fit = Math.Min(viewWidth / photoWidth, viewHeight / photoHeight);
        (_viewWidth, _viewHeight) = (viewWidth, viewHeight);
        (_fittedWidth, _fittedHeight) = (photoWidth * fit, photoHeight * fit);
        (Scale, X, Y) = (1, 0, 0);
    }

    /// <summary>Scales by <paramref name="factor"/>, keeping what's under the given point of the view in place.</summary>
    public void ZoomBy(double factor, double viewX, double viewY)
    {
        var scale = Math.Clamp(Scale * factor, 1, MaxScale);
        var change = scale / Scale;
        var (fromCenterX, fromCenterY) = (viewX - _viewWidth / 2, viewY - _viewHeight / 2);
        Scale = scale;
        MoveTo(fromCenterX - (fromCenterX - X) * change, fromCenterY - (fromCenterY - Y) * change);
    }

    public void PanBy(double dx, double dy) => MoveTo(X + dx, Y + dy);

    private void MoveTo(double x, double y)
    {
        var maxX = Math.Max(0, (_fittedWidth * Scale - _viewWidth) / 2);
        var maxY = Math.Max(0, (_fittedHeight * Scale - _viewHeight) / 2);
        (X, Y) = (Math.Clamp(x, -maxX, maxX), Math.Clamp(y, -maxY, maxY));
    }
}
