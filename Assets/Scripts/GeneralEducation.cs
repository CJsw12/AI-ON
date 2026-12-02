// The common class is an interlude, not one of the twelve scored story slots.
public static class GeneralEducation
{
    public static bool ShouldStart(int chapter, int stage, bool completed)
    { return chapter == 4 && stage == 1 && !completed; }

    public static bool ShouldStartSign(int chapter, int stage, bool completed)
    { return chapter == 2 && stage == 1 && !completed; }

    public static bool CompletedOnLoad(bool hasFlag, bool completed)
    { return hasFlag && completed; }
}
