
namespace InvoiceDecisioning.ConsoleApp;

/// <summary>What the user typed after "dotnet run --".</summary>
public sealed class CommandLine(string[] args)
{
    public bool Has(string option) => args.Contains(option);

    /// <summary>The word after an option, for example the path in "--file invoice.txt".</summary>
    public string? ValueOf(string option)
    {
        var next = Array.IndexOf(args, option) + 1;
        return next > 0 && next < args.Length && !args[next].StartsWith("--") ? args[next] : null;
    }
}
