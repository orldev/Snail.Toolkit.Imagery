namespace Snail.Toolkit.Imagery.Tests.Chaos;

/// <summary>The answers of the server, as it writes them.</summary>
internal static class Reports
{
    public static string OfDrawing(string state, Guid id = default, int seed = 7) =>
        $$"""
        {
          "id": "{{id}}", "state": "{{state}}", "model": "m", "steps": 4, "urgency": "normal", "askedAt": "2026-12-16T10:00:00Z",
          "pictures": {{(state == "drawn" ? $$"""[{"number":1,"seed":{{seed}},"width":1024,"height":1024,"bytes":12}]""" : "[]")}}
        }
        """;

    public static string OfCutout(string state) =>
        $$"""{"id":"{{Guid.Empty}}","state":"{{state}}","model":"m","urgency":"normal","width":640,"height":480,"askedAt":"2026-12-16T10:00:00Z"}""";

    public static string OfInstalledModel(string purpose = "drawing") =>
        $$"""{"name":"z","title":"Z","purpose":"{{purpose}}","license":"MIT","isInstalled":true,"isDefault":false,"bytes":10,"revision":"r1"}""";
}
