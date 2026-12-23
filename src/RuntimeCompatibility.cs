// Adapted from NativeMapTeleport (MIT, see notices).
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace MioCollect;

// Pure managed checks only. Do not add MioGame, native module, hook or menu access here.
internal static class RuntimeCompatibility
{
    internal const string ResourceName = "MioCollect.runtime-compatibility.json";
    private static readonly string[] RequiredFiles =
    [
        "mio.exe",
        "mio-mod-loader/MioBinds.dll",
        "mio-mod-loader/MioModLoader.dll",
        "mio-mod-loader/PolyHook2.NET.dll",
        "mods/MioModdingApi/MioModdingApi.dll"
    ];

    internal sealed record Result(bool Supported, string Reason);
    internal sealed record LoadedDependency(string RelativePath, string Location, bool IsDynamic = false)
    {
        internal static LoadedDependency Capture(string relativePath, Assembly assembly) =>
            new(relativePath, assembly.IsDynamic ? "" : assembly.Location, assembly.IsDynamic);
    }

    internal sealed class Manifest
    {
        public int SchemaVersion { get; set; }
        public string? Platform { get; set; }
        public GameBuild? Game { get; set; }
        public List<FileHash>? Files { get; set; }
    }
    internal sealed class GameBuild
    {
        public string? SteamAppId { get; set; }
        public string? SteamBuildId { get; set; }
        public string? DisplayBuild { get; set; }
    }
    internal sealed class FileHash
    {
        public string? Path { get; set; }
        public string? Sha256 { get; set; }
    }

    internal static Result CheckEmbedded(Assembly modAssembly, string? processPath,
        IReadOnlyCollection<LoadedDependency> loadedDependencies)
    {
        try
        {
            using Stream? manifest = modAssembly.GetManifestResourceStream(ResourceName);
            return Check(manifest, Path.GetDirectoryName(processPath ?? "") ?? "",
                processPath, loadedDependencies);
        }
        catch (Exception ex) { return Deny("verification error (" + ex.GetType().Name + ")"); }
    }

