# Background Workers with Hangfire and Quartz.NET

[راهنمای فارسی](README.fa.md)

A small ASP.NET Core (.NET 10) demo that compares two common background-job approaches in one app:

- **Hangfire** for on-demand queued jobs (with retries and a dashboard)
- **Quartz.NET** for scheduled jobs (cron-based)

The sample records report completion in memory so the behavior is easy to observe.

## What this demo shows

- The difference between **queue-based background jobs** and **time-based scheduling**
- How Hangfire retries failed jobs (`AutomaticRetry(Attempts = 2)`)
- How Quartz cron triggers work (daily at `09:00 UTC`) and how missed runs are handled
- Why idempotency/deduplication still matters in background processing
- Why in-memory demos are useful for learning but not enough for production

## How this demo works

### Hangfire (on-demand queue)
- Endpoint: `POST /reports/{day}`
- Enqueues a `ReportWorker` job
- Job history is visible in the Hangfire dashboard: `http://127.0.0.1:5080/hangfire`
- Retries are enabled (up to 2 attempts)

### Quartz.NET (schedule)
- Job key: `daily-report`
- Cron trigger: `0 0 9 * * ?` (every day at **09:00 UTC**)
- Misfire policy: `DoNothing` (missed runs are skipped)
- Manual trigger endpoint: `POST /schedule/run-now`

### Shared result store (demo-only)
- Both workers write to the same in-memory `ReportRuns` ledger
- Ledger is keyed by report date (`DateOnly`)
- Only one completion is recorded per date in the current process

## Try it

With the .NET 10 SDK installed, run from this folder:

```sh
dotnet run
```

Then in another terminal:

```sh
curl -X POST http://127.0.0.1:5080/reports/2026-01-01
curl -X POST http://127.0.0.1:5080/reports/2026-01-01
curl -X POST http://127.0.0.1:5080/schedule/run-now
curl http://127.0.0.1:5080/reports
```

Give the workers a moment to finish, then call `GET /reports` again.

**What to expect**
- Two Hangfire jobs are queued for the same date (you can see both attempts in `/hangfire`)
- Only one completion entry is stored for `2026-01-01` (deduplicated by date)
- A Quartz run creates an entry for today's UTC date (if different)

## Project structure

- `Program.cs` — app setup, endpoints, Hangfire/Quartz configuration, in-memory ledger
- `Workers.csproj` — project dependencies
- `README.fa.md` — Persian guide

## Production notes

This is a learning demo, not a production-ready job system.

For production, consider:
- Persistent Hangfire storage (not in-memory)
- Durable uniqueness constraints for report generation (DB-level)
- Explicit retry policies for Quartz jobs too
- Observability (logs/metrics/alerts) for failed jobs
- Idempotent job handlers (safe re-execution)
- Multi-instance coordination (process-local dedupe is not enough)

## References

- [Hangfire documentation](https://docs.hangfire.io/en/latest/)
- [Quartz.NET documentation](https://www.quartz-scheduler.net/documentation/quartz-3.x/)
