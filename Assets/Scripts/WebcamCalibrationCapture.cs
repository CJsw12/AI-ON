// A slow GPU may need more than one second to deliver five independent observations.
public static class WebcamCalibrationCapture
{
    public const int MinimumSamples = 5;
    public const float NormalSeconds = 1f, MaximumSeconds = 4f;

    public static bool ShouldComplete(double elapsed, int samples)
    {
        return elapsed >= MaximumSeconds || elapsed >= NormalSeconds && samples >= MinimumSamples;
    }
}
