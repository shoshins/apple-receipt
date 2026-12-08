#nullable enable

using System;
using System.IO;
using System.Text.Json.Nodes;

namespace Apple.Receipt.Verificator.Tests
{
    /// <summary>Sample documents written for these tests from the field lists in Apple's documentation.</summary>
    internal static class TestData
    {
        public const string BundleId = "com.example.app";
        public const long AppAppleId = 6400000001;

        public static string Read(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", name));

        public static string Edit(string json, Action<JsonObject> edit)
        {
            var node = JsonNode.Parse(json)!.AsObject();
            edit(node);
            return node.ToJsonString();
        }

        public static string Edit(string name, string path, string property, JsonNode? value) =>
            Edit(Read(name), root =>
            {
                var target = path.Length == 0 ? root : root[path]!.AsObject();
                target[property] = value;
            });
    }
}
