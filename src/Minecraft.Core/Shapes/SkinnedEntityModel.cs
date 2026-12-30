using Minecraft.Core.Textures;
using OpenTK.Mathematics;

namespace Minecraft.Core.Shapes;

public sealed class SkinnedEntityModel : EntityModel
{
    // The corners of each side of a unit cube, anticlockwise as seen from outside it.
    private static readonly Vector3[][] _sides =
    [
        [new(1, 0, 0), new(0, 0, 0), new(0, 1, 0), new(1, 1, 0)],
        [new(1, 0, 1), new(1, 0, 0), new(1, 1, 0), new(1, 1, 1)],
        [new(0, 0, 1), new(1, 0, 1), new(1, 1, 1), new(0, 1, 1)],
        [new(0, 0, 0), new(0, 0, 1), new(0, 1, 1), new(0, 1, 0)],
        [new(0, 1, 1), new(1, 1, 1), new(1, 1, 0), new(0, 1, 0)],
        [new(0, 0, 0), new(1, 0, 0), new(1, 0, 1), new(0, 0, 1)],
    ];

    public SkinnedEntityModel(Texture skin, SkinBox[] boxes, float modelHeightInUnits, Vector3 entitySize)
        : base(skin)
    {
        float scale = entitySize.Y / modelHeightInUnits;

        var modelOrigin = new Vector3(entitySize.X / 2.0F, 0, entitySize.Z / 2.0F);

        Parts =
        [
            .. boxes
                .GroupBy(box => (box.Joint, box.Pivot))
                .Select(part => new EntityModelPart(
                    part.Key.Joint,
                    modelOrigin + (part.Key.Pivot * scale),
                    [.. part.SelectMany(box => BuildFaces(box, scale, modelOrigin))])),
        ];
    }

    private IEnumerable<BlockFace> BuildFaces(SkinBox box, float scale, Vector3 modelOrigin)
    {
        Vector3 min = modelOrigin + ((box.Origin - new Vector3(box.Inflate)) * scale);
        Vector3 size = box.Size * scale;

        foreach (Vector3[] side in _sides)
        {
            Vector3 middle = StandUp((side[0] + side[2]) / 2F, box.Pose);

            yield return new BlockFace(
                [.. side.Select(corner => min + (corner * size))],
                [.. side.Select(corner => ToUV(box, middle, StandUp(corner, box.Pose)))]);
        }
    }

    // A body lying along the ground wears its skin as though it had been tipped onto its front, so its corners are
    // looked up where they were before it was tipped.
    private static Vector3 StandUp(Vector3 corner, SkinBoxPose pose) =>
        pose == SkinBoxPose.Upright ? corner : new Vector3(corner.X, corner.Z, 1F - corner.Y);

    /// <summary>
    /// Finds a corner on the sheet. A box is unfolded into a strip of its right side, front, left side and back,
    /// with the top and the bottom above the middle of it.
    /// </summary>
    private Vector2 ToUV(SkinBox box, Vector3 sideMiddle, Vector3 corner)
    {
        const float Inset = 0.01F;

        if (box.Mirrored)
        {
            sideMiddle.X = 1F - sideMiddle.X;
            corner.X = 1F - corner.X;
        }

        (int width, int height, int depth) = (box.TexSize.X, box.TexSize.Y, box.TexSize.Z);

        (int left, int top, int across, int down, float u, float v) = sideMiddle switch
        {
            { Y: 1F } => (depth, 0, width, depth, corner.X, corner.Z),
            { Y: 0F } => (depth + width, 0, width, depth, corner.X, corner.Z),
            { X: 0F } => (0, depth, depth, height, corner.Z, 1F - corner.Y),
            { X: 1F } => (depth + width, depth, depth, height, 1F - corner.Z, 1F - corner.Y),
            { Z: 1F } => (depth, depth, width, height, corner.X, 1F - corner.Y),
            _ => (depth + width + depth, depth, width, height, 1F - corner.X, 1F - corner.Y),
        };

        return new Vector2(
            (box.TexOffset.X + left + MathHelper.Lerp(Inset, across - Inset, u)) / Texture.PixelWidth,
            (box.TexOffset.Y + top + MathHelper.Lerp(Inset, down - Inset, v)) / Texture.PixelHeight);
    }
}
