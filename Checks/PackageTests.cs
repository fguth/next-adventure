using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

namespace FieldUi
{
    internal static class PackageTests
    {
        public static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }

        public static void Run(string assembly, string title, string[] permissions, params string[] artwork)
        {
            CheckLog();
            var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
            var build = Path.Combine(root, "bin/Release/net472");
            var path = Path.Combine(build, assembly + ".bhm");
            using var zip = ZipFile.OpenRead(path);
            string[] files = [assembly + ".dll", assembly + ".pdb", "manifest.json", "ref/icon.png",
                "ref/hover.png", "ref/corner.png", ..artwork.Select(path => "ref/" + path)];
            Require(zip.Entries.Select(e => e.FullName).Order().SequenceEqual(files.Order()), "Unexpected package files");
            foreach (var file in files)
            {
                using var stream = zip.GetEntry(file).Open();
                using var copy = new MemoryStream();
                stream.CopyTo(copy);
                var source = Path.Combine(file.StartsWith(assembly) ? build : root, file);
                Require(File.ReadAllBytes(source).SequenceEqual(copy.ToArray()), "Stale package file " + file);
                if (file.EndsWith(".png"))
                    Require(copy.Length > 128 && copy.ToArray()[0] == 137, "Invalid sprite " + file);
                if (file.EndsWith(".jpg"))
                {
                    var image = copy.ToArray();
                    Require(image.Length > 128 && image[0] == 0xff && image[1] == 0xd8 &&
                        image[^2] == 0xff && image[^1] == 0xd9, "Invalid cover " + file);
                }
            }
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "manifest.json")));
            var manifest = json.RootElement;
            var dll = Path.Combine(build, assembly + ".dll");
            var identity = AssemblyName.GetAssemblyName(dll);
            Require(manifest.GetProperty("name").GetString() == "Quoxdoo's " + title, "Display name");
            Require(manifest.GetProperty("namespace").GetString() == "fguth." + assembly.ToLowerInvariant(), "Namespace");
            Require(manifest.GetProperty("contributors")[0].GetProperty("name").GetString() == "Quoxdoo", "Contributor");
            Require(manifest.GetProperty("package").GetString() == assembly + ".dll" &&
                identity.Name == assembly && identity.Version.ToString(3) == manifest.GetProperty("version").GetString(),
                "Assembly identity");
            var list = manifest.TryGetProperty("api_permissions", out var api)
                ? api.EnumerateObject().ToArray() : Array.Empty<JsonProperty>();
            Require(list.All(p => p.Value.GetProperty("optional").GetBoolean()) &&
                list.Select(p => p.Name).Order().SequenceEqual(permissions.Order()), "Unexpected permissions");
            using var pe = new PEReader(File.OpenRead(dll));
            var reader = pe.GetMetadataReader();
            var module = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Single(t =>
                t.BaseType.Kind == HandleKind.TypeReference &&
                reader.GetString(reader.GetTypeReference((TypeReferenceHandle)t.BaseType).Name) == "Module");
            Require((module.Attributes & TypeAttributes.Public) != 0, "Module must be public");
            Require(module.GetCustomAttributes().Any(h =>
            {
                var ctor = reader.GetCustomAttribute(h).Constructor;
                if (ctor.Kind != HandleKind.MemberReference) return false;
                var owner = reader.GetMemberReference((MemberReferenceHandle)ctor).Parent;
                return owner.Kind == HandleKind.TypeReference &&
                    reader.GetString(reader.GetTypeReference((TypeReferenceHandle)owner).Name) == "ExportAttribute";
            }), "Missing Blish export");
            Console.WriteLine($"Checked {assembly}.bhm v{identity.Version.ToString(3)} and UTC journal.");
        }

        private static void CheckLog()
        {
            var now = new DateTimeOffset(2026, 12, 17, 18, 59, 59, TimeSpan.FromHours(-5));
            var log = new FieldLog("damaged", now);
            log.Toggle("visit-1");
            log.Toggle("visit-2");
            log.Toggle("visit-1");
            log = new FieldLog(log.ToString(), now.ToUniversalTime());
            Require(!log.Contains("visit-1") && log.Contains("visit-2"), "Check and undo");
            Require(!new FieldLog(log.ToString(), now.AddSeconds(1)).Contains("visit-2"), "Reset while offline");
            Require(!log.ResetIfNeeded(now) && log.ResetIfNeeded(now.AddSeconds(1)) &&
                !log.Contains("visit-2"), "UTC daily reset while running");
        }
    }
}
