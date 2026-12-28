// Retry cho lỗi tạm thời. Mỗi lần tối đa 2 giây, cả chuỗi tối đa 15 giây.
public sealed class RetryHandler(ILogger<RetryHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var total = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        total.CancelAfter(TimeSpan.FromSeconds(15));
        var content = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(total.Token);
        for (int attempt = 0; ; attempt++)
        {
            using var copy = new HttpRequestMessage(request.Method, request.RequestUri);
            foreach (var header in request.Headers) copy.Headers.TryAddWithoutValidation(header.Key, header.Value);
            if (content is not null)
            {
                copy.Content = new ByteArrayContent(content);
                foreach (var header in request.Content!.Headers)
                    copy.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(total.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            string reason;
            try
            {
                var response = await base.SendAsync(copy, timeout.Token);
                int status = (int)response.StatusCode;
                if (attempt >= 3 || !(status >= 500 || status == 408 || status == 429)) return response;
                reason = $"HTTP {status}";
                response.Dispose();
            }
            catch (HttpRequestException ex) when (attempt < 3 && !total.IsCancellationRequested)
            { reason = ex.GetType().Name; }
            catch (OperationCanceledException) when (!total.IsCancellationRequested && timeout.IsCancellationRequested)
            {
                if (attempt >= 3) throw new TimeoutException("Moi lan cho qua 2 giay.");
                reason = "Timeout";
            }
            var delay = TimeSpan.FromMilliseconds(1000 * Math.Pow(2, attempt) + Random.Shared.Next(0, 251));
            logger.LogWarning("{Tag} Thu lai lan {Attempt} sau {DelayMs} ms. Ly do: {Reason}",
                StudentInfo.Tag, attempt + 1, delay.TotalMilliseconds, reason);
            await Task.Delay(delay, total.Token);
        }
    }
}
