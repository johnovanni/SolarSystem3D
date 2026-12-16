using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Globes;

/// <summary>Where a map has no picture, so that it is black or filled in with a plain color, and how much of that the camera sees.</summary>
public sealed class BlackAreas
{
    /// <summary>The part of the disk from which the black areas are worth a note, and the part below which the note goes again: apart, so that it does not flicker.</summary>
    public const double NoteFrom = 0.05, NoteUntil = 0.04;

    private const int Wide = 180, High = 90, Samples = 600;

    /// <summary>A value as dark as this is black: the pictures are compressed, so black is not exactly 0.</summary>
    private const int Darkest = 8;

    private readonly bool[] _black = new bool[Wide * High];

    /// <param name="pixels">The map, four bytes for each pixel, blue, green and red first, from the top left: 180 degrees west, the north pole.</param>
    /// <param name="filledNorthOf">North of this latitude, in degrees, the map is filled in (<see cref="GlobeSpec.FilledNorthOf"/>), or null.</param>
    /// <param name="plainColor">The map is filled in wherever it has this color, 0xRRGGBB (<see cref="GlobeSpec.PlainColor"/>), or null.</param>
    public BlackAreas(byte[] pixels, int width, int height, double? filledNorthOf = null, int? plainColor = null)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        if (width < 1 || height < 1 || pixels.Length != 4 * width * height) throw new ArgumentException("The size does not fit the pixels.", nameof(pixels));
        for (int row = 0; row < High; row++)
            for (int column = 0; column < Wide; column++)
            {
                int at = 4 * ((int)((row + 0.5) / High * height) * width + (int)((column + 0.5) / Wide * width));
                _black[row * Wide + column] = Math.Max(pixels[at], Math.Max(pixels[at + 1], pixels[at + 2])) <= Darkest ||
                    90 - (row + 0.5) * 180 / High > filledNorthOf || plainColor is { } plain && IsNear(pixels, at, plain);
            }
    }

    /// <summary>The pictures are compressed, so a plain color comes out a little different here and there.</summary>
    private static bool IsNear(byte[] pixels, int at, int color) =>
        Math.Abs(pixels[at] - (color & 255)) <= 2 && Math.Abs(pixels[at + 1] - (color >> 8 & 255)) <= 2 && Math.Abs(pixels[at + 2] - (color >> 16 & 255)) <= 2;

    /// <summary>The part of the visible disk that has no picture, from 0 to 1. Day and night do not count.</summary>
    /// <param name="camera">From the globe's center, in its own turning axes, in equatorial radii. Outside the globe.</param>
    /// <param name="polarRatio">Polar radius divided by equatorial radius.</param>
    public double PartOfDisk(Vector3d camera, double polarRatio)
    {
        // Stretched along the axis the globe is round, and straight lines of sight stay straight.
        var eye = new Vector3d(camera.X, camera.Y, camera.Z / polarRatio);
        double away = eye.Length;
        if (!(away > 1)) return 0;
        var toward = eye * (-1 / away);
        var across = Vector3d.Cross(toward, Math.Abs(toward.Z) < 0.9 ? new Vector3d(0, 0, 1) : new Vector3d(1, 0, 0)).Normalized();
        var above = Vector3d.Cross(across, toward);
        int black = 0;
        for (int k = 0; k < Samples; k++)
        {
            // Evenly spread over the disk, in a spiral.
            double sin = Math.Sqrt((k + 0.5) / Samples) / away, cos = Math.Sqrt(1 - sin * sin), turn = k * 2.399963229728653;
            var sight = toward * cos + (across * Math.Cos(turn) + above * Math.Sin(turn)) * sin;
            var p = eye + sight * (away * cos - Math.Sqrt(Math.Max(0, 1 - away * away * sin * sin)));
            double latitude = Math.Atan2(p.Z * polarRatio, Math.Sqrt(p.X * p.X + p.Y * p.Y)), longitude = Math.Atan2(p.Y, p.X);
            int row = Math.Min(High - 1, (int)((0.5 - latitude / Math.PI) * High)), column = Math.Min(Wide - 1, (int)((longitude / (2 * Math.PI) + 0.5) * Wide));
            if (_black[row * Wide + column]) black++;
        }
        return (double)black / Samples;
    }
}
