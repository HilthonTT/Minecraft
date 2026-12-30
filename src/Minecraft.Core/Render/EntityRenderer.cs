using Minecraft.Core.Entities;
using Minecraft.Core.Entities.Mobs;
using Minecraft.Core.Games;
using Minecraft.Core.Shaders.EntityShader;
using Minecraft.Core.Shapes;
using Minecraft.Core.Worlds;
using Minecraft.Core.Worlds.Lighting;
using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;

namespace Minecraft.Core.Render;

public sealed class EntityRenderer
{
    private const float HurtFlashStrength = 0.35F;

    private readonly Game _game;
    private readonly EntityShader _shader = new();
    private readonly EntityMeshRegistry _meshRegistry = new();

    private readonly Dictionary<int, WalkCycle> _walkCycles = [];

    public EntityRenderer(Game game)
    {
        _game = game;
    }

    public void Update(World world, float deltaTime)
    {
        foreach (int id in _walkCycles.Keys)
        {
            if (!world.LoadedEntities.ContainsKey(id))
            {
                _walkCycles.Remove(id);
            }
        }

        foreach ((int id, Entity entity) in world.LoadedEntities)
        {
            if (!_meshRegistry.Models.ContainsKey(entity.EntityType))
            {
                continue;
            }

            if (!_walkCycles.TryGetValue(id, out WalkCycle? walkCycle))
            {
                walkCycle = new WalkCycle(entity.Position);
                _walkCycles.Add(id, walkCycle);
            }

            walkCycle.Update(entity.Position, deltaTime);
        }
    }

    public void OnWorldUnloaded() => _walkCycles.Clear();

    public void Render(World world, Camera camera, in FogState fog)
    {
        _shader.Start();
        _shader.LoadMatrix(_shader.LocationViewMatrix, camera.CurrentViewMatrix);

        _shader.LoadVector(_shader.LocationCameraPosition, camera.Position);
        _shader.LoadVector(_shader.LocationFogColor, fog.Color);
        _shader.LoadFloat(_shader.LocationFogStart, fog.Start);
        _shader.LoadFloat(_shader.LocationFogEnd, fog.End);
        _shader.LoadVector(_shader.LocationSunColor, world.Environment.GetCurrentSunColor());
        _shader.LoadVector(_shader.LocationAmbientColor, world.Environment.AmbientColor);

        int boundSkinTextureId = -1;

        float loadedHurtFlash = -1F;

        foreach (Entity entity in world.LoadedEntities.Values)
        {
            if (entity.ID == _game.ClientPlayer.ID && !IsClientPlayerBodyVisible(camera))
            {
                continue;
            }

            if (!_meshRegistry.Models.TryGetValue(entity.EntityType, out EntityMesh entityMesh))
            {
                continue;
            }

            if (boundSkinTextureId != entityMesh.SkinTextureId)
            {
                _shader.LoadTexture(_shader.LocationSkinTexture, 0, entityMesh.SkinTextureId);
                boundSkinTextureId = entityMesh.SkinTextureId;
            }

            float hurtFlash = entity is Mob { IsHurt: true } ? HurtFlashStrength : 0F;
            if (loadedHurtFlash != hurtFlash)
            {
                _shader.LoadFloat(_shader.LocationHurtFlash, hurtFlash);
                loadedHurtFlash = hurtFlash;
            }

            LoadLightOn(entity, world);

            Matrix4 entityTransformation = GetEntityTransformation(entity);
            _walkCycles.TryGetValue(entity.ID, out WalkCycle? walkCycle);

            foreach (EntityMeshPart part in entityMesh.Parts)
            {
                float angle = walkCycle?.AngleOf(part.Joint) ?? 0F;

                _shader.LoadMatrix(
                    _shader.LocationTransformationMatrix,
                    Matrix4.CreateTranslation(-part.Pivot) *
                    Matrix4.CreateRotationX(angle) *
                    Matrix4.CreateTranslation(part.Pivot) *
                    entityTransformation);

                part.Mesh.BindVAO();
                GL.DrawArrays(PrimitiveType.Triangles, 0, part.Mesh.IndicesCount);
            }
        }
    }

    private void LoadLightOn(Entity entity, World world)
    {
        Vector3 middle = entity.Position + (new Vector3(entity.Width, entity.Height, entity.Length) / 2F);
        Light light = WorldLight.At(world, middle);

        // A channel runs from 0 to 63 and the shaders read it out of 64, for blocks and for mobs alike.
        const float Range = Light.MaxChannelValue + 1;

        _shader.LoadVector(
            _shader.LocationBlockLight,
            new Vector3(light.GetRedChannel(), light.GetGreenChannel(), light.GetBlueChannel()) / Range);
        _shader.LoadFloat(_shader.LocationSunlight, light.GetSunlight() / Range);
    }

    public void UploadProjectionMatrix(Matrix4 projectionMatrix)
    {
        _shader.Start();
        _shader.LoadMatrix(_shader.LocationProjectionMatrix, projectionMatrix);
        _shader.Stop();
    }

    public void CleanUp() => _shader.CleanUp();

    private bool IsClientPlayerBodyVisible(Camera camera)
    {
        return _game.ClientPlayer.IsBodyVisible || camera != _game.ClientPlayer.Camera;
    }

    private static Matrix4 GetEntityTransformation(Entity entity)
    {
        var pivot = new Vector3(entity.Width / 2.0F, 0, entity.Length / 2.0F);

        return Matrix4.CreateTranslation(-pivot) *
               Matrix4.CreateRotationY(entity.Yaw) *
               Matrix4.CreateTranslation(entity.Position + pivot);
    }
}
