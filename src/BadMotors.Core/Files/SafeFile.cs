using System.Text.RegularExpressions;

namespace BadMotors.Core;

/// <summary>Files that are never half written, and names that every system accepts.</summary>
public static partial class SafeFile
{
    public static void Write(string path, byte[] data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllBytes(path + ".part", data);
        File.Move(path + ".part", path, overwrite: true);
    }

    /// <summary>Turns whatever somebody typed into a file name.</summary>
    public static string NameOf(string? text)
    {
        string name = Spaces().Replace(Forbidden().Replace((text ?? "").Normalize(), " "), " ").Trim();
        if (name.Length > 60) name = name[..60];
        name = name.TrimEnd('.', ' ');
        if (name == "") throw new FormatException("Give it a name first.");
        return Reserved().IsMatch(name) ? name + "_" : name;
    }

    [GeneratedRegex("""[<>:"/\\|?*\x00-\x1f]""")]
    private static partial Regex Forbidden();
    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
    /// <summary>Names that Windows keeps for devices.</summary>
    [GeneratedRegex(@"^(con|prn|aux|nul|com\d|lpt\d)$", RegexOptions.IgnoreCase)]
    private static partial Regex Reserved();
}
