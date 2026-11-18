namespace Perfume.Application.Abstractions;

public interface IImageStorage
{
    /// <summary>Stores the bytes under a new random name and returns that file name.</summary>
    Task<string> SaveAsync(byte[] content, string extension, CancellationToken ct = default);

    Task DeleteAsync(string fileName, CancellationToken ct = default);
}
