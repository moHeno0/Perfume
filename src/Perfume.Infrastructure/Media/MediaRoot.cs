using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Perfume.Infrastructure.Media;

public static class MediaRoot
{
    /// <summary>
    /// Folder where uploaded product images live. Outside wwwroot on purpose:
    /// files are only exposed through the controlled /media static-file mapping.
    /// Override with the "Media:RootPath" setting (e.g. a persistent disk in production).
    /// </summary>
    public static string Resolve(IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = configuration["Media:RootPath"];

        var path = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(environment.ContentRootPath, "App_Data", "media")
            : configured;

        return Path.GetFullPath(path);
    }
}
