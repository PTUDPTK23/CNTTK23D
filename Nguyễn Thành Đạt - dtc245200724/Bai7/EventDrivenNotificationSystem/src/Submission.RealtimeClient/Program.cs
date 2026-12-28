using System.Net;
using System.Net.Http.Json;
using Bai7.Common;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

using var http = new HttpClient { BaseAddress = new Uri(args.ElementAtOrDefault(0) ?? "http://localhost:5200") };
var hubBase = (args.ElementAtOrDefault(1) ?? "http://localhost:5300").TrimEnd('/');
await using var hub = new HubConnectionBuilder().WithUrl($"{hubBase}/hubs/submissions").WithAutomaticReconnect().Build();
var graded = new TaskCompletionSource<SubmissionNotification>(TaskCreationOptions.RunContinuationsAsynchronously);
var pendingId = 0;

hub.On<SubmissionNotification>("SubmissionGraded", notification =>
{
    if (notification.SubmissionId == Volatile.Read(ref pendingId))
        graded.TrySetResult(notification);
});
hub.Reconnected += async _ =>
{
    if (Volatile.Read(ref pendingId) is > 0 and var id)
        await hub.InvokeAsync("WatchSubmission", id);
};

await hub.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR: {hubBase}/hubs/submissions");

using var response = await http.PostAsJsonAsync("/api/submissions", new SubmitAssignmentRequest(1, StudentInfo.Mssv,
    "Pub/sub giup worker phat su kien va bao ket qua cho sinh vien qua SignalR."));
if (response.StatusCode != HttpStatusCode.Accepted)
{
    Console.Error.WriteLine($"{StudentInfo.Tag} Nop bai that bai: {(int)response.StatusCode}");
    return 1;
}

var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>()
    ?? throw new InvalidDataException("Phan hoi khong co ma bai nop.");
Volatile.Write(ref pendingId, accepted.SubmissionId);
Console.WriteLine($"{StudentInfo.Tag} Da nop submission {accepted.SubmissionId}, status={accepted.Status}");
await hub.InvokeAsync("WatchSubmission", accepted.SubmissionId);
Console.WriteLine($"{StudentInfo.Tag} Dang theo doi submission:{accepted.SubmissionId}, cho toi da 15 giay...");

try
{
    var notification = await graded.Task.WaitAsync(TimeSpan.FromSeconds(15));
    Console.WriteLine($"{StudentInfo.Tag} SignalR: submission {notification.SubmissionId} da cham xong, score={notification.Score}");
    return 0;
}
catch (TimeoutException)
{
    Console.WriteLine($"{StudentInfo.Tag} Qua thoi gian cho thong bao SubmissionGraded.");
    return 2;
}
