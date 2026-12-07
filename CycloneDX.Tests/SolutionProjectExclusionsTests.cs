using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using System.Threading.Tasks;
using CycloneDX.Interfaces;
using CycloneDX.Models;
using CycloneDX.Services;
using Moq;
using Xunit;
using XFS = System.IO.Abstractions.TestingHelpers.MockUnixSupport;

namespace CycloneDX.Tests
{
    public class SolutionProjectExclusionsTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ExcludedProjectsAreNotTraversedAsSolutionRoots(bool referencedByKeptProject)
        {
            var solution = XFS.Path(@"c:\SolutionPath\Example.sln");
            var kept = XFS.Path(@"c:\SolutionPath\Kept.csproj");
            var excluded = XFS.Path(@"c:\SolutionPath\Excluded.csproj");
            var fileSystem = new MockFileSystem(new Dictionary<string, MockFileData>
            {
                [solution] = new MockFileData(@"
Project(""type"") = ""Kept"", ""Kept.csproj"", ""kept""
Project(""type"") = ""Excluded"", ""Excluded.csproj"", ""excluded""
")
            });
            var projectService = new Mock<IProjectFileService>();
            var references = new HashSet<DotnetDependency>();
            if (referencedByKeptProject)
                references.Add(new DotnetDependency { Name = "Excluded", Version = "1.0.0", Path = excluded });
            projectService.Setup(service => service.RecursivelyGetProjectReferencesAsync(kept)).ReturnsAsync(references);

            var service = new SolutionFileService(fileSystem, projectService.Object, new[] { @"Excluded\.csproj$" });
            var projects = await service.GetSolutionProjectReferencesAsync(solution);

            Assert.Contains(kept, projects);
            Assert.Equal(referencedByKeptProject, projects.Contains(excluded));
            projectService.Verify(s => s.RecursivelyGetProjectReferencesAsync(excluded), Times.Never);
        }
    }
}
