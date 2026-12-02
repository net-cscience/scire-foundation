using SCIRE.Foundation.Abstractions.Identity;

namespace SCIRE.Foundation.Runtime.Coordinates;

/// <summary>The stored media locator of a file-time point, independent of source registration.</summary>
public sealed class FileCoordinate : IIdentifiable
{
    private FileCoordinate() { }

    public Guid Id { get; private set; }
    public string Path { get; private set; } = null!;

    public FileCoordinate(Guid id, string path)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("A file axis requires an ID.", nameof(id));
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Id = id;
        Path = path;
    }
}
