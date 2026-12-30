namespace Minecraft.Core.Shapes;

/// <summary>
/// How a part of a mob moves as it walks. Leading and trailing limbs swing against each other, which is what
/// makes a stride out of two legs and a trot out of four.
/// </summary>
public enum EntityJoint
{
    Fixed,
    LeadingLeg,
    TrailingLeg,
    LeadingArm,
    TrailingArm,

    /// <summary>An arm held straight out in front, the way a zombie carries both of its own.</summary>
    ReachingArm,
}
