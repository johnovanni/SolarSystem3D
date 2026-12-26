using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>A map on the card, or on its way there.</summary>
internal sealed class CardMap(MapPicture picture, Owned<Texture> texture) : IDisposable
{
    public int Width { get; } = picture.Width;
    /// <summary>What has still to be sent; null when all is there.</summary>
    public MapPicture? Picture = picture;
    public int Level, Row;
    public Owned<Texture> Texture { get; } = texture;
    public Owned<TextureView> View { get; } = texture.MakeView();
    /// <summary>The globes' sets of buffers with this map.</summary>
    public Owned<BindGroup>? Group, GroupInAir;
    public void Forget() { Group?.Dispose(); GroupInAir?.Dispose(); Group = GroupInAir = null; }
    public void Dispose() { Forget(); View.Dispose(); Texture.Dispose(); }
}

/// <summary>The maps on the card, by their numbers.</summary>
internal sealed class CardMaps : IDisposable
{
    /// <summary>What goes to the card for one picture, so that a large map does not hold it up.</summary>
    private const int BytesAPicture = 4 << 20;

    private readonly GraphicsCard _card;
    private readonly Dictionary<int, CardMap> _maps = [], _coming = [];

    /// <summary>A black dot, where a map is missing.</summary>
    public CardMap None { get; }

    public CardMaps(GraphicsCard card)
    {
        _card = card;
        None = Begin(MapPicture.FromBgra([0, 0, 0, 255], 1, 1));
        Send(None, int.MaxValue);
    }

    /// <summary>The map with a number, or <see cref="None"/> while it is not there.</summary>
    public CardMap Get(int? id) => id is { } number && _maps.TryGetValue(number, out var map) ? map : None;
    public bool AreComing => _coming.Count > 0;

    /// <summary>Sends a map to the card, a part with each picture. Until all of it is there, the one before it under this number stays.</summary>
    public void Set(int id, MapPicture map)
    {
        if (_coming.Remove(id, out var late)) late.Dispose();
        _coming[id] = Begin(map);
    }

    public void Remove(int id)
    {
        if (_coming.Remove(id, out var coming)) coming.Dispose();
        if (_maps.Remove(id, out var map)) map.Dispose();
    }

    public void ForgetGroups() { foreach (var map in _maps.Values.Append(None)) map.Forget(); }

    private CardMap Begin(MapPicture map) =>
        new(map, _card.MakeTexture(map.Width, map.Height, TextureFormat.BGRA8UnormSrgb, TextureUsage.TextureBinding | TextureUsage.CopyDst, levels: map.Levels.Count));

    /// <returns>How much was sent.</returns>
    private int Send(CardMap map, int most)
    {
        int sent = 0;
        while (map.Picture is { } picture && sent < most)
        {
            int width = Math.Max(1, picture.Width >> map.Level), height = Math.Max(1, picture.Height >> map.Level);
            int rows = Math.Clamp((most - sent) / (4 * width), 1, height - map.Row);
            _card.WriteRows(map.Texture, map.Level, map.Row, width, rows, 4 * width, picture.Levels[map.Level].AsSpan(4 * width * map.Row, 4 * width * rows));
            sent += 4 * width * rows;
            map.Row += rows;
            if (map.Row == height) (map.Level, map.Row) = (map.Level + 1, 0);
            if (map.Level == picture.Levels.Count) map.Picture = null;
        }
        return sent;
    }

    /// <summary>Sends the next part of the maps that are on their way. Once for each picture.</summary>
    public void Send()
    {
        int left = BytesAPicture;
        foreach (var (id, map) in _coming.ToList())
        {
            if (left <= 0) return;
            left -= Send(map, left);
            if (map.Picture is not null) continue;
            _coming.Remove(id);
            if (_maps.Remove(id, out var before)) before.Dispose();
            _maps[id] = map;
        }
    }

    public void Dispose() { foreach (var map in _maps.Values.Concat(_coming.Values).Append(None)) map.Dispose(); }
}
