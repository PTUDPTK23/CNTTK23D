namespace WebApi;

public sealed class RetryHandler(ILogger<RetryHandler> log) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        for (var attempt = 0; attempt <= 3; attempt++)
        {
            using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            attemptCts.CancelAfter(TimeSpan.FromSeconds(2));
            try
            {
                using var clone = await CloneAsync(request, cancellationToken);
                var response = await base.SendAsync(clone, attemptCts.Token);
                if ((int)response.StatusCode < 500 || attempt == 3) return response;
                var status = (int)response.StatusCode;
                response.Dispose();
                lastError = new HttpRequestException("HTTP " + status);
            }
            catch (Exception ex) when ((ex is HttpRequestException || ex is OperationCanceledException) && !cancellationToken.IsCancellationRequested)
            {
                lastError = ex;
                if (attempt == 3) break;
            }
            var delayMs = 1000 * (1 << attempt) + Random.Shared.Next(0, 250);
            log.LogWarning("{Tag} Thu lai lan {Attempt} sau {DelayMs} ms. Ly do: {Reason}",
                Shared.StudentInfo.Tag, attempt + 1, delayMs, lastError?.GetType().Name ?? "HTTP 5xx");
            await Task.Delay(delayMs, cancellationToken);
        }
        throw lastError ?? new HttpRequestException("Backend request failed.");
    }

    private static async Task<HttpRequestMessage> CloneAsync(HttpRequestMessage source, CancellationToken ct)
    {
        var copy = new HttpRequestMessage(source.Method, source.RequestUri) { Version = source.Version };
        foreach (var header in source.Headers) copy.Headers.TryAddWithoutValidation(header.Key, header.Value);
        if (source.Content is not null)
        {
            var content = new ByteArrayContent(await source.Content.ReadAsByteArrayAsync(ct));
            foreach (var header in source.Content.Headers) content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            copy.Content = content;
        }
        return copy;
    }
}
