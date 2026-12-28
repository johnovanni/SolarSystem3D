using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The arithmetic of the mission camera. Directions are unit vectors from the camera toward what it looks at, J2000 ecliptic. The scene's
/// center, such as the craft, is at (0,0,0).
/// </summary>
public static class RideCamera
{
    private const double AuKm = 149_597_870.7;

    /// <summary>How far the body is turned away from straight behind the craft, so that the marker does not cover its middle.</summary>
    private const double AsideDegrees = 8;

    /// <summary>The body's middle is at least this many of its radii from the camera, so that all of it is in view.</summary>
    private const double RadiiInView = 5;

    /// <summary>Farther from the body, the camera steps back by this part of the craft's distance from it.</summary>
    private const double StepBack = 0.25;

    /// <summary>The part of the view, from the middle to the edge, that the whole path may fill. The rest leaves room for the craft's name.</summary>
    private const double FillOfView = 0.85;

    private static readonly Vector3d North = new(0, 0, 1);

    /// <summary>Camera direction (from camera to craft) that keeps the body behind the craft, a little to one side; unit vector.</summary>
    public static Vector3d DirectionToward(Vector3d craft, Vector3d body)
    {
        var way = (body - craft).Normalized();
        if (way == Vector3d.Zero) return new Vector3d(1, 0, 0);
        return Rotate(way, Vector3d.Cross(SquareTo(way), way), AsideDegrees * Frames.Deg); // to the side, where the view has more room
    }

    /// <summary>Within this many radii of the middle of the body it leaves, the view of a launch is all the way to the side; from the second number on, it is the usual one.</summary>
    private const double NearInRadii = 2, AwayInRadii = 9;

    /// <summary>How far the view of a launch is turned away from the way the craft goes, so that the path does not come straight at the camera.</summary>
    private const double LaunchAsideDegrees = 10;

    /// <summary>The most it is turned away to see a craft that starts on the far side, and how far past the body's edge it then shows, as a part of the body's radius.</summary>
    private const double LaunchMostAsideDegrees = 100, LaunchClear = 1.02;

    /// <summary>The body left behind must fit within these angles from the middle of the view, to the side and up or down (as tangents): the view is 45 degrees wide.</summary>
    internal static readonly double TanBeside = Math.Tan(18.5 * Frames.Deg), TanAbove = Math.Tan(13 * Frames.Deg);

    /// <summary>
    /// The view just after a launch. The craft may start over the night side, and then nothing could be seen of the body from behind the craft. So
    /// the camera looks across the sunlight, which shows the body half lit, from the side that the craft leaves toward. As the craft gets away, the
    /// view becomes the usual one, with the body behind it.
    /// <para>
    /// A path can start on the far side, as Spirit's and Opportunity's do, and come round within minutes. While the body hides the craft, the camera
    /// stands farther to its side, as far as it takes to see it just past the edge.
    /// </para>
    /// </summary>
    /// <param name="craft">From the center of the body, in AU.</param>
    /// <param name="sun">From the center of the body.</param>
    /// <param name="leaving">The direction in which the craft leaves (unit vector).</param>
    /// <param name="bodyRadiusAu">The body's radius as it is drawn.</param>
    /// <param name="flattened">The radius of its equator as it is drawn, its axis, and the radius at its poles divided by that of its equator; null for a ball. Near its edge a craft that has just
    /// lifted off can be hidden by this and not by the ball, as Chang'e 3 was.</param>
    public static (Vector3d Direction, double Distance) LaunchAim(Vector3d craft, Vector3d sun, Vector3d leaving, double bodyRadiusAu, (double RadiusAu, Vector3d Pole, double PolarRatio)? flattened = null)
    {
        var toSun = sun.Normalized();
        var toward = Square(leaving, toSun);
        var side = Vector3d.Cross(toSun, toward);
        double over = Vector3d.Dot(side, craft.Normalized());
        if (Math.Abs(over) > 0.05 ? over < 0 : side.Z < 0) side = -side; // the side that the craft is on

        (Vector3d Direction, double Distance) From(double asideDegrees) => LaunchView(craft, toward, side, asideDegrees, bodyRadiusAu);
        bool Hides((Vector3d Direction, double Distance) view, double radius) =>
            Occlusion.IsOverTheHorizon(craft - view.Direction * view.Distance, craft, new Sphere(Vector3d.Zero, radius), North, 1)
            || flattened is var (equator, pole, ratio) && Occlusion.IsOverTheHorizon(craft - view.Direction * view.Distance, craft, new Sphere(Vector3d.Zero, equator), pole, ratio);
        var usual = From(LaunchAsideDegrees);
        if (!Hides(usual, bodyRadiusAu)) return usual;
        double hidden = LaunchAsideDegrees, seen = LaunchMostAsideDegrees;
        while (seen - hidden > 0.01)
        {
            double middle = (hidden + seen) / 2;
            if (Hides(From(middle), LaunchClear * bodyRadiusAu)) hidden = middle;
            else seen = middle;
        }
        return From(seen);
    }

