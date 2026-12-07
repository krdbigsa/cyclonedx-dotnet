using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CycloneDX.Services
{
    internal static class SolutionProjectExclusions
    {
        // Filter entry points only; retained projects can still bring in references to excluded projects.
        internal static async Task ApplyAsync(HashSet<string> projects, string[] patterns)
        {
            if (patterns == null || patterns.Length == 0)
                return;

            var excludedProjects = projects.Where(project => patterns.Any(pattern => Regex.IsMatch(project, pattern))).ToArray();
            if (excludedProjects.Length == 0)
                return;

            projects.ExceptWith(excludedProjects);
            Console.WriteLine();
            Console.WriteLine("» Excluded projects by provided regexes:");
            foreach (var project in excludedProjects)
            {
                Console.WriteLine($"  {project}");
            }

            await Console.Out.FlushAsync().ConfigureAwait(false);
        }
    }
}
