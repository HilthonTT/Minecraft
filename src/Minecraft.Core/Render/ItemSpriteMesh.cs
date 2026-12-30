using Minecraft.Core.Shapes;
using Minecraft.Core.Textures;
using Minecraft.Core.Worlds.Lighting;
using OpenTK.Mathematics;

namespace Minecraft.Core.Render;

/// <summary>
/// Turns an item's picture into something with a thickness: the picture on the front and the back, and a rim one
/// pixel deep following its outline, coloured by the pixel each piece of it belongs to.
/// </summary>
public static class ItemSpriteMesh
{
    private const float HalfThickness = 0.5F / 16F;

    private const int VerticesPerQuad = 6;

    private const uint FaceBrightness = 56;
    private const uint TopBrightness = 60;
    private const uint SideBrightness = 42;
    private const uint BottomBrightness = 34;

    private static readonly int[] _corners = [0, 1, 2, 0, 2, 3];

    public static VAOModel Build(TextureAtlas itemAtlas, OpacityMask opacity, Vector2 iconCell, Light light) =>
        new(BuildLayout(itemAtlas, opacity, iconCell, light));

    public static ChunkBufferLayout BuildLayout(
        TextureAtlas itemAtlas,
        OpacityMask opacity,
        Vector2 iconCell,
        Light light)
    {
        int pixels = opacity.Width / ItemAtlas.CellsPerRow;
        List<(int X, int Y, Vector2i Side)> rim = FindRim(opacity, iconCell, pixels);

        int vertexCount = (rim.Count + 2) * VerticesPerQuad;
        var layout = new ChunkBufferLayout
        {
            VertexPositions = new float[vertexCount * 3],
            VertexNormals = new float[vertexCount * 3],
            VertexUVs = new float[vertexCount * 2],
            VertexLights = new uint[vertexCount],
            IndicesCount = vertexCount,
        };

        Vector2[] uvs = itemAtlas.GetTextureCoords(iconCell);

        AddQuad(
            ref layout,
            [
                new(0.5F, -0.5F, HalfThickness),
                new(-0.5F, -0.5F, HalfThickness),
                new(-0.5F, 0.5F, HalfThickness),
                new(0.5F, 0.5F, HalfThickness),
            ],
            uvs,
            Vector3.UnitZ,
            light);

        AddQuad(
            ref layout,
            [
                new(0.5F, -0.5F, -HalfThickness),
                new(-0.5F, -0.5F, -HalfThickness),
                new(-0.5F, 0.5F, -HalfThickness),
                new(0.5F, 0.5F, -HalfThickness),
            ],
            uvs,
            -Vector3.UnitZ,
            light);

        foreach ((int x, int y, Vector2i side) in rim)
        {
            // The middle of the pixel at all four corners, so the piece is that one colour from end to end.
            Vector2 uv = itemAtlas.GetTextureCoord(iconCell, (x + 0.5F) / pixels, (y + 0.5F) / pixels);
            AddQuad(ref layout, RimCorners(x, y, side, pixels), [uv, uv, uv, uv], new Vector3(side.X, side.Y, 0F), light);
        }

        return layout;
    }

    // Sides are given with up as positive, although the picture's own rows count downwards.
    private static List<(int X, int Y, Vector2i Side)> FindRim(OpacityMask opacity, Vector2 iconCell, int pixels)
    {
        int left = (int)iconCell.X * pixels;
        int top = (int)iconCell.Y * pixels;

        bool IsSolid(int x, int y) =>
            x >= 0 && y >= 0 && x < pixels && y < pixels && opacity.IsOpaque(left + x, top + y);

        List<(int X, int Y, Vector2i Side)> rim = [];
        ReadOnlySpan<Vector2i> sides = [new(1, 0), new(-1, 0), new(0, 1), new(0, -1)];

        for (int y = 0; y < pixels; y++)
        {
            for (int x = 0; x < pixels; x++)
            {
                if (!IsSolid(x, y))
                {
                    continue;
                }

                foreach (Vector2i side in sides)
                {
                    if (!IsSolid(x + side.X, y - side.Y))
                    {
                        rim.Add((x, y, side));
                    }
                }
            }
        }

        return rim;
    }

    private static Vector3[] RimCorners(int x, int y, Vector2i side, int pixels)
    {
        float half = 0.5F / pixels;
        var middle = new Vector2(((x + 0.5F) / pixels) - 0.5F, 0.5F - ((y + 0.5F) / pixels));

        Vector2 edge = middle + (new Vector2(side.X, side.Y) * half);
        Vector2 along = new Vector2(side.Y, side.X) * half;

        return
        [
            new(edge.X - along.X, edge.Y - along.Y, -HalfThickness),
            new(edge.X + along.X, edge.Y + along.Y, -HalfThickness),
            new(edge.X + along.X, edge.Y + along.Y, HalfThickness),
            new(edge.X - along.X, edge.Y - along.Y, HalfThickness),
        ];
    }

    private static void AddQuad(
        ref ChunkBufferLayout layout,
        Vector3[] corners,
        Vector2[] uvs,
        Vector3 normal,
        Light light)
    {
        // Wound to face the way the normal points, whichever order the corners came in.
        Vector3 facing = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]);
        bool reversed = Vector3.Dot(facing, normal) < 0F;

        light.SetBrightness(BrightnessFor(normal));
        uint packedLight = light.GetStorage();

        for (int i = 0; i < _corners.Length; i++)
        {
            int corner = _corners[reversed ? _corners.Length - 1 - i : i];

            layout.VertexPositions[layout.PositionsPointer++] = corners[corner].X;
            layout.VertexPositions[layout.PositionsPointer++] = corners[corner].Y;
            layout.VertexPositions[layout.PositionsPointer++] = corners[corner].Z;

            layout.VertexNormals[layout.NormalsPointer++] = normal.X;
            layout.VertexNormals[layout.NormalsPointer++] = normal.Y;
            layout.VertexNormals[layout.NormalsPointer++] = normal.Z;

            layout.VertexUVs[layout.UVsPointer++] = uvs[corner].X;
            layout.VertexUVs[layout.UVsPointer++] = uvs[corner].Y;

            layout.VertexLights[layout.LightsPointer++] = packedLight;
        }
    }

    private static uint BrightnessFor(Vector3 normal) => normal switch
    {
        { Y: > 0F } => TopBrightness,
        { Y: < 0F } => BottomBrightness,
        { Z: 0F } => SideBrightness,
        _ => FaceBrightness,
    };
}
