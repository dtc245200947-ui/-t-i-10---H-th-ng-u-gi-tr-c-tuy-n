public sealed class DemoWorkerService(
    ILogger<DemoWorkerService> logger) : BackgroundService
{
    private int _taskCount;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        logger.LogInformation("Worker started. PID={PID}",
            Environment.ProcessId);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                // Mo phong mot task ngan, cho hoan thanh task hien tai.
                await Task.Delay(TimeSpan.FromSeconds(1));
                _taskCount++;
                logger.LogInformation("Processed #{TaskCount} at {Time}",
                    _taskCount, DateTimeOffset.UtcNow);
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Dung binh thuong, khong coi la loi.
        }
        finally
        {
            logger.LogInformation("Worker exited. Count={Count}", _taskCount);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Worker stopping. Count={Count}", _taskCount);
        await base.StopAsync(cancellationToken);
    }
}
