public record CreateJob(string Title);
public record BackendTask(int JobId, string Title);
public record BackendResult(int TaskNo, int JobId, string Title, bool Replay = false);
public record Fault(string Mode, int Count = 1, int DelayMs = 3000);

public static class HealthProbe
{
    public static async Task<int> RunAsync()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        try { return (await client.GetAsync("http://localhost:8080/health")).IsSuccessStatusCode ? 0 : 1; }
        catch (HttpRequestException) { return 1; }
        catch (OperationCanceledException) { return 1; }
    }
}
