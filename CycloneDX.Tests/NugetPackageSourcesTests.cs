using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading.Tasks;
using CycloneDX.Models;
using CycloneDX.Services;
using Xunit;

namespace CycloneDX.Tests
{
    public class NugetPackageSourcesTests
    {
        [Fact]
        public async Task ConfigSkipsDisabledSourcesAndFallsBackWhenPackageIsMissing()
        {
            var root = Directory.CreateTempSubdirectory();
            try
            {
                CreatePackage(root.CreateSubdirectory("disabled"), "disabled");
                root.CreateSubdirectory("missing");
                var package = CreatePackage(root.CreateSubdirectory("available"), "available");
                var config = Path.Combine(root.FullName, "NuGet.config");
                File.WriteAllText(config, @"<configuration>
  <packageSources>
    <clear />
    <add key=""disabled"" value=""disabled"" />
    <add key=""missing"" value=""missing"" />
    <add key=""available"" value=""available"" />
  </packageSources>
  <disabledPackageSources>
    <add key=""disabled"" value=""true"" />
  </disabledPackageSources>
</configuration>");

                var service = new NugetV3ServiceFactory().Create(new RunOptions
                {
                    nugetConfigPath = config,
                    baseUrl = Path.Combine(root.FullName, "not-used")
                }, new FileSystem(), null, new List<string>());

                var component = await service.GetComponentAsync("Example", "1.0.0", null);

                Assert.Equal("available", component.Description);
                Assert.Equal(Convert.ToHexString(SHA512.HashData(File.ReadAllBytes(package))), Assert.Single(component.Hashes).Content);

                var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetComponentAsync("Absent", "1.0.0", null));
                Assert.IsType<FileNotFoundException>(error.InnerException);
            }
            finally
            {
                root.Delete(recursive: true);
            }
        }

        private static string CreatePackage(DirectoryInfo feed, string description)
        {
            var package = Path.Combine(feed.FullName, "Example.1.0.0.nupkg");
            using var archive = ZipFile.Open(package, ZipArchiveMode.Create);
            using var writer = new StreamWriter(archive.CreateEntry("Example.nuspec").Open());
            writer.Write($"<package><metadata><id>Example</id><version>1.0.0</version><authors>Test</authors><description>{description}</description></metadata></package>");
            return package;
        }
    }
}
