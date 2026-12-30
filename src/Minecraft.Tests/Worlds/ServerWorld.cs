using System.Reflection;
using System.Runtime.CompilerServices;
using Minecraft.Core.Games;
using Minecraft.Core.Network;
using Minecraft.Core.Worlds;
using Minecraft.Core.Worlds.Storage;

namespace Minecraft.Tests.Worlds;

/// <summary>
/// A real server world over a throwaway save, with nobody connected to it. The game it belongs to is never
/// constructed, since that would open a window; all the world asks of it is who to tell about a change.
/// </summary>
internal sealed class ServerWorld : IDisposable
{
    private const float TickSeconds = 0.05F;

    private readonly string _directory = Directory.CreateTempSubdirectory("minecraft-tests-").FullName;
    private readonly WorldStorage _storage;

    public ServerWorld()
    {
        var game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
        typeof(Game)
            .GetProperty(nameof(Game.Server), BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(game, new Server(game, isOpenToPublic: false));

        _storage = new WorldStorage(_directory, "world");
        World = new WorldServer(game, _storage, seed: 1, GameMode.Survival);
    }

    public WorldServer World { get; }

    public void Run(int ticks)
    {
        for (int tick = 0; tick < ticks; tick++)
        {
            World.Update(TickSeconds);
        }
    }

    public void Dispose()
    {
        World.Shutdown();
        _storage.Dispose();
        Directory.Delete(_directory, recursive: true);
    }
}
