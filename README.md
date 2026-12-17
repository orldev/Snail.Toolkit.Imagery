# Snail.Toolkit.Imagery

Typed client of Snail Imagery, the picture server: draws from words, draws from photos, cuts things out of pictures,
makes pictures larger, turns them and words about them into vectors, waits for the work and reads what came of it. The server runs the models on a Mac of your own; it lives in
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
            throw new InvalidOperationException(report.Failure?.Message);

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
CutoutRequest windows = new() { Boxes = [new Box(Left: 0.31, Top: 0.22, Right: 0.48, Bottom: 0.41)] };
CutoutReport report = await imagery.Cutouts.CutOutAsync(photo, windows, cancellationToken: cancellationToken);

foreach (Silhouette window in report.Silhouettes)
{
    byte[]? mask = await imagery.Cutouts.ReadSilhouetteAsync(report.Id, window.Number, SilhouetteVariant.Mask, cancellationToken);
}

await imagery.Cutouts.TryRemoveAsync(report.Id, cancellationToken);
```

Enlarging makes every side two to four times longer, and a model draws the details that were too small to see:

```csharp
EnlargementReport report = await imagery.Enlargements.EnlargeAsync(photo, new EnlargementRequest { Scale = 4 }, cancellationToken: cancellationToken);
byte[]? larger = await imagery.Enlargements.ReadPictureAsync(report.Id, cancellationToken: cancellationToken);

await imagery.Enlargements.TryRemoveAsync(report.Id, cancellationToken);
```

Embedding turns a batch of up to 64 pictures into vectors, near each other when the pictures are alike:

```csharp
EmbeddingReport report = await imagery.Embeddings.EmbedAsync(pictures, cancellationToken: cancellationToken);

foreach (Embedding embedding in report.Embeddings)
{
    if (embedding.Failure is null)
        Keep(files[embedding.Number - 1], embedding.Vector, report.Model, report.Revision);
}
```

Words become vectors that lie near the pictures they describe, so a text finds pictures:

```csharp
TextEmbeddingRequest words = new() { Texts = ["a red dress on a white wall"], Model = report.Model };
EmbeddingReport asked = await imagery.Embeddings.EmbedTextAsync(words, cancellationToken);
```

The server forgets finished work. A program that wants to know later how a picture was made keeps a history of its own: it
registers an `IHistoryStore`, and the client hands it an entry after every drawing, editing, cutout and enlargement that ended with
pictures. Where the entries lie is up to the program, a table of its database or a file:

```csharp
internal sealed class WorkHistory(IDbContextFactory<AppDatabase> databases) : IHistoryStore
{
    public async Task AddAsync(HistoryEntry entry, CancellationToken cancellationToken)
    {
        await using AppDatabase database = await databases.CreateDbContextAsync(cancellationToken);

        database.History.Add(entry);
        await database.SaveChangesAsync(cancellationToken);
    }
}

services.AddDbContextFactory<AppDatabase>(options => options.UseNpgsql(connection));
services.AddSingleton<IHistoryStore, WorkHistory>();
services.AddImagery(configuration);

