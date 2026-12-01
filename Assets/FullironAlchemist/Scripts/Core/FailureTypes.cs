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

    public enum BlockTarget
    {
        None,
        Table,
        Area,
        Lab
    }

    [Flags]
    public enum PlayerEffectFlags
    {
        None = 0,
        VignetteBlur = 1 << 0,
        ColorHallucination = 1 << 1
    }
}
