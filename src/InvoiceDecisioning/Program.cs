using System.Text;
using InvoiceDecisioning.Application;
using InvoiceDecisioning.ConsoleApp;
using InvoiceDecisioning.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// How to run it. The AI model runs on this machine, in Ollama, unless you add --foundry.
//
//   dotnet run                                    the menu: pick an invoice, see the decision
//   dotnet run -- --file invoice.pdf              decide one invoice (PDF, scan, HTML or text)
//   dotnet run -- --batch <folder>                decide every invoice in a folder
//   dotnet run -- --convert <folder>              only convert documents to text files
//   dotnet run -- --eval [--repeat 3]             score the agent; exit code 1 if it doesn't pass
//   dotnet run -- --feedback overrides.jsonl      sort people's corrections into new test cases
//   dotnet run -- --verify-audit                  check that nobody has changed the audit log
//
//   --ollama <model>   use another local model
//   --foundry          use the model in Azure AI Foundry (see running-on-azure.md)

Console.OutputEncoding = Encoding.UTF8;

var command = new CommandLine(args);
var settings = new AppSettings { UseFoundry = command.Has("--foundry") };
if (command.ValueOf("--ollama") is { } otherModel) settings = settings with { OllamaModel = otherModel };

try
{
    // 1. Prepare the parts that depend on the settings.
    var data = new DataFiles(settings.DataFolder);
    var models = settings.UseFoundry
        ? AiModels.FromFoundry(settings.FoundryEndpoint, settings.FoundryDeployment)
        : AiModels.FromOllama(settings.OllamaEndpoint, settings.OllamaModel);
    var auditLog = await AuditLog.OpenAsync(new FileAuditStorage(settings.AuditFile));
    var status = new LiveStatus();
    using var loggers = LoggerFactory.Create(logging => logging.AddProvider(new FileLoggerProvider(settings.LogFile)));

    // 2. Connect everything.
    await using var services = new ServiceCollection()
        .AddInvoiceDecisioning(data, models, new DoclingConverter(settings.DoclingEndpoint), auditLog)
        .AddSingleton<IProgress<string>>(status)
        .AddSingleton(status)
        .AddSingleton(loggers.CreateLogger("InvoiceDecisioning.Decisions"))
        .AddSingleton(data)
        .AddSingleton(new EvaluationFiles())
        .AddSingleton<InteractiveScreen>()
        .AddSingleton<BatchScreen>()
        .AddSingleton<ConvertScreen>()
        .AddSingleton<EvaluationScreen>()
        .AddSingleton<FeedbackScreen>()
        .BuildServiceProvider();

    // 3. Do what was asked.
    if (command.ValueOf("--file") is { } file)
    {
        var document = await services.GetRequiredService<IDocumentStore>().LoadAsync(file);
        var decider = services.GetRequiredService<InvoiceDecider>();
        Screen.ShowDecision(await status.ShowWhileAsync(decider.DecideAsync(document)));
        return 0;
    }

    if (command.ValueOf("--batch") is { } folder)
        return await services.GetRequiredService<BatchScreen>().RunAsync(folder, models.Name, settings.LogFile);

    if (command.ValueOf("--convert") is { } originals)
        return await services.GetRequiredService<ConvertScreen>().RunAsync(originals, command.ValueOf("--to") ?? Path.Combine("out", "converted"));

    if (command.Has("--eval"))
    {
        var repeat = int.TryParse(command.ValueOf("--repeat"), out var times) ? times : 1;
        return await services.GetRequiredService<EvaluationScreen>().RunAsync(models.Name, repeat);
    }

    if (command.ValueOf("--feedback") is { } verdicts)
        return services.GetRequiredService<FeedbackScreen>().Run(verdicts);

    if (command.Has("--verify-audit"))
    {
        var report = AuditReport.For(auditLog);
        Screen.ShowAudit(report);
        return report.IsValid ? 0 : 1;
    }

    var modelIsLoaded = settings.UseFoundry
        ? Task.CompletedTask
        : AiModels.WarmUpAsync(settings.OllamaEndpoint, settings.OllamaModel);
    return await services.GetRequiredService<InteractiveScreen>().RunAsync(models.Name, modelIsLoaded);
}
catch (Exception ex) when (ex is InvalidDataException or ConverterUnavailableException or FileNotFoundException or DirectoryNotFoundException)
{
    // A file or the converter has a problem, so no invoice was decided.
    Screen.Problem($"Error: {ex.Message}");
    return 2;
}
catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException
                               or System.ClientModel.ClientResultException or Azure.Identity.AuthenticationFailedException)
{
    Screen.Problem($"Error: {ex.Message}");
    Screen.Detail(settings.UseFoundry
        ? "Check FOUNDRY_ENDPOINT and FOUNDRY_DEPLOYMENT, and that you ran 'az login'. See running-on-azure.md."
        : $"Is Ollama running, with the model pulled? Try: ollama pull {settings.OllamaModel}");
    return 2;
}
