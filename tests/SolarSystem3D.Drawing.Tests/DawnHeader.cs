using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>Reads a webgpu.h, which is made by a program and very regular, and says where a bridge differs from it.</summary>
internal sealed partial class DawnHeader
{
    public record Parameter(string Type, string Name);
    public record Function(string Returns, IReadOnlyList<Parameter> Parameters);

    public Dictionary<string, Function> Functions { get; } = [];
    public Dictionary<string, Function> Callbacks { get; } = [];
    public Dictionary<string, IReadOnlyList<Parameter>> Structs { get; } = [];
    /// <summary>Enums and flags, with their values.</summary>
    public Dictionary<string, Dictionary<string, ulong>> Enums { get; } = [];
    public HashSet<string> Flags { get; } = [];
    public HashSet<string> Objects { get; } = [];

    public DawnHeader(string text)
    {
        text = Comment().Replace(text, "");
        text = Regex.Replace(text, @"^\s*#.*?(?<!\\)$", "", RegexOptions.Multiline | RegexOptions.Singleline);
        text = Regex.Replace(text, @"\bWGPU_(NULLABLE|EXPORT|(STRUCTURE|ENUM|OBJECT|FUNCTION)_ATTRIBUTE)\b", "");
        foreach (Match m in Regex.Matches(text, @"typedef struct (WGPU\w+)Impl\s*\*\s*(WGPU\w+)\s*;")) Objects.Add(m.Groups[2].Value);
        foreach (Match m in Regex.Matches(text, @"typedef struct (WGPU\w+)\s*\{(.*?)\}\s*\1\s*;", RegexOptions.Singleline))
            Structs[m.Groups[1].Value] = [.. m.Groups[2].Value.Split(';').Select(s => s.Trim()).Where(s => s != "").Select(Read)];
        foreach (Match m in Regex.Matches(text, @"typedef enum (WGPU\w+)\s*\{(.*?)\}", RegexOptions.Singleline))
            foreach (Match v in Regex.Matches(m.Groups[2].Value, @"(\w+)\s*=\s*(0x[0-9A-Fa-f]+|\d+)")) Add(m.Groups[1].Value, v);
        foreach (Match m in Regex.Matches(text, @"typedef WGPUFlags (WGPU\w+)\s*;")) Flags.Add(m.Groups[1].Value);
        foreach (Match v in Regex.Matches(text, @"static const WGPU\w+ (\w+)\s*=\s*(0x[0-9A-Fa-f]+|\d+)")) Add(v.Groups[1].Value.Split('_')[0], v);
        foreach (Match m in Regex.Matches(text, @"typedef ([\w\s\*]+?)\(\s*\*\s*(WGPU\w+)\)\s*\(([^)]*)\)\s*;")) Callbacks[m.Groups[2].Value] = new(Tidy(m.Groups[1].Value), List(m.Groups[3].Value));
        foreach (Match m in Regex.Matches(text, @"^\s*([\w\s\*]+?)\b(wgpu\w+)\s*\(([^)]*)\)\s*;", RegexOptions.Multiline)) Functions[m.Groups[2].Value] = new(Tidy(m.Groups[1].Value), List(m.Groups[3].Value));

        void Add(string name, Match v)
        {
            if (!Enums.TryGetValue(name, out var values)) Enums[name] = values = [];
            string number = v.Groups[2].Value;
            values[v.Groups[1].Value] = number.StartsWith("0x") ? Convert.ToUInt64(number[2..], 16) : ulong.Parse(number);
        }
    }

    private static IReadOnlyList<Parameter> List(string text) => [.. text.Split(',').Select(s => s.Trim()).Where(s => s is not ("" or "void")).Select(Read)];
    private static Parameter Read(string text) { var m = Regex.Match(text.Trim(), @"^(.*?)(\w+)$", RegexOptions.Singleline); return new(Tidy(m.Groups[1].Value), m.Groups[2].Value); }
    private static string Tidy(string type) => Regex.Replace(Regex.Replace(type, @"\b(const|struct)\b", ""), @"\s+", "");

    [GeneratedRegex(@"/\*.*?\*/|//[^\n]*", RegexOptions.Singleline)] private static partial Regex Comment();

    // ------------------------------------------------------------------ comparing

    /// <summary>What a bridge has otherwise than this header: its functions, structs and numbers.</summary>
    public IReadOnlyList<string> Differences(Type functions, IEnumerable<Type> types)
    {
        var wrong = new List<string>();
        foreach (var f in functions.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            if (!Functions.TryGetValue(f.Name, out var there)) { wrong.Add($"{f.Name} is not in the header"); continue; }
            var here = f.GetParameters();
            if (here.Length != there.Parameters.Count) { wrong.Add($"{f.Name} has {there.Parameters.Count} parameters, not {here.Length}"); continue; }
            if (!Fits(f.ReturnType, there.Returns)) wrong.Add($"{f.Name} returns {there.Returns}, not {f.ReturnType.Name}");
            for (int k = 0; k < here.Length; k++)
            {
                if (!Fits(here[k].ParameterType, there.Parameters[k].Type)) wrong.Add($"{f.Name}: {here[k].Name} is {there.Parameters[k].Type}, not {here[k].ParameterType.Name}");
                if (here[k].Name != there.Parameters[k].Name) wrong.Add($"{f.Name}: parameter {k} is {there.Parameters[k].Name}, not {here[k].Name}");
            }
        }
        foreach (var type in types)
            if (type.IsEnum) Compare(type, wrong);
            else if (Structs.TryGetValue("WGPU" + type.Name, out var fields)) Compare(type, fields, wrong);
            else if (!Objects.Contains("WGPU" + type.Name)) wrong.Add($"{type.Name} is not in the header");
        return wrong;
    }

