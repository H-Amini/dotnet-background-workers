using System.Collections.Concurrent;
using Hangfire;
using Quartz;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHangfire(config => config.UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings().UseInMemoryStorage());
builder.Services.AddHangfireServer();
builder.Services.AddSingleton<ReportRuns>();
builder.Services.AddTransient<ReportWorker>();

var reportJob = new JobKey("daily-report");
builder.Services.AddQuartz(quartz =>
{
    quartz.AddJob<ScheduledReport>(job => job.WithIdentity(reportJob));
    quartz.AddTrigger(trigger => trigger.ForJob(reportJob).WithIdentity("daily-report-utc")
        .WithCronSchedule("0 0 9 * * ?", cron => cron.InTimeZone(TimeZoneInfo.Utc)
            .WithMisfireHandlingInstructionDoNothing()));
});
builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);

var app = builder.Build();
app.MapHangfireDashboard("/hangfire");
app.MapPost("/reports/{day}", (DateOnly day, IBackgroundJobClient queue) =>
{
    var id = queue.Enqueue<ReportWorker>(job => job.Run(day, "hangfire", CancellationToken.None));
    return Results.Accepted(value: new { jobId = id });
});
app.MapPost("/schedule/run-now", async (ISchedulerFactory factory, CancellationToken cancellation) =>
{
    var scheduler = await factory.GetScheduler(cancellation);
    await scheduler.TriggerJob(reportJob, cancellation);
    return Results.Accepted();
});
app.MapGet("/reports", (ReportRuns runs) => runs.Snapshot());
app.Run("http://127.0.0.1:5080");

public sealed record ReportRun(DateOnly Day, string Source, DateTimeOffset CompletedAt);

public sealed class ReportRuns
{
    private readonly ConcurrentDictionary<DateOnly, ReportRun> _completed = new();

    public bool Record(ReportRun run) => _completed.TryAdd(run.Day, run);

    public ReportRun[] Snapshot() => _completed.Values.OrderBy(run => run.Day).ToArray();
}

public sealed class ReportWorker(ReportRuns runs, ILogger<ReportWorker> logger)
{
    [AutomaticRetry(Attempts = 2)]
    public Task Run(DateOnly day, string source, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        if (runs.Record(new ReportRun(day, source, DateTimeOffset.UtcNow)))
            logger.LogInformation("Recorded demo report for {Day} via {Source}", day, source);
        else
            logger.LogInformation("Skipped duplicate report for {Day} via {Source}", day, source);

        return Task.CompletedTask;
    }
}

[DisallowConcurrentExecution]
public sealed class ScheduledReport(ReportWorker worker) : IJob
{
    public Task Execute(IJobExecutionContext context)
    {
        var day = DateOnly.FromDateTime(context.ScheduledFireTimeUtc
            .GetValueOrDefault(context.FireTimeUtc).UtcDateTime);
        return worker.Run(day, "quartz", context.CancellationToken);
    }
}
