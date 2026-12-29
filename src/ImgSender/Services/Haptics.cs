namespace ImgSender.Services;

public static class Haptics
{
    /// <summary>Vibrates briefly. Only a nicety, so a failure must never affect the action it accompanies.</summary>
    public static void Try(HapticFeedbackType type)
    {
        try
        {
            HapticFeedback.Default.Perform(type);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Haptic feedback failed: {ex.Message}");
        }
    }
}
