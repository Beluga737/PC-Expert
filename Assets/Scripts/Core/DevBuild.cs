namespace PCExpert
{
    /// <summary>
    /// Compile-time switch for the developer build (PC_EXPERT_DEV scripting define, set by BuildAndroid.PerformDevBuild).
    /// The regular player build keeps the normal economy; the dev build starts with a large cash reserve.
    /// </summary>
    public static class DevBuild
    {
#if PC_EXPERT_DEV
        public const bool Enabled = true;
#else
        public const bool Enabled = false;
#endif
        public const int StartCash = 1000000;
    }
}