    /// <param name="toward">Across the sunlight, as near as can be to where the craft leaves.</param>
    /// <param name="side">Square to that and to the sunlight.</param>
    private static (Vector3d Direction, double Distance) LaunchView(Vector3d craft, Vector3d toward, Vector3d side, double asideDegrees, double bodyRadiusAu)
    {
        var across = toward * Math.Cos(asideDegrees * Frames.Deg) + side * Math.Sin(asideDegrees * Frames.Deg);
        double away = Math.Clamp((craft.Length / bodyRadiusAu - NearInRadii) / (AwayInRadii - NearInRadii), 0, 1);
        var from = Turn(across, craft, AngleDegrees(across, craft) * away * away * (3 - 2 * away));
        var direction = DirectionToward(from, Vector3d.Zero);

        var up = Level(direction, North, 180);
        double inFront = -Vector3d.Dot(craft, direction), above = Math.Abs(Vector3d.Dot(craft, up)), beside = Math.Abs(Vector3d.Dot(craft, Vector3d.Cross(direction, up)));
        double fits = Math.Max((beside + bodyRadiusAu) / TanBeside, (above + bodyRadiusAu) / TanAbove) - inFront;
        return (direction, Math.Max(Distance(craft.Length, bodyRadiusAu), fits));
    }

    /// <summary>How far above the craft's horizon the camera is during a landing. Near the ground it can be a little more: see <see cref="LandingHeightKm"/>.</summary>
    private const double LandingDegrees = 25;

    /// <summary>The camera stays this far above the ground during a landing, in km. (A little over 250, as Mars is not quite round.)</summary>
    private const double LandingHeightKm = 255;

    /// <summary>
    /// The view of a landing from the side: the ground along the bottom, the path curving down to the craft. The camera is square to the way the
    /// craft comes in, as near as asked, or as much farther as it takes to have the landing place in the view. The way up on the screen is away from the
    /// body's center.
    /// </summary>
    /// <param name="craft">All vectors are from the body's center, in AU, in any axes.</param>
    /// <param name="side">
    /// The side of the path that the camera is on, square to the way in. Give the same one, turned with the body, for the whole landing: if it followed the
    /// path as that bends, the view would swing about. Zero, straight up or straight down name no side, and then any one is taken.
    /// </param>
    /// <param name="closestAu">How near the camera may come to the craft.</param>
    /// <returns>The direction from camera to craft (unit vector) and the distance.</returns>
    public static (Vector3d Direction, double Distance) LandingAim(Vector3d craft, Vector3d site, Vector3d side, double closestAu)
    {
        var up = craft.Normalized();
        side = Square(side, up);
        Vector3d Toward(double sin) => -(side * Math.Sqrt(1 - sin * sin) + up * sin);
        double least = Math.Sin(LandingDegrees * Frames.Deg);
        var direction = Toward(least);

        var top = Square(up, direction);
        var toSite = site - craft;
        double beside = Math.Abs(Vector3d.Dot(toSite, Vector3d.Cross(direction, top))), below = Math.Abs(Vector3d.Dot(toSite, top));
        double distance = Math.Max(closestAu, Math.Max(beside / TanBeside, below / TanAbove) - Vector3d.Dot(toSite, direction));

        // How high it must look down from to be that far above the ground, by the cosine rule.
        double r = craft.Length, eye = site.Length + LandingHeightKm / AuKm, sin = (eye * eye - r * r - distance * distance) / (2 * r * distance);
        return (sin > least ? Toward(Math.Min(1, sin)) : direction, distance);
    }

