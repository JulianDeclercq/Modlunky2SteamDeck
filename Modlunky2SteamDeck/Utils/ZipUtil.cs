using System.IO.Compression;
using System.Reflection;

namespace Modlunky2SteamDeck.Utils;

public static class ZipUtil
{
    // Grid images are named after the app id of the shortcut they belong to
    public static void UnzipGridImages(string embeddedResource, string targetPath, string oldAppId, string newAppId)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(embeddedResource)
                           ?? throw new Exception($"Failed to read embedded resource: {embeddedResource}");

        Directory.CreateDirectory(targetPath);
        using var archive = new ZipArchive(stream);
        foreach (var entry in archive.Entries)
            entry.ExtractToFile(Path.Combine(targetPath, entry.Name.Replace(oldAppId, newAppId)), true);

        Console.WriteLine($"Added grid images to {targetPath}");
    }
}
