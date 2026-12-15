using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Soenneker.Hashing.Blake3.Files.Abstract;
using Soenneker.Utils.Directory.Registrars;
using Soenneker.Utils.File.Registrars;
using Soenneker.Utils.MemoryStream.Registrars;

namespace Soenneker.Hashing.Blake3.Files.Registrars;

/// <summary>
/// Registration of <see cref="IBlake3FileUtil"/> and <see cref="Blake3FileUtil"/> with the DI container.
/// </summary>
public static class Blake3FileUtilRegistrar
{
    /// <summary>
    /// Registers <see cref="IBlake3FileUtil"/> and <see cref="Blake3FileUtil"/> as scoped.
    /// Also registers the memory stream, file, and directory utilities.
    /// </summary>
    /// <param name="services">Service collection that receives the registration.</param>
    /// <returns>The same service collection, so additional registrations can be chained.</returns>
    public static IServiceCollection AddBlake3FileUtilAsScoped(this IServiceCollection services)
    {
        services.AddMemoryStreamUtilAsScoped().AddFileUtilAsScoped()
                .AddDirectoryUtilAsScoped();

        services.TryAddScoped<IBlake3FileUtil, Blake3FileUtil>();
        return services;
    }

    /// <summary>
    /// Registers <see cref="IBlake3FileUtil"/> and <see cref="Blake3FileUtil"/> as singleton.
    /// Also registers the memory stream, file, and directory utilities.
    /// </summary>
    /// <param name="services">Service collection that receives the registration.</param>
    /// <returns>The same service collection, so additional registrations can be chained.</returns>
    public static IServiceCollection AddBlake3FileUtilAsSingleton(this IServiceCollection services)
    {
        services.AddMemoryStreamUtilAsSingleton().AddFileUtilAsSingleton()
                .AddDirectoryUtilAsSingleton();

        services.TryAddSingleton<IBlake3FileUtil, Blake3FileUtil>();
        return services;
    }
}
