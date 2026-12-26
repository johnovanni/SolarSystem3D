using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace SolarSystem3D.Drawing.Tests;

public class DawnFilesTests
{
    [Fact]
    public void EveryFileIsTheOneThatWasBuilt()
    {
        string folder = DawnBridgeTests.Folder;
        var written = Regex.Matches(File.ReadAllText(Path.Combine(folder, "SOURCE.md")), @"^\| `([^`]+)` \| `([0-9a-f]{64})` \|", RegexOptions.Multiline).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        Assert.Equal(["osx-arm64/webgpu_dawn.dylib", "webgpu.h", "win-x64/webgpu_dawn.dll"], written.Keys.Order(StringComparer.Ordinal));
        foreach (var (file, sum) in written) Assert.True(sum == Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder, file)))), $"{file} is another one than SOURCE.md says");
    }

    [Fact]
    public void TheWindowsFileNeedsNoExtraMicrosoftFiles()
    {
        var bytes = File.ReadAllBytes(Path.Combine(DawnBridgeTests.Folder, "win-x64", "webgpu_dawn.dll")).AsSpan();
        Assert.True(bytes.IndexOf("api-ms-win-core-libraryloader"u8) > 0, "the names of the files it needs can be read");
        foreach (string name in new[] { "VCRUNTIME140", "MSVCP140", "vcruntime140", "msvcp140" }) Assert.True(bytes.IndexOf(Encoding.ASCII.GetBytes(name)) < 0, name);
    }
}
