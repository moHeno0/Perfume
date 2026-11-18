using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Perfume.Application.Abstractions;

namespace Perfume.Infrastructure.Media;

internal sealed class LocalImageStorage : IImageStorage
{
    // Only names we generate ourselves are ever touched on disk (blocks path traversal).
    private static readonly Regex SafeName =
        new(@"^[0-9a-f]{32}\.(jpg|png|webp)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly string _root;

    public LocalImageStorage(IConfiguration configuration, IHostEnvironment environment)
    {
        _root = MediaRoot.Resolve(configuration, environment);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(byte[] content, string extension, CancellationToken ct = default)
    {
        var fileName = Guid.NewGuid().ToString("N") + extension;

        if (!SafeName.IsMatch(fileName))
            throw new InvalidOperationException("Unsupported image extension.");

        await File.WriteAllBytesAsync(Path.Combine(_root, fileName), content, ct);
        return fileName;
    }

    public Task DeleteAsync(string fileName, CancellationToken ct = default)
    {
        if (SafeName.IsMatch(fileName))
        {
            var path = Path.Combine(_root, fileName);
            if (File.Exists(path))
                File.Delete(path);
        }

        return Task.CompletedTask;
    }
}
