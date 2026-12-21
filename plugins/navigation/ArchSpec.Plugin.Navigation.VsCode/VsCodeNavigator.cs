using System.Diagnostics;
using ArchSpec.Abstractions.Navigation;

namespace ArchSpec.Plugin.Navigation.VsCode;

public sealed class VsCodeNavigator : ICodeNavigator
{
    public string Id => "vscode";
    public string DisplayName => "VS Code";

    public Task<CodeNavigationResult> OpenAsync(CodeNavigationRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.FilePath))
            return Task.FromResult(new CodeNavigationResult(false, "File path is empty."));

        var exePath = ResolveVsCodeExecutable();
        if (exePath is null)
            return Task.FromResult(new CodeNavigationResult(false, "VS Code executable not found."));

        var targetFile = Path.GetFullPath(request.FilePath);
        var gotoTarget = request.Line is > 0
            ? (request.Column is > 0 ? $"{targetFile}:{request.Line}:{request.Column}" : $"{targetFile}:{request.Line}")
            : targetFile;

        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        if (!string.IsNullOrWhiteSpace(request.SolutionOrRootPath))
        {
            var root = File.Exists(request.SolutionOrRootPath)
                ? Path.GetDirectoryName(Path.GetFullPath(request.SolutionOrRootPath))
                : Path.GetFullPath(request.SolutionOrRootPath);
            if (!string.IsNullOrWhiteSpace(root) && Directory.Exists(root))
                psi.ArgumentList.Add(root);
        }

        psi.ArgumentList.Add("--goto");
        psi.ArgumentList.Add(gotoTarget);

        try
        {
            Process.Start(psi);
            return Task.FromResult(new CodeNavigationResult(true));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new CodeNavigationResult(false, ex.Message));
        }
    }

    private static string? ResolveVsCodeExecutable()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var candidates = new[]
        {
            Path.Combine(localAppData, "Programs", "Microsoft VS Code", "Code.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft VS Code", "Code.exe"),
            Path.Combine(localAppData, "Programs", "Microsoft VS Code", "bin", "code.cmd"),
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
                return candidate;
        }

        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var exe = Path.Combine(dir.Trim(), "Code.exe");
            if (File.Exists(exe))
                return exe;
            var cmd = Path.Combine(dir.Trim(), "code.cmd");
            if (File.Exists(cmd))
                return cmd;
        }

        return null;
    }
}
