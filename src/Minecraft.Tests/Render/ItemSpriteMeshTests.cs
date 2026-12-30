using Minecraft.Core.Render;
using Minecraft.Core.Shapes;
using Minecraft.Core.Textures;
using OpenTK.Mathematics;

namespace Minecraft.Tests.Render;

public sealed class ItemSpriteMeshTests
{
    private const int VerticesPerQuad = 6;

    private static ChunkBufferLayout Build(params (int X, int Y)[] opaquePixels)
    {
        var opaque = new bool[ItemAtlas.SizeInPixels, ItemAtlas.SizeInPixels];
        foreach ((int x, int y) in opaquePixels)
        {
            opaque[ItemAtlas.CellSizeInPixels + x, y] = true;
        }

        var atlas = new TextureAtlas(0, ItemAtlas.SizeInPixels, ItemAtlas.CellSizeInPixels);
        return ItemSpriteMesh.BuildLayout(atlas, new OpacityMask(opaque), new Vector2(1, 0), default);
    }

    private static int QuadsIn(ChunkBufferLayout layout) => layout.IndicesCount / VerticesPerQuad;

    [Fact]
    public void ALonePixelGetsARimOnEverySide()
    {
        Assert.Equal(2 + 4, QuadsIn(Build((5, 5))));
    }

    [Fact]
    public void NoRimIsBuiltBetweenPixelsThatTouch()
    {
        Assert.Equal(2 + 6, QuadsIn(Build((5, 5), (6, 5))));
    }

    [Fact]
    public void APixelAtTheEdgeOfItsCellIsClosedOff()
    {
        Assert.Equal(2 + 4, QuadsIn(Build((0, 0))));
        Assert.Equal(2 + 4, QuadsIn(Build((15, 15))));
    }

    [Fact]
    public void EveryFaceIsWoundTowardsItsNormal()
    {
        ChunkBufferLayout layout = Build((3, 4), (4, 4), (4, 5));

        for (int vertex = 0; vertex < layout.IndicesCount; vertex += 3)
        {
            Vector3 a = Read(layout.VertexPositions, vertex);
            Vector3 b = Read(layout.VertexPositions, vertex + 1);
            Vector3 c = Read(layout.VertexPositions, vertex + 2);

            Assert.True(Vector3.Dot(Vector3.Cross(b - a, c - a), Read(layout.VertexNormals, vertex)) > 0F);
        }
    }

    private static Vector3 Read(float[] values, int vertex) =>
        new(values[vertex * 3], values[(vertex * 3) + 1], values[(vertex * 3) + 2]);
}
