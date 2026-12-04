using System;

namespace Fulliron.Alchemy
{
    public enum CleanupType
    {
        None,
        WaterBucket,
        CorrectionPapyrus,
        WandBlast,
        TableCleanup
    }

    public enum AnomalyType
    {
        None,
        Fire,
        GravityInversion,
        Golem
    }

    [Flags]
    public enum PlayerEffectFlags
    {
        None = 0,
        VignetteBlur = 1 << 0,
        ColorHallucination = 1 << 1,
        Blur = 1 << 2,
        ChromaticAberration = 1 << 3
    }
}
