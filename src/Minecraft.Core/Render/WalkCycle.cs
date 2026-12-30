using Minecraft.Core.Shapes;
using OpenTK.Mathematics;

namespace Minecraft.Core.Render;

/// <summary>
/// Where an entity is in its stride. It is worked out from how far the entity has been seen to move, so that feet
/// keep pace with the ground and nothing about walking has to be sent over the network.
/// </summary>
public sealed class WalkCycle
{
    private const float RadiansPerBlock = 2.66F;

    private const float FullStrideSpeed = 5F;

    private const float LegSwing = 1.2F;
    private const float ArmSwing = 0.85F;

    private const float ReachingArmAngle = -MathHelper.PiOver2;

    // How quickly a stride grows and dies away, so stopping lets the legs settle instead of snapping straight.
    private const float Responsiveness = 10F;

    private const float TeleportDistance = 4F;

    private const float IdleSway = 0.05F;
    private const float IdleSwaySpeed = 1.3F;

    private Vector3 _lastPosition;
    private float _stride;
    private float _strength;
    private float _seconds;

    public WalkCycle(Vector3 position)
    {
        _lastPosition = position;
    }

    public void Update(Vector3 position, float deltaTime)
    {
        if (deltaTime <= 0F)
        {
            return;
        }

        float moved = (position.Xz - _lastPosition.Xz).Length;
        _lastPosition = position;
        _seconds += deltaTime;

        if (moved > TeleportDistance)
        {
            moved = 0F;
        }

        float wanted = MathF.Min(moved / deltaTime / FullStrideSpeed, 1F);
        _strength += (wanted - _strength) * (1F - MathF.Exp(-Responsiveness * deltaTime));
        _stride = (_stride + (moved * RadiansPerBlock)) % MathF.Tau;
    }

    /// <summary>How far a joint is turned about the X axis. Positive swings a hanging limb backwards.</summary>
    public float AngleOf(EntityJoint joint)
    {
        float swing = MathF.Cos(_stride) * _strength;
        float sway = MathF.Sin(_seconds * IdleSwaySpeed) * IdleSway;

        return joint switch
        {
            EntityJoint.LeadingLeg => swing * LegSwing,
            EntityJoint.TrailingLeg => -swing * LegSwing,
            EntityJoint.LeadingArm => (swing * ArmSwing) + sway,
            EntityJoint.TrailingArm => (-swing * ArmSwing) - sway,
            EntityJoint.ReachingArm => ReachingArmAngle + sway,
            _ => 0F,
        };
    }
}
