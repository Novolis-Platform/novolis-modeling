namespace Novolis.Modeling;

/// <summary>Resolves the scene program at a time and composites multicam frames.</summary>
public static class StageProgramResolver
{
    public const string Single = "single";
    public const string Stack = "stack";
    public const string Grid = "grid";

    public readonly record struct StageFrame(IReadOnlyList<CameraNode> Cameras, string Layout);

    /// <summary>1 camera is a full frame; 2 or 3 stack vertically; 4 or more become 2×2.</summary>
    public static string LayoutFor(int cameraCount) => cameraCount switch
    {
        <= 1 => Single,
        2 or 3 => Stack,
        _ => Grid,
    };

    public static StageFrame Resolve(SceneDocument document, float time)
    {
        ArgumentNullException.ThrowIfNull(document);
        var shot = CurrentShot(document, time);
        var cameras = new List<CameraNode>();
        if (shot is not null)
        {
            foreach (var id in shot.CameraIds)
            {
                if (document.Find(id) is CameraNode camera && document.IsEffectivelyVisible(camera))
                    cameras.Add(camera);
            }
        }

        if (cameras.Count == 0 && document.ActiveCameraId is { } active && document.Find(active) is CameraNode fallback)
            cameras.Add(fallback);
        if (cameras.Count == 0)
        {
            var first = document.Nodes.OfType<CameraNode>().FirstOrDefault();
            if (first is not null)
                cameras.Add(first);
        }

        if (cameras.Count > 4)
            cameras = cameras.Take(4).ToList();

        var layout = string.IsNullOrWhiteSpace(shot?.Layout)
            ? LayoutFor(cameras.Count)
            : shot!.Layout!.Trim().ToLowerInvariant();
        if (layout is not (Single or Stack or Grid))
            layout = LayoutFor(cameras.Count);
        if (cameras.Count <= 1)
            layout = Single;
        return new StageFrame(cameras, layout);
    }

    public static StageShot? CurrentShot(SceneDocument document, float time)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Program?.Shots is not { Count: > 0 } shots)
            return null;
        return shots
            .Where(shot => shot.Time <= time + 1e-4f)
            .OrderBy(shot => shot.Time)
            .LastOrDefault();
    }

    public static (int X, int Y, int Width, int Height)[] Tiles(int width, int height, int count, string layout)
    {
        width = System.Math.Max(1, width);
        height = System.Math.Max(1, height);
        count = System.Math.Clamp(count, 1, 4);
        layout = string.IsNullOrWhiteSpace(layout) ? LayoutFor(count) : layout.Trim().ToLowerInvariant();
        if (count <= 1 || layout == Single)
            return [(0, 0, width, height)];

        if (layout == Stack || count is 2 or 3)
        {
            var tiles = new (int X, int Y, int Width, int Height)[count];
            var row = height / count;
            for (var i = 0; i < count; i++)
            {
                var y = i * row;
                var h = i == count - 1 ? height - y : row;
                tiles[i] = (0, y, width, h);
            }

            return tiles;
        }

        var halfW = width / 2;
        var halfH = height / 2;
        return
        [
            (0, 0, halfW, halfH),
            (halfW, 0, width - halfW, halfH),
            (0, halfH, halfW, height - halfH),
            (halfW, halfH, width - halfW, height - halfH),
        ];
    }

    public static byte[] Composite(
        IReadOnlyList<byte[]> tiles,
        IReadOnlyList<(int Width, int Height)> sizes,
        int width,
        int height,
        string layout)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        ArgumentNullException.ThrowIfNull(sizes);
        if (tiles.Count == 0 || tiles.Count != sizes.Count)
            throw new ArgumentException("Each camera tile needs pixels and a size.");

        width = System.Math.Max(1, width);
        height = System.Math.Max(1, height);
        var dest = new byte[width * height * 4];
        var rects = Tiles(width, height, tiles.Count, layout);
        for (var i = 0; i < tiles.Count && i < rects.Length; i++)
            Blit(dest, width, height, tiles[i], sizes[i].Width, sizes[i].Height, rects[i]);
        return dest;
    }

    static void Blit(
        byte[] dest,
        int destWidth,
        int destHeight,
        byte[] src,
        int srcWidth,
        int srcHeight,
        (int X, int Y, int Width, int Height) tile)
    {
        if (srcWidth <= 0 || srcHeight <= 0 || src.Length < srcWidth * srcHeight * 4)
            return;

        var scale = System.Math.Min(tile.Width / (double)srcWidth, tile.Height / (double)srcHeight);
        var drawW = System.Math.Max(1, (int)System.Math.Round(srcWidth * scale));
        var drawH = System.Math.Max(1, (int)System.Math.Round(srcHeight * scale));
        var originX = tile.X + (tile.Width - drawW) / 2;
        var originY = tile.Y + (tile.Height - drawH) / 2;

        for (var y = 0; y < drawH; y++)
        {
            var destY = originY + y;
            if ((uint)destY >= (uint)destHeight)
                continue;
            var srcY = System.Math.Min(srcHeight - 1, y * srcHeight / drawH);
            for (var x = 0; x < drawW; x++)
            {
                var destX = originX + x;
                if ((uint)destX >= (uint)destWidth)
                    continue;
                var srcX = System.Math.Min(srcWidth - 1, x * srcWidth / drawW);
                var si = (srcY * srcWidth + srcX) * 4;
                var di = (destY * destWidth + destX) * 4;
                dest[di] = src[si];
                dest[di + 1] = src[si + 1];
                dest[di + 2] = src[si + 2];
                dest[di + 3] = src[si + 3];
            }
        }
    }
}
