// Máy khách: nộp bài qua REST (5200), chờ điểm qua SignalR (5300).
//   dotnet run --project src/Submission.RealtimeClient
//   dotnet run --project src/Submission.RealtimeClient -- http://localhost:5200 http://localhost:5300
using System.Net;
using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var submissionApiUrl = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:5200";
var notificationApiUrl = args.Length > 1 ? args[1].TrimEnd('/') : "http://localhost:5300";

using var submissionHttp = new HttpClient { BaseAddress = new Uri(submissionApiUrl) };

// 1. Kết nối SignalR tới Notification.Api (không phải Submission.Api).
await using var connection = new HubConnectionBuilder()
    .WithUrl($"{notificationApiUrl}/hubs/submissions")
    .WithAutomaticReconnect()
    .Build();

// 2. Đăng ký hàm xử lý TRƯỚC khi nộp để không lỡ thông báo.
var gradedNotification = new TaskCompletionSource();
connection.On<SubmissionNotification>("SubmissionGraded", notification =>
{
    Console.WriteLine(
        $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] SignalR: submission {notification.SubmissionId} da cham xong, score={notification.Score}");
    gradedNotification.TrySetResult();
});

await connection.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR: {notificationApiUrl}/hubs/submissions");

// 3. Nộp bài qua REST, nhận 202 và mã bài nộp.
var request = new SubmitAssignmentRequest(
    AssignmentId: 1,
    StudentId: StudentInfo.Mssv,
    AnswerText: "Pub/sub giup worker phat su kien ma khong can biet dich vu nao se nhan.");

var response = await submissionHttp.PostAsJsonAsync("/api/submissions", request);
if (response.StatusCode != HttpStatusCode.Accepted)
{
    Console.WriteLine($"{StudentInfo.Tag} Nop bai that bai: {(int)response.StatusCode} {response.StatusCode}");
    return;
}

var accepted = await response.Content.ReadFromJsonAsync<SubmissionAcceptedResponse>();
Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Da nop submission {accepted!.SubmissionId}, status={accepted.Status}");

// 4. Vào nhóm theo dõi bài vừa nộp.
await connection.InvokeAsync("WatchSubmission", accepted.SubmissionId);
Console.WriteLine($"{StudentInfo.Tag} Dang theo doi submission:{accepted.SubmissionId}, cho toi da 15 giay...");

// 5. Chờ thông báo hoặc hết giờ.
var finished = await Task.WhenAny(gradedNotification.Task, Task.Delay(TimeSpan.FromSeconds(15)));
if (finished != gradedNotification.Task)
{
    Console.WriteLine($"{StudentInfo.Tag} Qua thoi gian cho thong bao SubmissionGraded.");
}