    internal static Result Check(Stream? manifestStream, string gameRoot, string? processPath,
        IReadOnlyCollection<LoadedDependency> loadedDependencies,
        bool? isWindows = null, Architecture? processArchitecture = null)
    {
        try
        {
            if (!(isWindows ?? OperatingSystem.IsWindows())
                || (processArchitecture ?? RuntimeInformation.ProcessArchitecture) != Architecture.X64)
                return Deny("platform requires windows-x64");
            if (manifestStream is null) return Deny("embedded compatibility manifest missing");
            using var buffer = new MemoryStream();
            byte[] chunk = new byte[4096];
            int count;
            while ((count = manifestStream.Read(chunk, 0, chunk.Length)) != 0)
            {
                if (buffer.Length + count > 32768) return Deny("compatibility manifest too large");
                buffer.Write(chunk, 0, count);
            }
            using JsonDocument document = JsonDocument.Parse(buffer.ToArray());
            if (HasDuplicateProperties(document.RootElement))
                return Deny("compatibility manifest has duplicate properties");
            Manifest? manifest = document.Deserialize<Manifest>(new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
            });
            if (manifest is null || manifest.SchemaVersion != 1 || manifest.Platform != "windows-x64"
                || manifest.Game is null || !Digits(manifest.Game.SteamAppId)
                || !Digits(manifest.Game.SteamBuildId)
                || string.IsNullOrWhiteSpace(manifest.Game.DisplayBuild)
                || manifest.Game.DisplayBuild.Length > 80)
                return Deny("compatibility manifest schema/build metadata invalid");
            if (manifest.Files is null || manifest.Files.Count != RequiredFiles.Length)
                return Deny("compatibility manifest required file set invalid");
            var expected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (FileHash file in manifest.Files)
            {
                if (file is null || !SafeRelativePath(file.Path)
                    || !RequiredFiles.Contains(file.Path!, StringComparer.OrdinalIgnoreCase)
                    || !ValidHash(file.Sha256) || !expected.TryAdd(file.Path!, file.Sha256!))
                    return Deny("compatibility manifest file path/hash invalid");
            }
            if (string.IsNullOrWhiteSpace(gameRoot) || string.IsNullOrWhiteSpace(processPath))
                return Deny("game process location unavailable");
            string root = Path.GetFullPath(gameRoot);
            string executable = Path.GetFullPath(Path.Combine(root, "mio.exe"));
            if (!string.Equals(executable, Path.GetFullPath(processPath), StringComparison.OrdinalIgnoreCase))
                return Deny("game process location does not match mio.exe");

            foreach ((string relative, string hash) in expected)
            {
                string absolute = Path.GetFullPath(Path.Combine(root, relative));
                if (!absolute.StartsWith(Path.TrimEndingDirectorySeparator(root)
                    + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    return Deny("file escapes game root: " + relative);
                Result result = CheckFile(absolute, hash, relative);
                if (!result.Supported) return result;
            }
            if (loadedDependencies is null || loadedDependencies.Count != RequiredFiles.Length - 1)
                return Deny("loaded dependency evidence missing");
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (LoadedDependency loaded in loadedDependencies)
            {
                if (loaded is null || loaded.RelativePath == "mio.exe"
                    || !expected.TryGetValue(loaded.RelativePath, out string? hash)
                    || !seen.Add(loaded.RelativePath))
                    return Deny("loaded dependency evidence invalid");
                if (loaded.IsDynamic || string.IsNullOrWhiteSpace(loaded.Location)
                    || !Path.IsPathFullyQualified(loaded.Location))
                    return Deny("loaded dependency location unavailable: " + loaded.RelativePath);
                // Shadow copies are acceptable only when their bytes match the embedded baseline.
                // A matching on-disk installation alone cannot approve a different loaded assembly.
                Result result = CheckFile(Path.GetFullPath(loaded.Location), hash,
                    "loaded " + loaded.RelativePath);
                if (!result.Supported) return result;
            }
            return new(true, $"supported {manifest.Game.DisplayBuild}"
                + $" Steam build {manifest.Game.SteamBuildId}; game + disk/loaded dependencies verified");
        }
        catch (JsonException) { return Deny("compatibility manifest JSON/schema invalid"); }
        catch (Exception ex) { return Deny("verification error (" + ex.GetType().Name + ")"); }
    }

    private static Result CheckFile(string absolute, string expectedHash, string label)
    {
        if (!File.Exists(absolute)) return Deny("missing file: " + label);
        for (string? segment = absolute; segment is not null; segment = Path.GetDirectoryName(segment))
        {
            if ((File.GetAttributes(segment) & FileAttributes.ReparsePoint) != 0)
                return Deny("reparse point rejected: " + label);
        }
        using FileStream file = File.Open(absolute, FileMode.Open, FileAccess.Read, FileShare.Read);
        string actual = Convert.ToHexString(SHA256.HashData(file));
        return actual.Equals(expectedHash, StringComparison.OrdinalIgnoreCase)
            ? new(true, "") : Deny("SHA256 mismatch: " + label);
    }

    private static bool SafeRelativePath(string? path) =>
        !string.IsNullOrWhiteSpace(path) && !Path.IsPathRooted(path)
        && !path.Contains('\\') && !path.Contains(':')
        && path.Split('/').All(part => part.Length != 0 && part is not "." and not ".."
            && part == part.Trim() && !part.EndsWith('.') && !part.Any(char.IsControl));
    private static bool ValidHash(string? hash) => hash is { Length: 64 }
        && hash.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F');
    private static bool Digits(string? value) => value is { Length: > 0 and <= 32 }
        && value.All(c => c is >= '0' and <= '9');
    private static Result Deny(string reason) => new(false, reason);

    private static bool HasDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (JsonProperty property in element.EnumerateObject())
                if (!names.Add(property.Name) || HasDuplicateProperties(property.Value)) return true;
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (JsonElement child in element.EnumerateArray())
                if (HasDuplicateProperties(child)) return true;
        return false;
    }
}
