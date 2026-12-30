using System.Runtime.InteropServices;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>The reader and the comparison, on a short header and small bridges with one mistake each.</summary>
public unsafe class DawnHeaderTests
{
    private const string Short = """
        /** A comment; with { traps } in it. */
        #define WGPU_THING_INIT WGPU_MAKE(WGPUThing, { \
            /*.next=*/NULL WGPU_COMMA \
        })
        #if !defined(WGPU_SKIP)
        typedef uint64_t WGPUFlags;
        typedef uint32_t WGPUBool;
        typedef struct WGPUTreeImpl* WGPUTree WGPU_OBJECT_ATTRIBUTE;
        typedef enum WGPUKind {
            WGPUKind_Oak = 0x00000001, // the first
            WGPUKind_2D = 0x0000000A,
            WGPUKind_Force32 = 0x7FFFFFFF
        } WGPUKind WGPU_ENUM_ATTRIBUTE;
        typedef WGPUFlags WGPUUse;
        static const WGPUUse WGPUUse_Shade = 0x0000000000000004;
        typedef void (*WGPUFelled)(WGPUKind kind, void* userdata1) WGPU_FUNCTION_ATTRIBUTE;
        typedef struct WGPUThing {
            struct WGPUThing * next;
            WGPUBool tall;
            WGPUUse use;
            WGPUKind kind;
            size_t treeCount;
            WGPU_NULLABLE WGPUTree const * trees;
            WGPUFelled felled;
            uint16_t rings;
        } WGPUThing WGPU_STRUCTURE_ATTRIBUTE;
        WGPU_EXPORT WGPUBool wgpuTreeFell(WGPUTree tree, WGPUThing const * thing, float force) WGPU_FUNCTION_ATTRIBUTE;
        WGPU_EXPORT void wgpuTreeRelease(WGPUTree tree) WGPU_FUNCTION_ATTRIBUTE;
        #endif
        """;

    private record struct Tree(nint Value);
    private enum Kind : uint { Oak = 1, _2D = 10 }
    [Flags] private enum Use : ulong { Shade = 4 }

    private static class Right
    {
        [StructLayout(LayoutKind.Sequential)] public struct Thing { public void* Next; public uint Tall; public Use Use; public Kind Kind; public nuint TreeCount; public Tree* Trees; public delegate* unmanaged<Kind, void*, void> Felled; public ushort Rings; }
        public static class Functions { public static uint wgpuTreeFell(Tree tree, Thing* thing, float force) => 0; public static void wgpuTreeRelease(Tree tree) { } }
    }

    private static class Swapped
    {
        [StructLayout(LayoutKind.Sequential)] public struct Thing { public void* Next; public Use Use; public uint Tall; public Kind Kind; public nuint TreeCount; public Tree* Trees; public delegate* unmanaged<Kind, void*, void> Felled; public ushort Rings; }
        public static class Functions { public static uint wgpuTreeFell(Tree tree, Right.Thing* thing, double force) => 0; public static void wgpuTreePlant(Tree tree) { } public static void wgpuTreeRelease() { } }
        public enum Kind : uint { Oak = 2, Elm = 3 }
        [Flags] public enum Use : uint { Shade = 4 }
    }

    private static readonly DawnHeader Header = new(Short);

    [Fact]
    public void ReadsEverything()
    {
        Assert.Equal(["wgpuTreeFell", "wgpuTreeRelease"], Header.Functions.Keys);
        Assert.Equal("WGPUBool", Header.Functions["wgpuTreeFell"].Returns);
        Assert.Equal(["WGPUTree", "WGPUThing*", "float"], Header.Functions["wgpuTreeFell"].Parameters.Select(p => p.Type));
        Assert.Equal(["next", "tall", "use", "kind", "treeCount", "trees", "felled", "rings"], Header.Structs["WGPUThing"].Select(p => p.Name));
        Assert.Equal(10ul, Header.Enums["WGPUKind"]["WGPUKind_2D"]);
        Assert.Equal(4ul, Header.Enums["WGPUUse"]["WGPUUse_Shade"]);
        Assert.Contains("WGPUTree", Header.Objects);
        Assert.Contains("WGPUFelled", Header.Callbacks.Keys);
    }

    [Fact]
    public void ARightBridgeHasNoDifferences() => Assert.Empty(Header.Differences(typeof(Right.Functions), [typeof(Right.Thing), typeof(Tree), typeof(Kind), typeof(Use)]));

    [Fact]
    public void EveryKindOfMistakeIsFound()
    {
        var wrong = Header.Differences(typeof(Swapped.Functions), [typeof(Swapped.Thing), typeof(Swapped.Kind), typeof(Swapped.Use), typeof(Right)]);
        foreach (string part in new[]
        {
            "wgpuTreePlant is not in the header", "wgpuTreeRelease has 1 parameters, not 0", "wgpuTreeFell: force is float, not Double", "Thing: field 1 is Tall, not Use", "Thing: Use lies at 16, not 12",
            "Kind.Oak is 0x1, not 0x2", "Kind.Elm is not in the header", "Use has the wrong size", "Right is not in the header",
        })
            Assert.Contains(wrong, w => w.StartsWith(part));
    }
}
