using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using Minecraft.Core.Entities;
using Minecraft.Core.Entities.Mobs;
using Minecraft.Core.Textures;
using Minecraft.Core.Utilities;
using OpenTK.Mathematics;

namespace Minecraft.Core.Shapes;

[SupportedOSPlatform("windows")]
public sealed class EntityModelRegistry
{
    private const float HumanoidHeightInUnits = 32;

    private const float SheepHeightInUnits = 22;

    private const float PigHeightInUnits = 16;

    private const float CowHeightInUnits = 25;

    public ReadOnlyDictionary<EntityType, EntityModel> Models { get; }

    public EntityModelRegistry()
    {
        var playerSkin = new Texture(Assets.Path("Resources/steve.png"), 64, 32);
        var zombieSkin = new Texture(Assets.Path("Resources/zombie.png"), 64, 64);
        var sheepSkin = new Texture(Assets.Path("Resources/sheep.png"), 64, 64);
        var pigSkin = new Texture(Assets.Path("Resources/pig.png"), 64, 32);
        var cowSkin = new Texture(Assets.Path("Resources/cow.png"), 64, 64);

        var player = new SkinnedEntityModel(
            playerSkin,
            BuildHumanoid(),
            HumanoidHeightInUnits,
            new Vector3(Constants.PLAYER_WIDTH, Constants.PLAYER_HEIGHT, Constants.PLAYER_LENGTH));

        Models = new ReadOnlyDictionary<EntityType, EntityModel>(new Dictionary<EntityType, EntityModel>
        {
            { EntityType.Player, player },
            {
                EntityType.Dummy,
                new SkinnedEntityModel(playerSkin, BuildHumanoid(), HumanoidHeightInUnits, new Vector3(0.5F, 2.0F, 0.5F))
            },
            {
                EntityType.Zombie,
                new SkinnedEntityModel(
                    zombieSkin,
                    BuildZombie(),
                    HumanoidHeightInUnits,
                    new Vector3(Zombie.BodyWidth, Zombie.BodyHeight, Zombie.BodyLength))
            },
            {
                EntityType.Sheep,
                new SkinnedEntityModel(
                    sheepSkin,
                    BuildSheep(),
                    SheepHeightInUnits,
                    new Vector3(Sheep.BodyWidth, Sheep.BodyHeight, Sheep.BodyLength))
            },
            {
                EntityType.Pig,
                new SkinnedEntityModel(
                    pigSkin,
                    BuildPig(),
                    PigHeightInUnits,
                    new Vector3(Pig.BodyWidth, Pig.BodyHeight, Pig.BodyLength))
            },
            {
                EntityType.Cow,
                new SkinnedEntityModel(
                    cowSkin,
                    BuildCow(),
                    CowHeightInUnits,
                    new Vector3(Cow.BodyWidth, Cow.BodyHeight, Cow.BodyLength))
            },
        });
    }

    private static SkinBox[] BuildHumanoid() =>
    [
        .. BuildHeadAndBody(),
        Arm(isLeft: false, EntityJoint.TrailingArm),
        Arm(isLeft: true, EntityJoint.LeadingArm),
        .. LegPair(z: 0, height: 12, spacing: 2),
    ];

    private static SkinBox[] BuildZombie() =>
    [
        .. BuildHeadAndBody(),
        Arm(isLeft: false, EntityJoint.ReachingArm),
        Arm(isLeft: true, EntityJoint.ReachingArm),
        .. LegPair(z: 0, height: 12, spacing: 2),
    ];

    private static SkinBox[] BuildHeadAndBody() =>
    [
        new(new Vector2i(0, 0), new Vector3i(8, 8, 8), new Vector3(-4, 24, -4)),
        new(new Vector2i(16, 16), new Vector3i(8, 12, 4), new Vector3(-4, 12, -2)),
    ];

    private static SkinBox Arm(bool isLeft, EntityJoint joint) => new(
        new Vector2i(40, 16),
        new Vector3i(4, 12, 4),
        new Vector3(isLeft ? 4 : -8, 12, -2),
        Joint: joint,
        Pivot: new Vector3(isLeft ? 6 : -6, 22, 0),
        Mirrored: isLeft);

