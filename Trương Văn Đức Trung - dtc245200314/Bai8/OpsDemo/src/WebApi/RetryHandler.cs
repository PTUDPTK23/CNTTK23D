public sealed class RetryHandler(ILogger<RetryHandler> log) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using var total = CancellationTokenSource.CreateLinkedTokenSource(ct);
        total.CancelAfter(TimeSpan.FromSeconds(15));
        var body = request.Content == null ? null : await request.Content.ReadAsByteArrayAsync(total.Token);
        for (int attempt = 0; ; attempt++)
        {
            using var copy = new HttpRequestMessage(request.Method, request.RequestUri);
            foreach (var h in request.Headers) copy.Headers.TryAddWithoutValidation(h.Key, h.Value);
            if (body != null)
            {
                copy.Content = new ByteArrayContent(body);
                foreach (var h in request.Content!.Headers) copy.Content.Headers.TryAddWithoutValidation(h.Key, h.Value);
            }
            using var single = CancellationTokenSource.CreateLinkedTokenSource(total.Token);
            single.CancelAfter(TimeSpan.FromSeconds(2));
            string reason;
            try
            {
                var response = await base.SendAsync(copy, single.Token);
                if (((int)response.StatusCode < 500 && (int)response.StatusCode != 408 && (int)response.StatusCode != 429) || attempt == 3)
                    return response;
                reason = $"HTTP {(int)response.StatusCode}";
                response.Dispose();
            }
            catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !total.IsCancellationRequested))
            {
                reason = ex is OperationCanceledException ? "TimeoutRejectedException" : ex.GetType().Name;
                if (attempt == 3) throw new TimeoutException($"Het so lan thu: {reason}", ex);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new TimeoutException("Het 15 giay cho toan bo yeu cau.");
            }
            var delay = TimeSpan.FromMilliseconds(1000 * Math.Pow(2, attempt) * (0.9 + Random.Shared.NextDouble() * 0.2));
            log.LogWarning("{Tag} Thu lai lan {Attempt} sau {DelayMs} ms. Ly do: {Reason}",
                StudentInfo.Tag, attempt + 1, (int)delay.TotalMilliseconds, reason);
            try { await Task.Delay(delay, total.Token); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new TimeoutException("Het 15 giay cho toan bo yeu cau."); }
        }
    }
}