    private void Compare(Type type, List<string> wrong)
    {
        if (!Enums.TryGetValue("WGPU" + type.Name, out var there)) { wrong.Add($"{type.Name} is not in the header"); return; }
        if (Marshal.SizeOf(Enum.GetUnderlyingType(type)) != (Flags.Contains("WGPU" + type.Name) ? 8 : 4)) wrong.Add($"{type.Name} has the wrong size");
        foreach (string name in Enum.GetNames(type))
            if (!there.TryGetValue($"WGPU{type.Name}_{name.TrimStart('_')}", out ulong value)) wrong.Add($"{type.Name}.{name} is not in the header");
            else if (value != Convert.ToUInt64(Enum.Parse(type, name))) wrong.Add($"{type.Name}.{name} is 0x{value:X}, not 0x{Convert.ToUInt64(Enum.Parse(type, name)):X}");
    }

    private void Compare(Type type, IReadOnlyList<Parameter> there, List<string> wrong)
    {
        var here = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).OrderBy(f => f.MetadataToken).ToArray();
        if (here.Length != there.Count) { wrong.Add($"{type.Name} has {there.Count} fields, not {here.Length}"); return; }
        int at = 0, widest = 1;
        for (int k = 0; k < here.Length; k++)
        {
            string name = char.ToUpperInvariant(there[k].Name[0]) + there[k].Name[1..];
            if (here[k].Name != name) wrong.Add($"{type.Name}: field {k} is {name}, not {here[k].Name}");
            if (!Fits(here[k].FieldType, there[k].Type)) wrong.Add($"{type.Name}: {name} is {there[k].Type}, not {here[k].FieldType.Name}");
            var (size, align) = Size(there[k].Type);
            at = (at + align - 1) / align * align;
            if ((int)Marshal.OffsetOf(type, here[k].Name) != at) wrong.Add($"{type.Name}: {name} lies at {at}, not {Marshal.OffsetOf(type, here[k].Name)}");
            at += size;
            widest = Math.Max(widest, align);
        }
        at = (at + widest - 1) / widest * widest;
        if (Marshal.SizeOf(type) != at) wrong.Add($"{type.Name} is {at} bytes long, not {Marshal.SizeOf(type)}");
    }

    /// <summary>The size and alignment of a C type on a computer of 64 bits.</summary>
    private (int Size, int Align) Size(string c)
    {
        if (c.EndsWith('*') || Objects.Contains(c) || Callbacks.ContainsKey(c) || c is "size_t" or "uint64_t" or "double" || Flags.Contains(c)) return (8, 8);
        if (c is "uint32_t" or "int32_t" or "float" or "WGPUBool" || Enums.ContainsKey(c)) return (4, 4);
        if (c is "uint16_t") return (2, 2);
        int at = 0, widest = 1;
        foreach (var field in Structs[c])
        {
            var (size, align) = Size(field.Type);
            (at, widest) = ((at + align - 1) / align * align + size, Math.Max(widest, align));
        }
        return ((at + widest - 1) / widest * widest, widest);
    }

    /// <summary>Whether a type of C# is the C one. A void* may stand for a pointer to something that the bridge does not know.</summary>
    private bool Fits(Type type, string c)
    {
        if (type.IsFunctionPointer)
            return Callbacks.TryGetValue(c, out var f) && type.IsUnmanagedFunctionPointer && Fits(type.GetFunctionPointerReturnType(), f.Returns)
                && type.GetFunctionPointerParameterTypes() is var p && p.Length == f.Parameters.Count && p.Zip(f.Parameters).All(x => Fits(x.First, x.Second.Type));
        if (type.IsPointer) return type.GetElementType() is var to && to == typeof(void) ? c.EndsWith('*') || Objects.Contains(c) : c.EndsWith('*') && Fits(to!, c[..^1]);
        return c switch
        {
            "void" => type == typeof(void), "char" => type == typeof(byte), "size_t" => type == typeof(nuint), "uint64_t" => type == typeof(ulong), "uint32_t" or "WGPUBool" => type == typeof(uint),
            "int32_t" => type == typeof(int), "uint16_t" => type == typeof(ushort), "float" => type == typeof(float), "double" => type == typeof(double),
            _ => c == "WGPU" + type.Name && (type.IsEnum ? Enums.ContainsKey(c) || Flags.Contains(c) : type.IsValueType),
        };
    }
}