Guid? drawing = PictureMark.Find(await File.ReadAllBytesAsync("cover.png", cancellationToken))?.Drawing;    // the id to look for
```

The client has a part for each kind of work: `Drawings`, `Cutouts`, `Enlargements`, `Embeddings`, and `Models` for what does the work. Each can be handed on alone:
a class that only cuts takes an `ICutouts` in its constructor, since `AddImagery` registers every part beside the client.

## What to know

- **The client picks the id.** `StartAsync(id, …)` of `Drawings`, `Cutouts` and `Enlargements`, and `Drawings.StartEditingAsync(id, …)`, can be
  sent again after a lost answer: the server finds the work it has instead of starting a second one. Keep the id with your own record, and the
  work survives a restart of your program too: ask `FindAsync(id)`.
- **The size may be left out.** From words alone a picture is then 1024 by 1024; from photos it keeps the shape of the first one.
- **Photos need a model that edits.** The server picks its usual one; a name in `DrawingRequest.Model` has to be of a model whose
  purpose is `ModelPurpose.Editing`. A server whose `Models.GetAllAsync` lists none takes no photos.
- **One work at a time.** Everything asked for waits in one line; `Urgency` decides who goes first and
  `QueuedAhead` of the report says how many are before you. A drawing from photos or an enlargement gives way to urgent work, twice at most: its state
  goes back to waiting, and it begins anew after that.
- **Failed work is an answer, not an exception.** `Failure` of the report carries the reason. An
  `ImageryException` means the server refused the call itself: `Error.Type` is a word of `ErrorTypes` to branch on.
- **What a cutout gives.** Every file is as large as the picture turned the right way up: the thing on transparency, its
  grey mask, or a small JPEG. `Silhouette.Number` is the number of its box; a box with nothing in it has no silhouette.
  `Coverage` says how much of the box is filled, so a caller decides what is too little.
- **What an enlargement gives.** The same picture with sharper edges and surfaces, at most `EnlargementLimits.MaxPixels` of it. What the small picture does not
  show is made up: lettering too small to read becomes other letters. What was transparent comes back on white. A megapixel of the result takes about 12 seconds.
- **What an embedding gives.** A vector of length 1 for each picture, so the sum of the products of two is the cosine between them.
  Only vectors of the same `Model` and `Revision` compare: keep both with the vectors, and name the model in the request. A picture that
  cannot be read has its own `Failure` and does not stop the others.
- **A text and a picture are never as close as two pictures.** The right text gives a low cosine as well, only a higher one than the wrong text: take the
  nearest pictures, and do not hold texts to a bound found for pictures. Say what a picture shows; any language will do.
- **Embedding does not stand in line** and leaves nothing on the server to remove. While the server has no room for it, such as during a drawing
  from photos, `EmbedAsync` and `EmbedTextAsync` ask again for as long as it takes, minutes at times: give it a token that ends when you no longer wait.
- **The history is yours.** `Kind` of an entry says what was done, and the rest how: the model and its revision, the words, steps and seeds of a drawing, the
  boxes of a cutout, the scale of an enlargement. The pictures it began with are not in it, since the client sees their bytes and not where they lie: the `Id` is that of
  the report, so a program adds to the entry what it knows itself. `DrawAsync`, `EditAsync`, `CutOutAsync` and `EnlargeAsync` record by themselves, and a program that
  follows its work with `StartAsync` and `FindAsync` makes the entry with `HistoryEntry.Of`. A cutout that found nothing has no entry, and neither has an embedding. A store that fails is a warning in the log: the pictures are answered in any case.
  Works that end side by side are handed to the store side by side, so it takes a `DbContext` of its own for each entry and does not share one. A drawn PNG names its drawing
  and no words, so it can be handed on; `PictureMark.Find` reads that name until some program writes the picture anew.
- **A picture that is sent has at most `ImageryLimits.MaxPictureBytes`**, 50 MB: a larger one is an `ArgumentOutOfRangeException` before anything is sent.
- **The words of one request have at most 100 000 characters together**, or it is the same exception. Within that the server has the last word: past
  `DrawingLimits.MaxPromptLength`, `EmbeddingLimits.MaxTexts` or `EmbeddingLimits.MaxTextLength` it answers with an `ImageryException` of type `arguments`.
- **`ImageryOptions.Timeout` covers the sending too.** Its 100 seconds are enough for 50 MB at 4 Mbit/s, and for three such photos at 12. On a slower line set it
  longer: a call that times out is taken for an outage and sends its files again from the beginning.
- **Pictures are kept for a limited time**, until `ExpiresAt` of the report. Read them, then remove the work.
- **`DrawAsync`, `EditAsync`, `CutOutAsync` and `EnlargeAsync` wait out a server that goes down under them** for `ImageryOptions.RetryTimeout`, a minute from its first
  silence unless set, and the first call is waited out too: a server that is off is reported once that time is over. Cancelling them
  removes the work from the server, and so does an exception of the `IProgress` they report to while it is unfinished; after an outage it stays there, and the exception names it: `exception.Data["WorkId"]` is the `Guid` to ask `FindAsync` for once the server is back. `ReadPictureAsync`,
  `ReadSilhouetteAsync`, `EmbedAsync`, `EmbedTextAsync` and `Models.InstallAsync` wait in the same way, and every silence is logged once when it begins and once when it ends.
- **No standard resilience handler.** The server holds a question for up to 50 seconds, and `AddStandardResilienceHandler` ends a try
  after 10. `DrawAsync`, `EditAsync`, `CutOutAsync`, `EnlargeAsync`, `EmbedAsync`, `EmbedTextAsync` and `Models.InstallAsync` ask again by themselves; a handler of your own has to let one try last as
  long as `ImageryOptions.Timeout`.
- **Models come and go.** `Models.GetAllAsync` says what each is for, which are installed, what each takes, who uses it and, in `UnusedSince`, whether
  nobody does; `Models.GetUnlistedAsync` names the weights on the server's disk that are of none of them. With a key that may
  manage models, `Models.InstallAsync` downloads one and `Models.TryRemoveAsync` deletes it; a model others still use is
  refused with `ErrorTypes.InUse` and their names, unless `evenIfUsed` is set. `Models.AddAsync` puts another model of Hugging Face on the list: the server finds its size and its license
  by itself, and refuses one it cannot run or one whose license forbids products. A model for something this version of the library does
  not know yet has the purpose `ModelPurpose.Unknown`.

The public API: [docs/reference](docs/reference). Built on [Snail.Sdk](https://github.com/orldev/Snail.Sdk): the rules,
the public API kept in `src/PublicAPI.*.txt`, validation against the last release, the shared workflows.
