using OpenTK.Mathematics;

namespace Minecraft.Core.Shapes;

/// <summary>
/// One cuboid of a mob and where its skin is unfolded on the sheet. A mob faces along positive Z, so its own
/// right hand side is towards negative X.
/// </summary>
/// <param name="Pivot">The point the box turns about when its joint moves, in the same units as its origin.</param>
/// <param name="Mirrored">Wears its skin flipped, so one limb on the sheet can serve both sides of the body.</param>
public readonly record struct SkinBox(
    Vector2i TexOffset,
    Vector3i TexSize,
    Vector3 Origin,
    SkinBoxPose Pose = SkinBoxPose.Upright,
    float Inflate = 0,
    EntityJoint Joint = EntityJoint.Fixed,
    Vector3 Pivot = default,
    bool Mirrored = false)
{
    public Vector3 Size => (Pose == SkinBoxPose.Upright
        ? new Vector3(TexSize.X, TexSize.Y, TexSize.Z)
        : new Vector3(TexSize.X, TexSize.Z, TexSize.Y)) + new Vector3(Inflate * 2.0F);
}