    /// <summary>
    /// A view of a craft above a body, raised if the camera would be too low: turned up about the craft, so that the craft keeps its place on the screen. Moved
    /// again and again by a hand that pulls it down, the camera slides along the lowest height as on a floor.
    /// </summary>
    /// <param name="view">With the craft at (0,0,0).</param>
    /// <param name="craft">From the body's center, in AU.</param>
    /// <param name="lowestAu">The least distance of the camera from the body's center.</param>
    public static CameraPose KeptAbove(CameraPose view, Vector3d craft, double lowestAu)
    {
        double r = craft.Length, distance = view.Position.Length;
        if (!(distance > 0) || !(r > 0) || (craft + view.Position).Length >= lowestAu * (1 - 1e-9)) return view;
        var up = craft.Normalized();
        double nearest = Math.Max(distance, lowestAu - r); // straight up from a craft far below that height, the camera must be at least so far off
        double wanted = Math.Asin(Math.Clamp((lowestAu * lowestAu - r * r - nearest * nearest) / (2 * r * nearest), -1, 1)); // by the cosine rule
        var axis = Vector3d.Cross(view.Position, up);
        double now = Math.Atan2(Vector3d.Dot(view.Position, up), axis.Length);
        axis = axis.Length > 1e-9 * distance ? axis.Normalized() : Vector3d.Cross(view.Look, view.Up).Normalized();
        Vector3d Raised(Vector3d v) => Rotate(v, axis, wanted - now);
        double farther = nearest / distance;
        return new CameraPose(Raised(view.Position) * farther, Raised(view.Look) * farther, Raised(view.Up));
    }

    /// <summary>Turns from one direction toward another by at most maxDegrees, the short way round.</summary>
    public static Vector3d Turn(Vector3d from, Vector3d to, double maxDegrees)
    {
        (from, to) = (from.Normalized(), to.Normalized());
        double angle = AngleDegrees(from, to);
        return angle <= maxDegrees ? to : Rotate(from, TurnAxis(from, to), Math.Max(0, maxDegrees) * Frames.Deg).Normalized();
    }

    /// <summary>Comfortable distance (AU): shows the craft with the body behind it. Never under the closest a view may come, usually 2,000 km.</summary>
    /// <param name="distanceToBodyAu">From the craft to the body's center.</param>
    /// <param name="closestKm">How near the camera may come (<see cref="ViewLimits"/>).</param>
    public static double Distance(double distanceToBodyAu, double bodyRadiusAu, double closestKm = Spacecraft.ClosestViewKm) =>
        Math.Max(closestKm / AuKm, Math.Max(StepBack * distanceToBodyAu, RadiiInView * bodyRadiusAu - distanceToBodyAu));

    public static double AngleDegrees(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) / Frames.Deg;

    /// <summary>Turns <paramref name="v"/>, the camera's up direction, along with the view when that turns the short way from one direction to another.</summary>
    public static Vector3d Carry(Vector3d v, Vector3d from, Vector3d to) =>
        Square(Rotate(v, TurnAxis(from, to), AngleDegrees(from, to) * Frames.Deg), to);

    /// <summary>
    /// The up direction, at a right angle to the view, after rolling it toward north by at most <paramref name="maxDegrees"/>. Looking almost
    /// straight north or south, where no way up is the right one, it is not rolled.
    /// </summary>
    /// <param name="north">What to take for north, as a unit vector; null for the north of the ecliptic.</param>
    public static Vector3d Level(Vector3d direction, Vector3d up, double maxDegrees, Vector3d? north = null)
    {
        var square = Square(up, direction);
        double left = RollToNorth(direction, square, north);
        return Rotate(square, direction, Math.Clamp(left, -maxDegrees, maxDegrees) * Frames.Deg).Normalized();
    }

    /// <summary>The signed roll about the view direction, in degrees, that would turn north up; 0 looking almost straight north or south.</summary>
    internal static double RollToNorth(Vector3d direction, Vector3d up, Vector3d? north = null)
    {
        var toward = north ?? North;
        var across = toward - direction * Vector3d.Dot(direction, toward);
        return across.Length < 0.05 ? 0 : SignedAngle(up, across, direction);
    }

    /// <summary>The signed angle in degrees from one direction to another, both at a right angle to the axis.</summary>
    internal static double SignedAngle(Vector3d from, Vector3d to, Vector3d axis) =>
        Math.Atan2(Vector3d.Dot(Vector3d.Cross(from, to), axis), Vector3d.Dot(from, to)) / Frames.Deg;

