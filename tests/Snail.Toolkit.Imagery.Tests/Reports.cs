namespace Snail.Toolkit.Imagery.Tests;

/// <summary>The answers of the server, as it writes them.</summary>
internal static class Reports
{
    public const string Missing = """{"error":"there is no such thing","hint":null,"type":"notFound"}""";

    private const string Broken = """{"error":"it broke","hint":null,"type":"engine"}""";

    public static string OfDrawing(string state, Guid id = default, int seed = 7) =>
        $$"""
        {
          "id": "{{id}}", "state": "{{state}}", "model": "m", "steps": 4, "urgency": "normal", "askedAt": "2026-12-16T10:00:00Z", "failure": {{FailureOf(state)}},
          "pictures": {{(string.Equals(state, "drawn", StringComparison.Ordinal) ? $$"""[{"number":1,"seed":{{seed}},"width":1024,"height":1024,"bytes":12}]""" : "[]")}}
        }
        """;

    public static string OfCutout(string state, Guid id = default) =>
        $$"""
        {
          "id": "{{id}}", "state": "{{state}}", "model": "m", "urgency": "normal", "width": 640, "height": 480, "askedAt": "2026-12-16T10:00:00Z", "failure": {{FailureOf(state)}},
          "silhouettes": {{(string.Equals(state, "cut", StringComparison.Ordinal) ? """[{"number":1,"coverage":0.25,"sureness":null}]""" : "[]")}}
        }
        """;

    public static string OfEnlargement(string state, Guid id = default) =>
        $$"""
        {
          "id": "{{id}}", "state": "{{state}}", "model": "m", "urgency": "normal", "width": 1280, "height": 960, "askedAt": "2026-12-16T10:00:00Z", "failure": {{FailureOf(state)}}
        }
        """;

    /// <summary>Of two pictures, the second of which cannot be read.</summary>
    public static string OfEmbeddings() =>
        """
        {
          "model": "m", "revision": "r1", "engine": "onnx 1", "dimensions": 3,
          "embeddings": [
            {"number":1,"vector":[0.6,-0.8,1.1754944E-38],"failure":null},
            {"number":2,"vector":[],"failure":{"error":"it is no picture","hint":null,"type":"arguments"}}
          ]
        }
        """;

    public static string OfRefusal(string type) => $$"""{"error":"it cannot be done","hint":null,"type":"{{type}}"}""";

    public static string OfInstalledModel(string purpose = "drawing") =>
        $$"""{"name":"z","title":"Z","purpose":"{{purpose}}","license":"MIT","isInstalled":true,"isDefault":false,"bytes":10,"revision":"r1"}""";

    public static string OfAbsentModel(string installation = "null") =>
        $$"""{"name":"z","title":"Z","purpose":"drawing","license":"MIT","isInstalled":false,"isDefault":false,"bytes":10,"revision":"r1","installation":{{installation}}}""";

    public static string OfModelOnItsWay(long doneBytes, string? failure = null) =>
        OfAbsentModel($$"""{"askedAt":"2026-12-16T10:00:00Z","doneBytes":{{doneBytes}},"failure":{{(failure is null ? "null" : $$"""{"error":"{{failure}}","hint":null,"type":"engine"}""")}}}""");

    private static string FailureOf(string state) => string.Equals(state, "failed", StringComparison.Ordinal) ? Broken : "null";
}
