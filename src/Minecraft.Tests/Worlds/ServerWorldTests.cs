using Minecraft.Core;
using Minecraft.Core.Entities;
using Minecraft.Core.Entities.Mobs;
using Minecraft.Core.Inventories;
using Minecraft.Core.Worlds;
using Minecraft.Core.Worlds.Blocks;
using Minecraft.Core.Worlds.Chunks;
using OpenTK.Mathematics;

namespace Minecraft.Tests.Worlds;

[Collection(RegistryCollection.Name)]
public sealed class ServerWorldTests : IDisposable
{
    private const int HighUp = Constants.MAX_BUILD_HEIGHT - 20;

    private readonly ServerWorld _server = new();

    private WorldServer World => _server.World;

    public void Dispose() => _server.Dispose();

    // Somewhere in the open sky over the middle of a loaded chunk, so nothing generated is in the way.
    private Vector3i InTheSky()
    {
        Chunk chunk = World.LoadedChunks.Values.First();
        return new Vector3i((chunk.GridX * 16) + 8, HighUp, (chunk.GridZ * 16) + 8);
    }

    [Fact]
    public void BreakingABlockTwiceBeforeItGoesDropsItOnce()
    {
        Vector3i blockPos = InTheSky();
        World.QueueToAddBlockAt(blockPos, BlockRegistry.GetState(BlockRegistry.Stone));
        _server.Run(1);

        ItemStack[] drops = [new(BlockRegistry.Cobblestone, 1)];
        Assert.True(World.DropWhenRemoved(blockPos, drops));
        World.QueueToRemoveBlockAt(blockPos);
        Assert.False(World.DropWhenRemoved(blockPos, drops));
        World.QueueToRemoveBlockAt(blockPos);
        _server.Run(1);

        Assert.Single(World.LoadedEntities.Values.OfType<DroppedItem>());
    }

    [Fact]
    public void FallingWaterStaysAColumnUntilItLands()
    {
        Vector3i floor = InTheSky();
        for (int x = -3; x <= 3; x++)
        {
            for (int z = -3; z <= 3; z++)
            {
                World.QueueToAddBlockAt(floor + new Vector3i(x, 0, z), BlockRegistry.GetState(BlockRegistry.Stone));
            }
        }

        World.QueueToAddBlockAt(floor + new Vector3i(0, 6, 0), BlockRegistry.GetState(BlockRegistry.WaterFalling));
        World.QueueToAddBlockAt(floor + new Vector3i(0, 7, 0), BlockRegistry.GetState(BlockRegistry.Water));
        // Boxed in, so the spring itself has only one way to go.
        foreach (Vector3i side in new Vector3i[] { new(1, 7, 0), new(-1, 7, 0), new(0, 7, 1), new(0, 7, -1) })
        {
            World.QueueToAddBlockAt(floor + side, BlockRegistry.GetState(BlockRegistry.Stone));
        }

        _server.Run(100);

        for (int y = 2; y <= 6; y++)
        {
            Assert.Equal(BlockRegistry.WaterFalling, World.GetBlockAt(floor + new Vector3i(0, y, 0)).GetBlock());
            Assert.Equal(BlockRegistry.Air, World.GetBlockAt(floor + new Vector3i(1, y, 0)).GetBlock());
        }

        Assert.Equal(BlockRegistry.WaterFlowing1, World.GetBlockAt(floor + new Vector3i(1, 1, 0)).GetBlock());
    }

    [Fact]
    public void NothingFallsWhileTheGroundUnderItIsNotLoaded()
    {
        var far = new Vector3(100_000, 80, 100_000);
        var item = new DroppedItem(World.GenerateEntityId(), World, far, new ItemStack(BlockRegistry.Stone, 1));
        var pig = new Pig(World.GenerateEntityId(), World, far);

        // Moved by hand rather than by the world, which would clear away a mob this far from everybody.
        for (int step = 0; step < 40; step++)
        {
            item.Update(0.05F, World);
            pig.Update(0.05F, World);
        }

        Assert.Equal(far, item.Position);
        Assert.Equal(far, pig.Position);
    }

    [Fact]
    public void ThingsStillFallOverLoadedGround()
    {
        Vector3i start = InTheSky();
        var position = new Vector3(start.X, start.Y, start.Z);
        var item = new DroppedItem(World.GenerateEntityId(), World, position, new ItemStack(BlockRegistry.Stone, 1));

        for (int step = 0; step < 20; step++)
        {
            item.Update(0.05F, World);
        }

        Assert.True(item.Position.Y < position.Y - 1F);
    }
}