    /// <summary>
    /// How much of the top of the view, in pixels, is kept free for the messages in the view of the whole path, where the craft can be anywhere: the
    /// height of the tallest message at this width, with the space around it. It is kept free without a message too, so that nothing moves when one
    /// is closed. (A test compares it with the messages.)
    /// </summary>
    public static double MessageHeight(double viewWidth) => viewWidth < 440 ? 182 : viewWidth < 640 ? 158 : 118;

    /// <summary>
    /// The view of the whole path, with (0,0,0), the Sun, in the middle of what is left under the messages. The camera is raised for that, and
    /// looks over the Sun.
    /// </summary>
    /// <param name="tanHalfWidth">Tangent of half the view's width as an angle.</param>
    /// <param name="covered">The part of the view's height, from the top, that messages can cover.</param>
    public static CameraPose WholePathView(IEnumerable<Vector3d> points, Vector3d direction, Vector3d up, double tanHalfWidth, double tanHalfHeight, double covered)
    {
        covered = Math.Clamp(covered, 0, 0.5);
        double raised = tanHalfHeight * covered;
        double distance = FitDistance(points, direction, up, tanHalfWidth, tanHalfHeight - raised, raised);
        return new CameraPose((up * raised - direction) * distance, direction * distance, up);
    }

    /// <summary>How far back the camera must be, looking along <paramref name="direction"/>, to see all the points around (0,0,0).</summary>
    /// <param name="up">At a right angle to the direction.</param>
    /// <param name="tanHalfWidth">Tangent of half the view's width as an angle.</param>
    /// <param name="tanHalfHeight">The same for the height that the points may fill, above and below (0,0,0).</param>
    /// <param name="raised">How much higher than (0,0,0) the camera is, as a part of its distance.</param>
    public static double FitDistance(IEnumerable<Vector3d> points, Vector3d direction, Vector3d up, double tanHalfWidth, double tanHalfHeight, double raised = 0)
    {
        ArgumentNullException.ThrowIfNull(points);
        var right = Vector3d.Cross(direction, up);
        double distance = 0;
        foreach (var p in points)
        {
            double across = Math.Abs(Vector3d.Dot(p, right)) / tanHalfWidth,
                upward = Math.Abs(Vector3d.Dot(p, up) + raised * Vector3d.Dot(p, direction)) / tanHalfHeight;
            double inFront = Math.Max(Math.Max(across, upward) / FillOfView, 0.1 * p.Length); // a point on the line of sight is never at the camera
            distance = Math.Max(distance, inFront - Vector3d.Dot(p, direction));
        }
        return distance;
    }

    /// <summary>
    /// The direction that shows a path from the side, looking down on the planets at 35 degrees, where <paramref name="farEnd"/> is the far end
    /// of the path from the Sun. Of the two sides, the one that has the far end on the left, as the view cube is at the bottom right.
    /// </summary>
    public static Vector3d WholePathDirection(Vector3d farEnd)
    {
        const double down = 35 * Frames.Deg;
        var side = SquareTo(farEnd.Normalized()); // this side, not the opposite one, has it on the left
        return side * Math.Cos(down) - North * Math.Sin(down);
    }

    /// <summary>A horizontal direction at a right angle to this one.</summary>
    private static Vector3d SquareTo(Vector3d way)
    {
        var across = Vector3d.Cross(way, North);
        return across.Length > 1e-9 ? across.Normalized() : new Vector3d(1, 0, 0);
    }

    /// <summary><paramref name="up"/> made exactly square to the direction.</summary>
    internal static Vector3d Square(Vector3d up, Vector3d direction)
    {
        var square = up - direction * Vector3d.Dot(up, direction);
        return square.Length > 1e-6 * up.Length ? square.Normalized() : SquareTo(direction);
    }

    private static Vector3d TurnAxis(Vector3d from, Vector3d to)
    {
        var axis = Vector3d.Cross(from, to);
        if (axis.Length > 1e-9) return axis.Normalized();
        // The same direction, or the opposite one: then any way round is as short, so stay as level as possible.
        return Square(North, from);
    }

    /// <summary>Right-handed rotation about a unit axis (Rodrigues).</summary>
    private static Vector3d Rotate(Vector3d v, Vector3d axis, double radians)
    {
        double cos = Math.Cos(radians), sin = Math.Sin(radians);
        return v * cos + Vector3d.Cross(axis, v) * sin + axis * (Vector3d.Dot(axis, v) * (1 - cos));
    }

    internal static Vector3d Roll(Vector3d up, Vector3d direction, double degrees) => Rotate(up, direction, degrees * Frames.Deg);
}
