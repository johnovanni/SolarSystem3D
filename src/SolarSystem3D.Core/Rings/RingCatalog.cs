namespace SolarSystem3D.Core.Rings;

/// <summary>
/// The rings of Jupiter, Saturn, Uranus and Neptune. Where each figure is from, and which few are chosen, is in Data/Embedded/Rings/RINGS-CREDITS.md.
/// This folder uses nothing of the app but AstroCore, so that it can move there when another app wants rings.
/// </summary>
public static class RingCatalog
{
    private const string Node = "NASA's Ring-Moon Systems Node, https://pds-rings.seti.org";

    // 2009-01-01: by then Courage and Liberté had faded away (de Pater et al. 2018).
    private const double LeadingArcsGone = 2454832.5;

    private static readonly RingSystem[] All =
    [
        new("599", RingLook.Brightened,
            [
                new("Halo", 100_000, 122_400, 1e-6, 0.015),
                new("Main ring", 122_400, 128_300, 5e-6, 0.015),
                new("Main ring, bright edge", 128_300, 129_100, 8e-6, 0.015),
                new("Amalthea ring", 129_100, 181_350, 5e-7, 0.015),
                new("Thebe ring", 181_350, 221_900, 1e-7, 0.015),
            ],
            [], [], 0, (1, 0.8, 0.62),
            "Jupiter's rings are drawn far brighter than they are. The real ones are hardly to be seen, except when you look back toward the Sun.",
            "A thin main ring, a halo inside it and two still fainter rings outside: all fine dust.", "", $"{Node}/jupiter/jupiter_rings_table.html; Throop et al. (2004)")
        {
            Shine = (0.25, 0.45), // as wide as they are, they would lie over the sky like a gray sheet
        },
        new("699", RingLook.AsTheyAre,
            [
                new("C ring", 74_491, 91_975, 0.1, 0.2),
                new("B ring", 91_975, 117_500, 3.4, 0.5),
                new("Cassini Division", 117_500, 122_050, 0.14, 0.3),
                new("A ring", 122_050, 136_770, 0.7, 0.36),
            ],
            [new("F ring", 140_219, 0, 30, 30, 0.3, 0.5)], [], 0, (1, 0.86, 0.68),
            "", "The wide A, B and C rings with their gaps, and the narrow F ring: mostly ice.", "the faint D, G and E rings", $"{Node}/saturn/saturn_rings_table.html; Cassini UVIS, Colwell et al. (2010)"),
        new("799", RingLook.ThinAndDark, [],
            [
                new("6", 41_837.092, 42.499 / 41_837.092, 1.5, 1.5, 0.3, 0.015, 181.657, 2.7619579),
                new("5", 42_234.893, 80.237 / 42_234.893, 2.3, 2.3, 0.5, 0.015, 176.819, 2.6715756),
                new("4", 42_571.124, 45.347 / 42_571.124, 2.3, 2.3, 0.3, 0.015, 255.880, 2.5980293),
                new("Alpha", 44_718.473, 33.916 / 44_718.473, 4, 10, 0.4, 0.015, 206.074, 2.1855003),
                new("Beta", 45_661.056, 20.106 / 45_661.056, 5, 11, 0.3, 0.015, 317.925, 2.0308229),
                new("Eta", 47_176.009, 0, 1.6, 1.6, 0.4, 0.015),
                new("Gamma", 47_626.170, 5.306 / 47_626.170, 1, 4, 0.3, 0.015, 48.720, 1.7514650),
                new("Delta", 48_300.227, 0, 3, 7, 0.5, 0.015),
                new("Lambda", 50_026.557, 0, 2.3, 2.3, 0.1, 0.015),
                new("Epsilon", 51_149.279, 405.894 / 51_149.279, 20, 96, 1.4, 0.018, 307.076, 1.3632575),
            ],
            [], 0, (1, 1, 1),
            "Uranus's rings are as dark as coal. They are drawn brighter than they are, and most of them wider, so that they can be seen.",
            "Ten narrow rings, 1 to 96 km wide.", "the faint Zeta, Nu and Mu rings", $"{Node}/uranus/uranus_rings_table.html; French et al. (2024), https://arxiv.org/abs/2401.04634"),
        new("899", RingLook.Brightened,
            [
                new("Galle", 41_000, 43_000, 1e-4, 0.015),
                new("Lassell", 53_200, 57_200, 1e-4, 0.015),
            ],
            [
                new("Le Verrier", 53_200, 0, 113, 113, 3e-3, 0.015),
                new("Arago", 57_200, 0, 100, 100, 3e-4, 0.015),
                new("Adams", 62_933, 0, 15, 15, 3e-3, 0.015),
            ],
            [
                new("Fraternité", 0, 10),
                new("Égalité 2", 10.7, 3),
                new("Égalité 1", 14, 1),
                new("Liberté", 26, 4, LeadingArcsGone),
                new("Courage", 33.3, 1, LeadingArcsGone),
            ],
            62_933, (1, 0.93, 0.85),
            "Neptune's rings are drawn far brighter than they are. The real ones are so faint and dark that you could hardly see them.",
            "Five faint rings. The outermost has bright arcs in it.", "the dust along the path of the moon Galatea", $"{Node}/neptune/neptune_rings_table.html; de Pater et al. (2018), https://arxiv.org/abs/1906.11728; Souami et al. (2022), https://arxiv.org/abs/2110.12669"),
    ];

    /// <summary>The rings of a planet by its id in JPL's catalogs; null if it has none.</summary>
    public static RingSystem? For(string planetId) => Array.Find(All, s => s.PlanetId == planetId);
}
