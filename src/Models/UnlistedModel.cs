namespace Snail.Toolkit.Imagery.Models;

/// <summary>Weights on the server's disk that are of no model on its list.</summary>
/// <param name="Repository">Their repository at Hugging Face, as owner/name.</param>
/// <param name="Bytes">What they take on the disk.</param>
public sealed record UnlistedModel(string Repository, long Bytes);
