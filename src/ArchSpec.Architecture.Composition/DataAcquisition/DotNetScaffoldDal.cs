using System.Diagnostics;
using ArchSpec.Architecture;

namespace ArchSpec.Architecture.DataAcquisition;

/// <summary>DAL adapter executing <see cref="ScaffoldPlan"/> via standard <c>dotnet</c> CLI.</summary>
public sealed class DotNetScaffoldDal : IScaffoldExecutor
{
    public ScaffoldExecutionSummary Execute(ScaffoldPlan plan, string outputRoot, bool overwrite = false)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputRoot);

        var root = Path.GetFullPath(outputRoot);
        Directory.CreateDirectory(root);

        var slnxPath = Path.Combine(root, plan.SolutionRelativePath);
        if (!File.Exists(slnxPath) || overwrite)
        {
            var forceFlag = overwrite && File.Exists(slnxPath) ? "--force" : "";
            RunDotNet(root, $"new sln --name \"{plan.SolutionName}\" --format slnx --output \"{root}\" {forceFlag}".Trim());
        }

        var created = 0;
        var pathByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var proj in plan.Projects)
        {
            var csprojPath = Path.Combine(root, proj.RelativeProjectPath.Replace('/', Path.DirectorySeparatorChar));
            var projDir = Path.GetDirectoryName(csprojPath)!;
            pathByName[proj.ProjectName] = csprojPath;

            if (!File.Exists(csprojPath) || overwrite)
            {
                Directory.CreateDirectory(projDir);
                var forceFlag = overwrite && File.Exists(csprojPath) ? "--force" : "";
                RunDotNet(
                    projDir,
                    $"new classlib --name \"{proj.ProjectName}\" --framework \"{proj.TargetFramework}\" --no-restore --output \"{projDir}\" {forceFlag}".Trim());
                created++;
            }

            RunDotNet(
                root,
                $"sln \"{slnxPath}\" add \"{csprojPath}\" --solution-folder \"{plan.SourceFolder}\"");
        }

        var refsAdded = 0;
        foreach (var reference in plan.References)
        {
            if (!pathByName.TryGetValue(reference.FromProject, out var fromPath)
                || !pathByName.TryGetValue(reference.ToProject, out var toPath))
            {
                continue;
            }

            RunDotNet(root, $"add \"{fromPath}\" reference \"{toPath}\"");
            refsAdded++;
        }

        return new ScaffoldExecutionSummary(slnxPath, created, refsAdded);
    }

    private static void RunDotNet(string workingDir, string arguments)
    {
        var (exe, prefix) = ResolveDotNetCommand();
        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = string.IsNullOrEmpty(prefix) ? arguments : $"{prefix} {arguments}",
            WorkingDirectory = workingDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException($"Failed to start '{exe}'.");
        var stdout = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit();

        if (proc.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"dotnet {arguments} failed (exit {proc.ExitCode}): {stderr}{Environment.NewLine}{stdout}".Trim());
        }
    }

    private static (string Exe, string Prefix) ResolveDotNetCommand()
    {
        var dotnetExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(dotnetExe) || !File.Exists(dotnetExe))
            dotnetExe = "dotnet";

        var hostSdkRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "sdk");
        if (Directory.Exists(hostSdkRoot))
        {
            var latestSdkDll = Directory.EnumerateDirectories(hostSdkRoot)
                .Select(d => (Dir: d, Ver: ParseSdkVersion(Path.GetFileName(d))))
                .OrderByDescending(x => x.Ver)
                .Select(x => Path.Combine(x.Dir, "dotnet.dll"))
                .FirstOrDefault(File.Exists);

            if (latestSdkDll is not null)
                return ("dotnet", $"exec \"{latestSdkDll}\"");
        }

        return (dotnetExe, "");
    }

    private static Version ParseSdkVersion(string folderName)
    {
        var dash = folderName.IndexOf('-', StringComparison.Ordinal);
        var core = dash >= 0 ? folderName[..dash] : folderName;
        return Version.TryParse(core, out var v) ? v : new Version(0, 0);
    }
}
