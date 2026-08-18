namespace RainShineStoreMobile.Services;

/// <summary>
/// Thin wrapper around <see cref="HapticFeedback"/> for the handful of "this
/// just succeeded" moments (add to basket, order placed) where a subtle
/// haptic tap reinforces success the way native iOS apps do. Swallows
/// failures - haptics are a nicety, not something that should ever surface
/// an error to the user (e.g. unsupported simulators/devices).
/// </summary>
internal static class HapticsHelper
{
    public static void TryClick()
    {
        try
        {
            HapticFeedback.Default.Perform(HapticFeedbackType.Click);
        }
        catch (FeatureNotSupportedException)
        {
            // Expected on some devices/simulators - no-op.
        }
        catch (Exception)
        {
            // Never let a haptics failure interrupt the success flow it's celebrating.
        }
    }
}
