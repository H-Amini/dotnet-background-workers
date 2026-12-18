# Background workers with Hangfire and Quartz.NET

[راهنمای فارسی](README.fa.md)

One ASP.NET Core app compares two ways to run a daily reporting task. The sample records report completion in memory.

- **Hangfire** queues an on-demand report for processing by a background server. It exposes job history through a local dashboard and retries failures up to twice.
- **Quartz.NET** runs the report every day at 09:00 UTC. Its trigger skips missed runs. A manual trigger lets you exercise the same job without waiting.
- Both workers share a thread-safe ledger keyed by report date. Only one completion is recorded per date within the current process.

## Try it

With the .NET 10 SDK, run `dotnet run` from this folder.

```sh
curl -X POST http://127.0.0.1:5080/reports/2026-01-01
curl -X POST http://127.0.0.1:5080/reports/2026-01-01
curl -X POST http://127.0.0.1:5080/schedule/run-now
curl http://127.0.0.1:5080/reports
```

Allow the workers a moment to finish, then repeat the GET. Expect one entry for January 1, 2026 and one for today in UTC, assuming those dates differ. Open `http://127.0.0.1:5080/hangfire` to inspect the two queued attempts.

For production, use persistent job storage and a durable uniqueness constraint for report generation. The in-memory demo discards jobs and results on restart. Quartz failures need their own retry policy.

[Hangfire documentation](https://docs.hangfire.io/en/latest/) · [Quartz.NET documentation](https://www.quartz-scheduler.net/documentation/quartz-3.x/)
