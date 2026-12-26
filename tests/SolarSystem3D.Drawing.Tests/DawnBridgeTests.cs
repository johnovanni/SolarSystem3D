using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>The bridge to Dawn says what Dawn's own description says.</summary>
public class DawnBridgeTests
{
    internal static string Folder
    {
        get
        {
            string at = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(at, "SolarSystem3D.sln"))) at = Path.GetDirectoryName(at) ?? throw new DirectoryNotFoundException("the repo");
            return Path.Combine(at, "native", "dawn");
        }
    }

    private static Type[] Types => [.. typeof(DawnFunctions).Assembly.GetTypes().Where(t => t.Namespace == typeof(DawnFunctions).Namespace && t is { IsValueType: true, IsNested: false })];
    private static IEnumerable<string> Functions => typeof(DawnFunctions).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly).Select(m => m.Name);

    [Fact]
    public void FunctionsStructsAndNumbersAreTheHeaders()
    {
        var header = new DawnHeader(File.ReadAllText(Path.Combine(Folder, "webgpu.h")));
        Assert.True(header.Functions.Count > 100 && header.Structs.Count > 50, "the header was read");
        // One struct stands in Dawn's D3DBackend.h for C++ only; GraphicsCardTests.TheProcessorCanDrawToo shows that it is right.
        var wrong = header.Differences(typeof(DawnFunctions), Types.Where(t => t != typeof(RequestAdapterOptionsLUID)));
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    [Theory]
    [InlineData("win-x64/webgpu_dawn.dll", ""), InlineData("osx-arm64/webgpu_dawn.dylib", "_")]
    public void EveryFunctionIsInTheLibrary(string file, string before)
    {
        // Names in the list of exports stand between zeros, also in the file for the other system.
        var bytes = File.ReadAllBytes(Path.Combine(Folder, file)).AsSpan();
        foreach (string name in Functions) Assert.True(bytes.IndexOf(Encoding.ASCII.GetBytes($"\0{before}{name}\0")) >= 0, $"{name} is not in {file}");
        Assert.True(bytes.IndexOf(Encoding.ASCII.GetBytes($"\0{before}wgpuDevicePlantTree\0")) < 0);
    }

    [Fact]
    public void EveryFunctionCanBeCalledHere()
    {
        nint library = DawnLibrary.Open(DawnLibrary.FilePath);
        foreach (string name in Functions) Assert.True(NativeLibrary.TryGetExport(library, name, out _), name);
    }

    [Fact]
    public void AMissingOrDamagedFileIsSaidPlainly()
    {
        string file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), DawnLibrary.FileName);
        var missing = Assert.Throws<NoGraphicsException>(() => DawnLibrary.Open(file));
        Assert.StartsWith($"A file of this app is missing: {DawnLibrary.FileName}.", missing.Message);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        try
        {
            File.WriteAllBytes(file, new byte[5000]);
            var damaged = Assert.Throws<NoGraphicsException>(() => DawnLibrary.Open(file));
            Assert.StartsWith($"A file of this app cannot be used: {DawnLibrary.FileName}.", damaged.Message);
        }
        finally { Directory.Delete(Path.GetDirectoryName(file)!, true); }
    }

    [Fact]
    public unsafe void TextOfDawnIsRead()
    {
        var bytes = "Größe\0x"u8.ToArray();
        fixed (byte* p = bytes)
        {
            Assert.Equal("Größe", new StringView { Data = p, Length = nuint.MaxValue }.ToString());
            Assert.Equal("Gr", new StringView { Data = p, Length = 2 }.ToString());
        }
        Assert.Equal("", default(StringView).ToString());
    }
}
