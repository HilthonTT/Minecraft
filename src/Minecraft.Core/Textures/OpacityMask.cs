using System.Drawing;
using System.Runtime.Versioning;

namespace Minecraft.Core.Textures;

/// <summary>
/// Which pixels of a texture are solid. The picture itself goes to the graphics card and is not kept, so anything
/// that needs to know the outline of a sprite reads it from here.
/// </summary>
public sealed class OpacityMask
{
    private const int OpaqueAlpha = 128;

    private readonly bool[,] _opaque;

    public OpacityMask(bool[,] opaque)
    {
        _opaque = opaque;
    }

    /// <summary>How many pixels the texture is across.</summary>
    public int Width => _opaque.GetLength(0);

    public bool IsOpaque(int x, int y) => _opaque[x, y];

    [SupportedOSPlatform("windows")]
    public static OpacityMask FromFile(string filePath)
    {
        using var image = new Bitmap(filePath);
        var opaque = new bool[image.Width, image.Height];

        for (int x = 0; x < image.Width; x++)
        {
            for (int y = 0; y < image.Height; y++)
            {
                opaque[x, y] = image.GetPixel(x, y).A >= OpaqueAlpha;
            }
        }

        return new OpacityMask(opaque);
    }
}
