using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>
/// The air of the Earth. For each picture the card first fills a table of what the air does to the light, seen from the eye. The ground takes its part from it (<see cref="GlobePainter"/>), and
/// <see cref="Draw"/> paints the rim of air beside the ground, or for an eye inside the air the sky: after everything that stands behind it.
/// </summary>
public sealed class EarthAir : IPainter, IDisposable
{
    /// <summary>The Earth of the figures, and how high its air is drawn, in km.</summary>
    internal const double RadiusKm = 6371, ThickKm = 100;
    private const int Across = 256, Down = 384, SunWidth = 256, SunHeight = 64;

    [StructLayout(LayoutKind.Sequential)] private struct SkyNumbers { public Vector4 Eye, Sun; }

    private readonly GraphicsCard _card;
    private readonly Owned<ComputePipeline> _fill;
    private readonly Owned<RenderPipeline> _beside, _above;
    private readonly Owned<Dawn.Buffer> _sky;
    private readonly Owned<Texture> _toSun, _light, _through;
    private readonly Owned<TextureView> _toSunView, _lightView, _throughView;
    private readonly Owned<Sampler> _evenly;
    private readonly Owned<BindGroup> _table;
    private Owned<BindGroup>? _group, _groupInside;
    private int? _number;
    private bool _inside;

    /// <summary>With more than 0, each dot is reckoned by itself in so many steps, instead of from the table. For the tests.</summary>
    internal int ExactSteps { get; set; }
    internal Owned<RenderPipeline> Ground { get; }

    internal EarthAir(GraphicsCard card)
    {
        _card = card;
        using var shader = card.MakeShader("common", "shade", "globe", "air");
        _fill = card.MakeComputePipeline(shader, "fill");
        Ground = card.MakePipeline(shader, "vertex", "groundInAir", over: false, CompareFunction.Greater, writesDepth: true);
        _beside = card.MakePipeline(shader, "ring", "beside", over: true, CompareFunction.Greater, writesDepth: false);
        _above = card.MakePipeline(shader, "whole", "above", over: true, CompareFunction.Greater, writesDepth: false);
        _sky = card.MakeBuffer((ulong)Marshal.SizeOf<SkyNumbers>(), BufferUsage.Uniform);
        _evenly = card.MakeSampler();
        _toSun = card.MakeTexture(SunWidth, SunHeight, TextureFormat.RGBA16Float, TextureUsage.TextureBinding | TextureUsage.CopyDst);
        card.WriteRows(_toSun, 0, 0, SunWidth, SunHeight, SunWidth * 8, MemoryMarshal.AsBytes(SunThroughAir.Value.AsSpan()));
        _light = card.MakeTexture(Across, Down, TextureFormat.RGBA16Float, TextureUsage.TextureBinding | TextureUsage.StorageBinding);
        _through = card.MakeTexture(Across, Down, TextureFormat.RGBA16Float, TextureUsage.TextureBinding | TextureUsage.StorageBinding);
        (_toSunView, _lightView, _throughView) = (_toSun.MakeView(), _light.MakeView(), _through.MakeView());
        _table = card.MakeGroup(_fill, (4, _sky), (5, _toSunView), (6, _evenly), (9, _lightView), (10, _throughView));
    }

    /// <summary>How much sunlight comes down through the air to each height, for each height of the Sun: the same for every picture.</summary>
    private static readonly Lazy<Half[]> SunThroughAir = new(() =>
    {
        const double top = RadiusKm + ThickKm;
        var made = new Half[SunWidth * SunHeight * 4];
        Parallel.For(0, SunHeight, y =>
        {
            for (int x = 0; x < SunWidth; x++)
            {
                double height = Math.Pow((double)y / (SunHeight - 1), 2) * ThickKm, from = RadiusKm + height, q = RadiusKm / from, horizon = -Math.Sqrt(Math.Max(0, 1 - q * q));
                double up = horizon + Math.Pow((double)x / (SunWidth - 1), 2) * (1 - horizon), to = -from * up + Math.Sqrt(Math.Max(0, top * top - from * from * (1 - up * up)));
                double thin = 0, low = 0, ozone = 0;
                const int steps = 400;
                for (int k = 0; k < steps; k++)
                {
                    double t = (k + 0.5) / steps * to, z = Math.Max(0, Math.Sqrt(from * from + t * t + 2 * from * t * up) - RadiusKm);
                    thin += Math.Exp(-z / 8);
                    low += Math.Exp(-z / 1.2);
                    ozone += Math.Max(0, 1 - Math.Abs(z - 25) / 15);
                }
                ReadOnlySpan<double> air = [5.802e-3, 13.558e-3, 33.1e-3], loss = [0.650e-3, 1.881e-3, 0.085e-3];
                for (int c = 0; c < 3; c++) made[(y * SunWidth + x) * 4 + c] = (Half)Math.Exp(-(air[c] * thin + 4.440e-3 * low + loss[c] * ozone) * to / steps);
                made[(y * SunWidth + x) * 4 + 3] = (Half)1;
            }
        });
        return made;
    });

    /// <summary>Fills the table for this picture, before anything is painted. The eye may be inside the air, but not under the ground.</summary>
    /// <param name="number">Of the Earth among the globes.</param>
    /// <param name="eye">In the round axes of the Earth, in radii; <paramref name="sun"/> as a direction there.</param>
    internal void Begin(Frame frame, int number, Vector3d eye, Vector3d sun)
    {
        (_number, _inside) = (number, (float)(eye.Length * RadiusKm) < (float)(RadiusKm + ThickKm)); // as the card has it
        var sky = new SkyNumbers { Eye = ViewCamera.To4(eye * RadiusKm, ExactSteps), Sun = ViewCamera.To4(sun.Length > 0 ? sun.Normalized() : sun, eye.Length * RadiusKm) };
        _card.Write(_sky, new ReadOnlySpan<SkyNumbers>(in sky));
        frame.Compute(_fill, _table, Across / 8, Down / 8);
    }

    /// <summary>There is no air in this picture.</summary>
    internal void None() => _number = null;

    /// <summary>The globes have a new place on the card.</summary>
    internal void ForgetGlobes() { _group?.Dispose(); _groupInside?.Dispose(); (_group, _groupInside) = (null, null); }
    internal Bound[] ForGround => [(4, _sky), (5, _toSunView), (6, _evenly), (7, _lightView), (8, _throughView)];
    internal Owned<Dawn.Buffer>? Globes { get; set; }
    internal Owned<Dawn.Buffer>? Shades { get; set; }

    /// <summary>The air beside the ground, or all round an eye that is inside it.</summary>
    public void Draw(Frame frame)
    {
        if (_number is not { } number || Globes is null || Shades is null) return;
        if (_inside)
        {
            _groupInside ??= _card.MakeGroup(_above, [(0, _card.Scene), (1, Globes), (11, Shades), .. ForGround]);
            frame.Paint(_above, _groupInside, 3, 1, number);
            return;
        }
        _group ??= _card.MakeGroup(_beside, [(0, _card.Scene), (1, Globes), (11, Shades), .. ForGround]);
        frame.Paint(_beside, _group, 256 * 6, 1, number);
    }

    public void Dispose()
    {
        ForgetGlobes();
        foreach (IDisposable d in (IDisposable[])[_table, _toSunView, _lightView, _throughView, _toSun, _light, _through, _evenly, _sky, _beside, _above, Ground, _fill]) d.Dispose();
    }
}
