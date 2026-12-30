using Minecraft.Core.Shapes;
using OpenTK.Mathematics;

namespace Minecraft.Core.Render.MeshGenerator;

public sealed class EntityMeshGenerator
{
    private readonly List<float> _vertexPositions = [];
    private readonly List<float> _textureUVs = [];
    private readonly List<float> _illuminations = [];
    private readonly List<float> _normals = [];
    private int _indicesCount;

    private static readonly int[] _triangleCorners = [0, 1, 2, 0, 2, 3];

    public VAOModel GenerateMeshFor(BlockFace[] faces)
    {
        foreach (BlockFace face in faces)
        {
            foreach (int corner in _triangleCorners)
            {
                Vector2 uv = face.TextureCoords[corner];
                _textureUVs.Add(uv.X);
                _textureUVs.Add(uv.Y);

                Vector3 modelSpacePosition = face.Positions[corner];
                _vertexPositions.Add(modelSpacePosition.X);
                _vertexPositions.Add(modelSpacePosition.Y);
                _vertexPositions.Add(modelSpacePosition.Z);

                _illuminations.Add(1.0F);
                Vector3 normal = Vector3.Normalize(face.Normal);
                _normals.Add(normal.X);
                _normals.Add(normal.Y);
                _normals.Add(normal.Z);
            }

            _indicesCount += _triangleCorners.Length;
        }

        var model = new VAOModel(
            [.. _vertexPositions],
            [.. _textureUVs],
            [.. _illuminations],
            [.. _normals],
            _indicesCount);

        ClearData();
        return model;
    }

    private void ClearData()
    {
        _vertexPositions.Clear();
        _textureUVs.Clear();
        _illuminations.Clear();
        _normals.Clear();
        _indicesCount = 0;
    }
}
