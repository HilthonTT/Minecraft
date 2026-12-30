using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using Minecraft.Core.Entities;
using Minecraft.Core.Render;
using Minecraft.Core.Render.MeshGenerator;
using OpenTK.Mathematics;

namespace Minecraft.Core.Shapes;

public readonly record struct EntityMeshPart(VAOModel Mesh, EntityJoint Joint, Vector3 Pivot);

public readonly record struct EntityMesh(EntityMeshPart[] Parts, int SkinTextureId);

[SupportedOSPlatform("windows")]
public sealed class EntityMeshRegistry
{
    public ReadOnlyDictionary<EntityType, EntityMesh> Models { get; }

    public EntityMeshRegistry()
    {
        var entityModels = new EntityModelRegistry();
        var meshGenerator = new EntityMeshGenerator();

        Dictionary<EntityType, EntityMesh> registry = [];
        foreach ((EntityType type, EntityModel model) in entityModels.Models)
        {
            EntityMeshPart[] parts =
            [
                .. model.Parts.Select(part =>
                    new EntityMeshPart(meshGenerator.GenerateMeshFor(part.Faces), part.Joint, part.Pivot)),
            ];

            registry.Add(type, new EntityMesh(parts, model.Texture.Id));
        }

        Models = new ReadOnlyDictionary<EntityType, EntityMesh>(registry);
    }
}
