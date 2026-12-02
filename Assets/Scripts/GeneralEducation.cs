// The common class is an interlude, not one of the twelve scored story slots.
public static class GeneralEducation
{
    public static bool ShouldStart(int chapter, int stage, bool completed)
    { return chapter == 3 && stage == 1 && !completed; }

    public static bool CompletedOnLoad(bool hasFlag, bool completed)
    { return hasFlag && completed; }
}
