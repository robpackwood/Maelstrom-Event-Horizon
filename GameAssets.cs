using Godot;

namespace EventHorizon;

internal sealed class GameAssets : IDisposable
{
    private readonly Dictionary<string, Texture2D> textures = new();

    internal static byte[] Read(string path)
    {
        using var stream = typeof(GameAssets).Assembly.GetManifestResourceStream(path)
            ?? throw new FileNotFoundException($"Missing game resource {path}");
        byte[] data = new byte[stream.Length];
        stream.ReadExactly(data);
        return data;
    }

    internal Texture2D Sprite(string name) => Texture("Sprites/" + name);

    internal Texture2D Texture(string path)
    {
        if (textures.TryGetValue(path, out var texture)) return texture;
        using var image = new Image();
        if (image.LoadPngFromBuffer(Read(path)) != Error.Ok)
            throw new InvalidDataException($"Cannot decode {path}");
        image.GenerateMipmaps();
        texture = ImageTexture.CreateFromImage(image);
        textures.Add(path, texture);
        return texture;
    }

    public void Dispose()
    {
        foreach (var texture in textures.Values) texture.Dispose();
        textures.Clear();
    }
}
