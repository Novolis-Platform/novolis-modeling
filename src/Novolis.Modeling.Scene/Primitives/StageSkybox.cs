namespace Novolis.Modeling;

/// <summary>Built-in stage skyboxes. <c>space</c> is a star field; a file path is an equirectangular image.</summary>
public static class StageSkybox
{
    public const string Space = "space";
    public const string Studio = "studio";

    public static bool IsStudio(string? skybox) =>
        string.Equals(skybox?.Trim(), Studio, StringComparison.OrdinalIgnoreCase);

    public static bool IsSpace(string? skybox) =>
        string.IsNullOrWhiteSpace(skybox)
        || string.Equals(skybox.Trim(), Space, StringComparison.OrdinalIgnoreCase);

    public static bool IsFile(string? skybox) =>
        !string.IsNullOrWhiteSpace(skybox) && File.Exists(skybox.Trim());

    static byte[]? _space;
    static int _spaceWidth;
    static int _spaceHeight;

    /// <summary>Deterministic equirectangular space sky, RGBA8, V up.</summary>
    public static byte[] CreateSpace(int width = 2048, int height = 1024)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (_space is not null && _spaceWidth == width && _spaceHeight == height)
            return _space;
        var pixels = new byte[checked(width * height * 4)];
        FillField(pixels, width, height);
        ScatterStars(pixels, width, height);
        _space = pixels;
        _spaceWidth = width;
        _spaceHeight = height;
        return pixels;
    }

    static void FillField(byte[] pixels, int width, int height)
    {
        for (var y = 0; y < height; y++)
        {
            var v = (y + 0.5f) / height;
            var lat = (v - 0.5f) * MathF.PI;
            var cy = MathF.Sin(lat);
            var ring = MathF.Cos(lat);
            for (var x = 0; x < width; x++)
            {
                var u = (x + 0.5f) / width;
                var lon = (u - 0.5f) * MathF.Tau;
                var dirX = ring * MathF.Cos(lon);
                var dirZ = ring * MathF.Sin(lon);
                var band = MathF.Exp(-MathF.Pow((dirX * 0.18f + cy * 0.92f + dirZ * 0.34f) * 3.4f, 2f));
                var nebula = Hash(x / 18, y / 14, 3) * 0.045f + Hash(x / 41, y / 29, 9) * 0.03f;
                Write(pixels, width, x, y, 0.012f + band * 0.055f + nebula * 0.35f, 0.016f + band * 0.048f + nebula * 0.28f, 0.038f + band * 0.09f + nebula * 0.55f);
            }
        }
    }

    static void ScatterStars(byte[] pixels, int width, int height)
    {
        var rng = new Random(17);
        for (var i = 0; i < 4200; i++)
        {
            var z = rng.NextSingle() * 2f - 1f;
            var a = rng.NextSingle() * MathF.Tau;
            var rad = MathF.Sqrt(MathF.Max(0f, 1f - z * z));
            Splat(pixels, width, height, rad * MathF.Cos(a), z, rad * MathF.Sin(a), 0.35f + rng.NextSingle() * 0.65f, rng.NextSingle() > 0.92f);
        }

        for (var i = 0; i < 1800; i++)
        {
            var along = rng.NextSingle() * MathF.Tau;
            var lift = (rng.NextSingle() - 0.5f) * 0.28f;
            var dirX = MathF.Cos(along);
            var dirZ = MathF.Sin(along) * 0.86f;
            var dirY = lift + dirX * 0.18f;
            var len = MathF.Sqrt(dirX * dirX + dirY * dirY + dirZ * dirZ);
            Splat(pixels, width, height, dirX / len, dirY / len, dirZ / len, 0.22f + rng.NextSingle() * 0.4f, false);
        }
    }

    static void Splat(byte[] pixels, int width, int height, float x, float y, float z, float brightness, bool warm)
    {
        var u = MathF.Atan2(z, x) / MathF.Tau + 0.5f;
        var v = MathF.Asin(System.Math.Clamp(y, -1f, 1f)) / MathF.PI + 0.5f;
        var px = (int)(u * width);
        var py = (int)(v * height);
        var tintR = warm ? 1f : 0.82f + brightness * 0.18f;
        var tintG = warm ? 0.86f : 0.88f;
        var tintB = warm ? 0.72f : 1f;
        for (var oy = -1; oy <= 1; oy++)
        {
            for (var ox = -1; ox <= 1; ox++)
            {
                var sx = (px + ox + width) % width;
                var sy = System.Math.Clamp(py + oy, 0, height - 1);
                var falloff = ox == 0 && oy == 0 ? 1f : 0.28f;
                Add(pixels, width, sx, sy, brightness * falloff * tintR, brightness * falloff * tintG, brightness * falloff * tintB);
            }
        }
    }

    static void Write(byte[] pixels, int width, int x, int y, float r, float g, float b)
    {
        var i = (y * width + x) * 4;
        pixels[i] = ToByte(r);
        pixels[i + 1] = ToByte(g);
        pixels[i + 2] = ToByte(b);
        pixels[i + 3] = 255;
    }

    static void Add(byte[] pixels, int width, int x, int y, float r, float g, float b)
    {
        var i = (y * width + x) * 4;
        pixels[i] = ToByte(pixels[i] / 255f + r);
        pixels[i + 1] = ToByte(pixels[i + 1] / 255f + g);
        pixels[i + 2] = ToByte(pixels[i + 2] / 255f + b);
    }

    static byte ToByte(float value) => (byte)System.Math.Clamp((int)MathF.Round(value * 255f), 0, 255);

    static float Hash(int x, int y, int seed)
    {
        var n = (x * 374761393 + y * 668265263 + seed * 1274126177) & 0x7fffffff;
        n = (n ^ (n >> 13)) * 1274126177;
        return (n & 0xffff) / 65535f;
    }
}
