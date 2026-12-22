using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>
/// The one place where interfaces are connected to real classes.
/// Start here to find out what is behind an interface.
/// </summary>
public static class ServiceSetup
{
    public static IServiceCollection AddInvoiceDecisioning(this IServiceCollection services, DataFiles data, AiModels models, IDocumentConverter converter, IAuditLog auditLog)
    {
        // What the program can do
        services.AddSingleton<InvoiceDecider>();
        services.AddSingleton<BatchDecider>();
        services.AddSingleton<AgentEvaluator>();
        AddWorkflow(services);

        // Policy, rules and their wording
        FindingTexts.Load(data.LoadFindingTexts());
        services.AddSingleton(data.LoadPolicy());
        services.AddSingleton<RuleBook>();

        // AI
        services.AddSingleton(new DocumentReader(models.Reader));
        services.AddSingleton(models.Judge);
        services.AddSingleton<VendorMatcher>();

        // Company systems
        var records = new CompanyRecords(data.LoadCompanyRecords());
        records.RestorePayments(auditLog.Records);
        services.AddSingleton(records);
        services.AddSingleton<ICompanyRecords>(records);
        services.AddSingleton<IPaymentSystem, InMemoryPaymentSystem>();
        services.AddSingleton<IApprovalQueue, InMemoryApprovalQueue>();
        services.AddSingleton(auditLog);

        // Documents and evaluation
        services.AddSingleton(converter);
        services.AddSingleton<DocumentImporter>();
        services.AddSingleton<IDocumentStore>(provider => new FileDocumentStore(data.DocumentsFolder, provider.GetRequiredService<DocumentImporter>()));
        services.AddSingleton<ISandboxFactory>(new SandboxFactory(data, models, converter));

        // Nothing is shown or logged by default. Program.cs replaces these.
        services.AddSingleton<IProgress<string>, NoProgress>();
        services.AddSingleton<ILogger>(NullLogger.Instance);
        services.AddSingleton(new SmartLogOptions());
        services.AddSingleton<SmartLogFilter>();
        services.AddSingleton<DecisionLogger>();
        return services;
    }

    /// <summary>Transient means a new object each time. Agent Framework needs new steps for every run.</summary>
    private static void AddWorkflow(IServiceCollection services)
    {
        services.AddTransient<InvoiceWorkflow>();
        services.AddSingleton<Func<InvoiceWorkflow>>(provider => provider.GetRequiredService<InvoiceWorkflow>);
        services.AddTransient<IngestStep>();
        services.AddTransient<ExtractStep>();
        services.AddTransient<VerifyStep>();
        services.AddTransient<MatchStep>();
        services.AddTransient<PolicyStep>();
        services.AddTransient<ApproveStep>();
        services.AddTransient<DenyStep>();
        services.AddTransient<RouteStep>();
        services.AddTransient<AuditStep>();
    }

    private sealed class NoProgress : IProgress<string>
    {
        public void Report(string value) { }
    }
}

/// <summary>Builds a complete new copy of the application, with an empty audit log, for each test invoice.</summary>
public sealed class SandboxFactory(DataFiles data, AiModels models, IDocumentConverter converter) : ISandboxFactory
{
    public Sandbox Create()
    {
        var auditLog = AuditLog.InMemory();
        var services = new ServiceCollection().AddInvoiceDecisioning(data, models, converter, auditLog).BuildServiceProvider();
        return new Sandbox(services.GetRequiredService<InvoiceDecider>(), auditLog);
    }
}
