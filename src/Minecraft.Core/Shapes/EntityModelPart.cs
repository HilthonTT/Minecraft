using OpenTK.Mathematics;

namespace Minecraft.Core.Shapes;

/// <summary>The faces of a model that move together, and the point they turn about.</summary>
public sealed record EntityModelPart(EntityJoint Joint, Vector3 Pivot, BlockFace[] Faces);
