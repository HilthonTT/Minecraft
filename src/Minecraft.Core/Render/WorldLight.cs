using Minecraft.Core.Utilities.Vectors;
using Minecraft.Core.Worlds;
using Minecraft.Core.Worlds.Chunks;
using Minecraft.Core.Worlds.Lighting;
using OpenTK.Mathematics;

namespace Minecraft.Core.Render;

/// <summary>
/// Reads the light falling on a point in the world, for things that are lit as a whole rather than face by face.
/// </summary>
public static class WorldLight
{
    public static Light At(World world, Vector3 position)
    {
        Vector3i blockPos = position.ToBlockPos();

        if (world.IsOutsideBuildHeight(blockPos.Y) ||
            !world.LoadedChunks.TryGetValue(World.GetChunkPosition(blockPos.X, blockPos.Z), out Chunk? chunk))
        {
            return BlockIconMesh.FullDaylight;
        }

        return chunk.LightMap.GetLightColorAt(blockPos.ToChunkLocal(), BlockIconMesh.LightScale);
    }
}
