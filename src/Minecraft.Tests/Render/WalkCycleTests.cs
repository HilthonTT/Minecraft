using Minecraft.Core.Render;
using Minecraft.Core.Shapes;
using OpenTK.Mathematics;

namespace Minecraft.Tests.Render;

public sealed class WalkCycleTests
{
    private const float FrameSeconds = 1F / 60F;

    private static float WidestLegSwing(WalkCycle walk, Vector3 from, Vector3 step, int frames)
    {
        float widest = 0F;
        for (int frame = 1; frame <= frames; frame++)
        {
            walk.Update(from + (step * frame), FrameSeconds);
            widest = MathF.Max(widest, MathF.Abs(walk.AngleOf(EntityJoint.LeadingLeg)));
        }

        return widest;
    }

    [Fact]
    public void LegsHangStraightWhileStandingStill()
    {
        var walk = new WalkCycle(Vector3.Zero);

        Assert.Equal(0F, WidestLegSwing(walk, Vector3.Zero, Vector3.Zero, 60));
    }

    [Fact]
    public void LegsSwingAgainstEachOtherWhileWalkingAndSettleAfterwards()
    {
        var walk = new WalkCycle(Vector3.Zero);
        var step = new Vector3(0.05F, 0, 0);

        Assert.True(WidestLegSwing(walk, Vector3.Zero, step, 60) > 0.4F);
        Assert.Equal(-walk.AngleOf(EntityJoint.LeadingLeg), walk.AngleOf(EntityJoint.TrailingLeg), 4);

        WidestLegSwing(walk, step * 60, Vector3.Zero, 120);
        Assert.Equal(0F, walk.AngleOf(EntityJoint.LeadingLeg), 2);
    }

    [Fact]
    public void FallingOrBeingMovedAcrossTheWorldIsNotWalking()
    {
        var walk = new WalkCycle(Vector3.Zero);

        Assert.Equal(0F, WidestLegSwing(walk, Vector3.Zero, new Vector3(0, -0.5F, 0), 30));

        walk.Update(new Vector3(500, 0, 500), FrameSeconds);
        Assert.Equal(0F, walk.AngleOf(EntityJoint.LeadingLeg));
    }

    [Fact]
    public void AZombieReachesForwardWhetherItIsWalkingOrNot()
    {
        var walk = new WalkCycle(Vector3.Zero);
        Assert.Equal(-MathHelper.PiOver2, walk.AngleOf(EntityJoint.ReachingArm), 3);

        WidestLegSwing(walk, Vector3.Zero, new Vector3(0.05F, 0, 0), 60);
        Assert.InRange(walk.AngleOf(EntityJoint.ReachingArm), -1.7F, -1.4F);
    }
}