    /// <summary>
    /// A left and a right leg swinging against each other. An animal's hind pair is given
    /// <paramref name="leadsWithLeft"/>, so that the legs moving together are the ones diagonally across from
    /// each other.
    /// </summary>
    private static SkinBox[] LegPair(
        float z,
        int height,
        float spacing,
        bool leadsWithLeft = false,
        Vector2i? texOffset = null,
        int? skinHeight = null,
        float inflate = 0F)
    {
        SkinBox Leg(bool isLeft)
        {
            float x = isLeft ? spacing : -spacing;
            int covered = skinHeight ?? height;

            return new SkinBox(
                texOffset ?? new Vector2i(0, 16),
                new Vector3i(4, covered, 4),
                new Vector3(x - 2, height - covered, z - 2),
                Inflate: inflate,
                Joint: isLeft == leadsWithLeft ? EntityJoint.LeadingLeg : EntityJoint.TrailingLeg,
                Pivot: new Vector3(x, height, z),
                Mirrored: isLeft);
        }

        return [Leg(isLeft: false), Leg(isLeft: true)];
    }

    // A shorn sheep with its fleece over the top of it, thick on the body and thinner on the head and legs, so the
    // face looks out of the wool rather than being painted onto it.
    private static SkinBox[] BuildSheep() =>
    [
        new(new Vector2i(0, 0), new Vector3i(6, 6, 8), new Vector3(-3, 16, 6)),
        new(new Vector2i(28, 8), new Vector3i(8, 16, 6), new Vector3(-4, 12, -8), SkinBoxPose.Lying),
        .. LegPair(z: 5, height: 12, spacing: 3),
        .. LegPair(z: -7, height: 12, spacing: 3, leadsWithLeft: true),

        new(new Vector2i(0, 32), new Vector3i(6, 6, 6), new Vector3(-3, 16, 6), Inflate: 0.6F),
        new(new Vector2i(28, 40), new Vector3i(8, 16, 6), new Vector3(-4, 12, -8), SkinBoxPose.Lying, Inflate: 1.75F),
        .. SheepLegWool(z: 5, leadsWithLeft: false),
        .. SheepLegWool(z: -7, leadsWithLeft: true),
    ];

    private static SkinBox[] SheepLegWool(float z, bool leadsWithLeft) =>
        LegPair(z, height: 12, spacing: 3, leadsWithLeft, new Vector2i(0, 48), skinHeight: 6, inflate: 0.5F);

    private static SkinBox[] BuildPig() =>
    [
        new(new Vector2i(0, 0), new Vector3i(8, 8, 8), new Vector3(-4, 8, 6)),
        new(new Vector2i(16, 16), new Vector3i(4, 3, 1), new Vector3(-2, 9, 14)),
        new(new Vector2i(28, 8), new Vector3i(10, 16, 8), new Vector3(-5, 6, -8), SkinBoxPose.Lying),
        .. LegPair(z: 5, height: 6, spacing: 3),
        .. LegPair(z: -7, height: 6, spacing: 3, leadsWithLeft: true),
    ];

    private static SkinBox[] BuildCow() =>
    [
        new(new Vector2i(0, 0), new Vector3i(8, 8, 6), new Vector3(-4, 16, 9)),
        new(new Vector2i(0, 32), new Vector3i(6, 3, 1), new Vector3(-3, 16, 15)),
        new(new Vector2i(22, 0), new Vector3i(1, 3, 1), new Vector3(4, 22, 12), Mirrored: true),
        new(new Vector2i(22, 0), new Vector3i(1, 3, 1), new Vector3(-5, 22, 12)),
        new(new Vector2i(18, 4), new Vector3i(12, 18, 10), new Vector3(-6, 12, -9), SkinBoxPose.Lying),
        new(new Vector2i(52, 0), new Vector3i(4, 6, 1), new Vector3(-2, 11, -9), SkinBoxPose.Lying),
        .. LegPair(z: 7, height: 12, spacing: 4),
        .. LegPair(z: -6, height: 12, spacing: 4, leadsWithLeft: true),
    ];
}
