using ArchSpec.Architecture.App;
using Microsoft.Extensions.DependencyInjection;

namespace ArchSpec.Cli;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length is 0 || args[0] is "--help" or "-h" or "help")
        {
            PrintHelp();
            return 0;
        }

        return args[0].ToLowerInvariant() switch
        {
            "check" or "verify" or "graph" or "watch" or "reverse" or "scaffold" => RunArchitecture(args),
            var unknown => Unknown(unknown),
        };
    }

    private static int RunArchitecture(string[] args)
    {
        var services = new ServiceCollection();
        services.AddArchitectureOracle();
        using var sp = services.BuildServiceProvider();
        return sp.GetRequiredService<ArchitectureOracleApp>().Run(args);
    }

    private static int Unknown(string command)
    {
        Console.Error.WriteLine($"Unknown command: {command}");
        PrintHelp();
        return 2;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
            asc — ArchSpec Architecture CLI

            Usage:
              asc check [<spec.as|.asproj>] [--slnx <path>]
              asc verify [<spec.as|.asproj>] [--slnx <path>] [--engine declared|archunitnet|roslyn]
              asc graph [<spec.as|.asproj>] [--color-by role|kind|group|layer] [--focus <layer>]
              asc watch [<spec.as|.asproj>]
              asc reverse <slnx-or-dir>
              asc scaffold <spec.as> [--out <dir>]
            """);
    }
}
