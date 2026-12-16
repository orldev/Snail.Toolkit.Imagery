# Snail.Toolkit.Imagery

Typed client of Snail Imagery, the picture server: draws from words, draws from photos, cuts things out of pictures,
makes pictures larger, waits for the work and reads what came of it. The server runs the models on a Mac of your own; it lives in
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
        DrawingReport report = await imagery.Drawings.DrawAsync(new DrawingRequest { Prompt = prompt, Width = 1024, Height = 768 }, cancellationToken: cancellationToken);

        if (report.State != DrawingState.Drawn)
            throw new InvalidOperationException(report.Failure?.Error);

        byte[]? picture = await imagery.Drawings.ReadPictureAsync(report.Id, 1, cancellationToken: cancellationToken);
        await imagery.Drawings.TryRemoveAsync(report.Id, cancellationToken);

        return picture;
    }
}
```

Drawing from photos takes the bytes of one to three PNG, JPEG or WebP files and words about them. What comes of it is a
drawing like any other, read and removed in the same way:

```csharp
DrawingRequest request = new() { Prompt = "The car of the first photo on the mountain road of the second, at dusk" };
DrawingReport report = await imagery.Drawings.EditAsync([car, road], request, cancellationToken: cancellationToken);
```

Cutting out takes the bytes of one such file. Without boxes it finds the subject of the picture, with boxes
the thing inside each:

```csharp
CutoutRequest windows = new() { Boxes = [new PictureBox(Left: 0.31, Top: 0.22, Right: 0.48, Bottom: 0.41)] };
CutoutReport report = await imagery.Cutouts.CutOutAsync(photo, windows, cancellationToken: cancellationToken);

foreach (Silhouette window in report.Silhouettes)
{
    byte[]? mask = await imagery.Cutouts.ReadSilhouetteAsync(report.Id, window.Number, SilhouetteForm.Mask, cancellationToken);
}

await imagery.Cutouts.TryRemoveAsync(report.Id, cancellationToken);
```

Enlarging makes every side two to four times longer, and a model draws the details that were too small to see:

```csharp
EnlargementReport report = await imagery.Enlargements.EnlargeAsync(photo, new EnlargementRequest { Scale = 4 }, cancellationToken: cancellationToken);
byte[]? larger = await imagery.Enlargements.ReadPictureAsync(report.Id, cancellationToken: cancellationToken);

await imagery.Enlargements.TryRemoveAsync(report.Id, cancellationToken);
```

The client has a part for each kind of work: `Drawings`, `Cutouts`, `Enlargements`, and `Models` for what does it. Each can be handed on alone:
a class that only cuts takes an `ICutouts`.

## What to know

- **The client picks the id.** `StartAsync(id, …)` of `Drawings`, `Cutouts` and `Enlargements`, and `Drawings.StartEditingAsync(id, …)`, can be
  sent again after a lost answer: the server finds the work it has instead of starting a second one. Keep the id with your own record, and the
  work survives a restart of your program too: ask `FindAsync(id)`.
- **The size may be left out.** From words alone a picture is then 1024 by 1024; from photos it keeps the shape of the first one.
- **Photos need a model that edits.** The server picks its usual one; a name in `DrawingRequest.Model` has to be of a model whose
  purpose is `ModelPurpose.Editing`. A server whose `Models.GetAllAsync` lists none takes no photos.
- **One work at a time.** Everything asked for waits in one line; `Urgency` decides who goes first and
  `Ahead` of the report says how many are before you.
- **Failed work is an answer, not an exception.** `Failure` of the report carries the reason. An
  `ImageryException` means the server refused the call itself: `Refusal.Type` is a word of `RefusalTypes` to branch on.
- **What a cutout gives.** Every file is as large as the picture turned the right way up: the thing on transparency, its
  grey mask, or a small JPEG. `Silhouette.Number` is the number of its box; a box with nothing in it has no silhouette.
  `Coverage` says how much of the box is filled, so a caller decides what is too little.
- **What an enlargement gives.** The same picture with sharper edges and surfaces, at most `EnlargementLimits.MostPixels` of it. What the small picture does not
  show is made up: lettering too small to read becomes other letters. What was transparent comes back on white. A megapixel of the result takes about 12 seconds.
- **Pictures are kept for a limited time**, until `KeptUntil` of the report. Read them, then remove the work.
- **`DrawAsync`, `EditAsync`, `CutOutAsync` and `EnlargeAsync` wait out a server that goes down under them** for `ImageryOptions.Patience`, a minute from its first
  silence unless set, and the first call is waited out too: a server that is off is reported once the patience is over. Cancelling them
  removes the work from the server; after a failure it stays there, so work whose id you kept can still be found. `ReadPictureAsync`,
  `ReadSilhouetteAsync` and `Models.InstallAsync` wait in the same way, and every silence is logged once when it begins and once when it ends.
- **No standard resilience handler.** The server holds a question for up to 50 seconds, and `AddStandardResilienceHandler` ends a try
  after 10. `DrawAsync`, `EditAsync`, `CutOutAsync`, `EnlargeAsync` and `Models.InstallAsync` ask again by themselves; a handler of your own has to let one try last as
  long as `ImageryOptions.Timeout`.
- **Models come and go.** `Models.GetAllAsync` says what each is for, which are installed, what each takes and who uses it. With a key that may
  manage models, `Models.InstallAsync` downloads one and `Models.TryRemoveAsync` deletes it; a model others still use is
  refused with `RefusalTypes.InUse` and their names, unless `evenIfUsed` is set. A model for something this version of the library does
  not know yet has the purpose `ModelPurpose.Unknown`.

The public API: [docs/reference](docs/reference). Built on [Snail.Sdk](https://github.com/orldev/Snail.Sdk): the rules,
the public API kept in `src/PublicAPI.*.txt`, validation against the last release, the shared workflows.
