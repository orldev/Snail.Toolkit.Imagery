# Snail.Toolkit.Imagery

Typed client of Snail Imagery, the picture server: asks for a drawing, waits for it and reads its pictures.
The server runs the models on a Mac of your own; it lives in
[Snail.MCP.Imagery](https://github.com/orldev/Snail.MCP.Imagery).

```csharp
services.AddImagery(configuration);   // the "Imagery" section
```

```json
{ "Imagery": { "Address": "http://mini:11540", "ApiKey": "the key the server gave this client" } }
```

```csharp
public sealed class Covers(IImageryClient imagery)
{
    public async Task<byte[]?> DrawAsync(string prompt, CancellationToken cancellationToken)
    {
        DrawingReport report = await imagery.DrawAsync(new DrawingRequest { Prompt = prompt, Width = 1024, Height = 768 }, cancellationToken: cancellationToken);

        if (report.State != DrawingState.Drawn)
            throw new InvalidOperationException(report.Failure?.Error);

        byte[]? picture = await imagery.ReadPictureAsync(report.Id, 1, cancellationToken: cancellationToken);
        await imagery.TryRemoveDrawingAsync(report.Id, cancellationToken);

        return picture;
    }
}
```

## What to know

- **The client picks the id.** `StartDrawingAsync(id, …)` can be sent again after a lost answer: the server finds the
  drawing it has instead of starting a second one. Keep the id with your own record, and the work survives a restart of
  your program too: ask `FindDrawingAsync(id)`.
- **One drawing at a time.** Everything asked for waits in one line; `Urgency` decides who goes first and
  `DrawingReport.Ahead` says how many are before you.
- **A failed drawing is an answer, not an exception.** `DrawingReport.Failure` carries the reason. An
  `ImageryException` means the server refused the call itself: `Refusal.Type` is a word of `RefusalTypes` to branch on.
- **Pictures are kept for a limited time**, until `DrawingReport.KeptUntil`. Read them, then remove the drawing.
- **`DrawAsync` waits out a server that is down** for `ImageryOptions.Patience`, a minute unless set; cancelling it
  removes the drawing from the server.

- **Models come and go.** `GetModelsAsync` says which are installed, what each takes and who uses it. With a key that may
  manage models, `InstallModelAsync` downloads one and `TryRemoveModelAsync` deletes it; a model others still use is
  refused with `RefusalTypes.InUse` and their names, unless `evenIfUsed` is set.

The public API: [docs/reference](docs/reference). Built on [Snail.Sdk](https://github.com/orldev/Snail.Sdk): the rules,
the public API kept in `src/PublicAPI.*.txt`, validation against the last release, the shared workflows.
