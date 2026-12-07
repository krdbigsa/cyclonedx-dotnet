using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NuGet.Common;
using NuGet.Configuration;
using NuGet.Protocol;
using NuGet.Protocol.Core.Types;
using NuGet.Versioning;

namespace CycloneDX.Services
{
    internal sealed class NugetPackageSources
    {
        private readonly SourceRepository[] _repositories;

        internal NugetPackageSources(params SourceRepository[] repositories)
        {
            _repositories = repositories;
        }

        internal static NugetPackageSources FromConfig(string configPath)
        {
            var settings = Settings.LoadSpecificSettings(Path.GetDirectoryName(configPath), Path.GetFileName(configPath));
            var provider = new PackageSourceProvider(settings);
            return new NugetPackageSources(provider.LoadPackageSources()
                .Where(source => source.IsEnabled)
                .Select(source => Repository.Factory.GetCoreV3(source))
                .ToArray());
        }

        internal async Task CopyPackageAsync(string name, NuGetVersion version, MemoryStream destination,
            SourceCacheContext cache, ILogger logger, CancellationToken cancellationToken)
        {
            // Fall through when the feed does not have the package, not on feed or authentication errors.
            foreach (var repository in _repositories)
            {
                destination.SetLength(0);
                destination.Position = 0;
                var resource = await repository.GetResourceAsync<FindPackageByIdResource>(cancellationToken).ConfigureAwait(false);
                if (await resource.CopyNupkgToStreamAsync(name, version, destination, cache, logger, cancellationToken).ConfigureAwait(false))
                {
                    return;
                }
            }

            throw new FileNotFoundException($"Package '{name}.{version}' was not found in any enabled NuGet source.");
        }
    }
}
