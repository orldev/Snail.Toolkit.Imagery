# Snail.Toolkit.Imagery

Typed .NET client of Snail Imagery, a server that runs image models on a Mac of your own. It draws from words and from
photos, cuts things out of pictures, makes pictures larger, and turns pictures and texts into vectors. The client sends
the work, waits for it through restarts and lost connections, and reads the result. Native AOT ready.

It needs a running Snail Imagery server: its address and a key the server gave this client.

## Install

```bash
dotnet add package Snail.Toolkit.Imagery
```

```json
{ "Imagery": { "Address": "http://mini:11540", "ApiKey": "the key the server gave this client" } }
```

```csharp
using Snail.Toolkit.Imagery.Extensions;

services.AddImagery(configuration);   // the "Imagery" section, checked at startup
```

| Setting | Default | What it is |
| --- | --- | --- |
| `Address` | required | an http or https address |
| `ApiKey` | required | latin letters and digits |
| `Timeout` | 100 s | one HTTP call, sending included; has to be longer than 50 s |
| `RetryTimeout` | 1 min | how long a silent server is waited out; zero gives up at once |

## Draw

```csharp
public sealed class Covers(IImageryClient imagery)
{
    public async Task<byte[]?> DrawAsync(string prompt, CancellationToken cancellationToken)
    {
        DrawingRequest request = new() { Prompt = prompt, Width = 1024, Height = 768 };
        DrawingReport report = await imagery.Drawings.DrawAsync(request, cancellationToken: cancellationToken);

        if (report.State != DrawingState.Drawn)
            throw new InvalidOperationException(report.Failure?.Message);

        byte[]? picture = await imagery.Drawings.ReadPictureAsync(report.Id, 1, cancellationToken: cancellationToken);
        await imagery.Drawings.TryRemoveAsync(report.Id, cancellationToken);

        return picture;
    }
}
```

Drawings, cutouts and enlargements all go this way: ask, check the state, read, remove. The server keeps pictures until
`ExpiresAt` of the report. Without a size a picture is 1024 by 1024.

**From photos.** One to three PNG, JPEG or WebP files and words about them. The result is a drawing like any other; without
a size it keeps the shape of the first photo. The server needs a model whose purpose is `ModelPurpose.Editing`.

```csharp
DrawingRequest request = new() { Prompt = "The car of the first photo on the mountain road of the second, at dusk" };
DrawingReport report = await imagery.Drawings.EditAsync([car, road], request, cancellationToken: cancellationToken);
```

## Cut out

Without boxes it finds the subject of the picture, with boxes the thing inside each. Box sides are fractions of the picture.

```csharp
CutoutRequest windows = new() { Boxes = [new Box(Left: 0.31, Top: 0.22, Right: 0.48, Bottom: 0.41)] };
CutoutReport report = await imagery.Cutouts.CutOutAsync(photo, windows, cancellationToken: cancellationToken);

foreach (Silhouette window in report.Silhouettes)
{
    byte[]? mask = await imagery.Cutouts.ReadSilhouetteAsync(report.Id, window.Number, SilhouetteVariant.Mask, cancellationToken);
}
```

A silhouette is read as the thing on transparency, as a grey mask or as a small JPEG. Its `Number` is the number of its box; a box
with nothing in it has no silhouette. `Coverage` says how much of the box is filled, so you decide what is too little.

## Enlarge

Every side becomes two to four times longer, and a model draws the missing details.

```csharp
EnlargementReport report = await imagery.Enlargements.EnlargeAsync(photo, new EnlargementRequest { Scale = 4 }, cancellationToken: cancellationToken);
byte[]? larger = await imagery.Enlargements.ReadPictureAsync(report.Id, cancellationToken: cancellationToken);
```

The details are made up: lettering too small to read becomes other letters. Transparency comes back white.

## Search by meaning

Up to 64 pictures or texts become vectors of length 1, so the sum of the products of two is their cosine.

```csharp
EmbeddingReport pictures = await imagery.Embeddings.EmbedAsync(files, cancellationToken: cancellationToken);

foreach (Embedding embedding in pictures.Embeddings.Where(embedding => embedding.Failure is null))
    Keep(embedding.Number, embedding.Vector, pictures.Model, pictures.Revision);

TextEmbeddingRequest words = new() { Texts = ["a red dress on a white wall"], Model = pictures.Model };
EmbeddingReport asked = await imagery.Embeddings.EmbedTextAsync(words, cancellationToken);
```

- Only vectors of the same `Model` and `Revision` compare: keep both beside the vector.
- A text is never as close to a picture as another picture is. Take the nearest ones; do not reuse a threshold found for pictures.
- Nothing stays on the server. While it is busy the call asks again, for minutes at times: pass a token that ends when you
  stop waiting.

## Models

`Models.GetAllAsync` says what each model is for, whether it is installed and who uses it. With a key that may manage
models, `InstallAsync` downloads one, `AddAsync` puts one of Hugging Face on the list and `TryRemoveAsync` deletes one; a
model others use is refused with `ErrorTypes.InUse` unless `evenIfUsed` is set.

## Keep a history

The server forgets finished work. Register an `IHistoryStore`, and the client hands it an entry after every drawing, cutout
and enlargement that ended with pictures:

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

services.AddSingleton<IHistoryStore, WorkHistory>();
```

- Entries may arrive side by side, so do not share one `DbContext`.
- A store that fails is a warning in the log; the pictures are answered in any case.
- Work followed with `StartAsync` and `FindAsync` is not recorded by itself: make the entry with `HistoryEntry.Of`.
- `PictureMark.Find(bytes)?.Drawing` reads from a drawn PNG the id of its drawing. The prompt is not in the file.

## When something goes wrong

| What happens | What you get |
| --- | --- |
| the work failed | a report with `Failure`, not an exception |
| the server refused the call | `ImageryException`; branch on `Error.Type`, a word of `ErrorTypes` |
| a picture or a batch to embed over 50 MB, or over 100 000 characters of text in one request | `ArgumentOutOfRangeException`, before anything is sent |
| the server is silent longer than `RetryTimeout` | the error of the last try; a drawing, cutout or enlargement leaves its id in `exception.Data["WorkId"]` |
| you cancel, or your `IProgress` throws | the unfinished work is removed from the server |

After an outage that work stays on the server: ask `FindAsync` for that id once it is back. To survive a restart of your own
program, choose the id yourself and keep it: `StartAsync(id, …)` sent twice starts the work once.

## Good to know

- **All work but embedding waits in one line.** `Urgency` decides who goes first, `QueuedAhead` says how many are before
  you. Editing and enlarging may give way to urgent work, twice at most, and then begin anew.
- **No `AddStandardResilienceHandler`.** It ends a try after 10 seconds, and the server holds a question for up to 50. The
  client retries by itself; a handler of your own has to let one try last as long as `Timeout`.
- **On a slow line raise `Timeout`.** 100 seconds are enough for 50 MB at 4 Mbit/s. A call that times out is taken for an
  outage and sends its files again.
- **Take only the part you need.** `IDrawings`, `ICutouts`, `IEnlargements`, `IEmbeddings` and `IModels` are registered
  beside `IImageryClient`.

Every type and member is in
[the API reference](https://orldev.github.io/Snail.Toolkit.Imagery/reference/Snail.Toolkit.Imagery/). Built on
[Snail.Sdk](https://github.com/orldev/Snail.Sdk), released under the
[MIT license](https://github.com/orldev/Snail.Toolkit.Imagery/blob/master/LICENSE).
