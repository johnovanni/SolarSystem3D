using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace SolarSystem3D.Drawing.Dawn;

/// <summary>Finds Dawn, which draws all pictures, in the app's own folder. The computer is never searched for another copy.</summary>
internal static unsafe class DawnLibrary
{
    public const string Name = "webgpu_dawn";

    private static readonly object Gate = new();
    private static nint _library;
    private static bool _answers;

    public static string FileName => OperatingSystem.IsMacOS() ? $"{Name}.dylib" : $"{Name}.dll";
    public static string FilePath => Path.Combine(AppContext.BaseDirectory, FileName);

    /// <summary>Loads Dawn, once. Call it before any function of <see cref="DawnFunctions"/>.</summary>
    public static void Load()
    {
        lock (Gate)
        {
            if (_library == 0) _library = Open(FilePath);
            if (_answers) return;
            NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), (name, _, _) => name == Name ? _library : 0);
            _answers = true;
        }
    }

    internal static nint Open(string path)
    {
        string file = Path.GetFileName(path);
        if (!File.Exists(path))
            throw new NoGraphicsException($"A file of this app is missing: {file}. It draws the pictures. An antivirus program may have taken it away. Installing the app again brings it back.") { IsAboutAFile = true };
        try
        {
            nint library = NativeLibrary.Load(path);
            if (NativeLibrary.TryGetExport(library, nameof(DawnFunctions.wgpuCreateInstance), out _)) return library;
            NativeLibrary.Free(library);
            throw Damaged(file, null);
        }
        catch (Exception e) when (e is BadImageFormatException or DllNotFoundException) { throw Damaged(file, e); }
    }

    private static NoGraphicsException Damaged(string file, Exception? inner) =>
        new($"A file of this app cannot be used: {file}. It draws the pictures, and it is damaged or not the right one. Installing the app again mends it.", inner) { IsAboutAFile = true };

    /// <summary>What Dawn says. A length of all ones means that a zero ends the text.</summary>
    public static string Text(StringView text) =>
        text.Data == null ? "" : text.Length == nuint.MaxValue ? Marshal.PtrToStringUTF8((nint)text.Data) ?? "" : Encoding.UTF8.GetString(text.Data, checked((int)text.Length));
}
