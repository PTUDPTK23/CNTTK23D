using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

using var http = new HttpClient();
await using var hub = new HubConnectionBuilder()
    .WithUrl((Environment.GetEnvironmentVariable("NotificationUrl") ?? "http://localhost:5300") + "/hubs/submissions").Build();
var completion = new TaskCompletionSource<SubmissionGraded>(TaskCreationOptions.RunContinuationsAsynchronously);
using var handler = hub.On<SubmissionGraded>("SubmissionGraded",
    message => { completion.TrySetResult(message); });
await hub.StartAsync();
var request = new SubmissionRequest(1, StudentInfo.Mssv,
    "Su kien la mot su that da xay ra, publisher khong biet ai nhan.");
using var response = await http.PostAsJsonAsync("http://localhost:5200/api/submissions", request);
response.EnsureSuccessStatusCode();
var received = await response.Content.ReadFromJsonAsync<AcceptedSubmission>()
    ?? throw new InvalidOperationException("API khong tra ma bai.");
Console.WriteLine($"{StudentInfo.Tag} Da nop submission {received.SubmissionId}, HTTP {(int)response.StatusCode}");
await hub.InvokeAsync("WatchSubmission", received.SubmissionId);
try
{
    var graded = await completion.Task.WaitAsync(TimeSpan.FromSeconds(15));
    Console.WriteLine($"{StudentInfo.Tag} SignalR: submission {graded.SubmissionId} da cham xong, score={graded.Score}");
}
catch (TimeoutException)
{
    Console.WriteLine($"{StudentInfo.Tag} Qua thoi gian cho SignalR: {received.SubmissionId}");
    Environment.ExitCode = 1;
}

record AcceptedSubmission(int SubmissionId);
