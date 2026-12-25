???// ===== B??i 7 - PI 7.3: m??y kh??ch console ??? n???p b??i qua REST, ch??? k???t qu??? qua SignalR (M?? ngu???n 7.13) =====
using System.Net;
using System.Net.Http.Json;
using EduSubmit.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

var submissionApiUrl = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:5200";
var notificationApiUrl = args.Length > 1 ? args[1].TrimEnd('/') : "http://localhost:5300";

using var submissionHttp = new HttpClient { BaseAddress = new Uri(submissionApiUrl) };

// B?????c 1: m??? k???t n???i SignalR t???i Notification.Api (KH??NG ph???i t???i Submission.Api)
await using var connection = new HubConnectionBuilder()
    .WithUrl($"{notificationApiUrl}/hubs/submissions")
    .WithAutomaticReconnect()
    .Build();

// B?????c 2: ????ng k?? h??m x??? l?? TR?????C khi c?? th??ng b??o
var gradedNotification = new TaskCompletionSource();
connection.On<SubmissionNotification>("SubmissionGraded", notification =>
{
    Console.WriteLine(
        $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] SignalR: submission {notification.SubmissionId} da cham xong, score={notification.Score}");
    gradedNotification.TrySetResult();
});

await connection.StartAsync();
Console.WriteLine($"{StudentInfo.Tag} Da ket noi SignalR: {notificationApiUrl}/hubs/submissions");

// B?????c 3: n???p b??i qua REST -> 202 + m?? b??i n???p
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

// B?????c 4: v??o nh??m theo d??i b??i n???p n??y
await connection.InvokeAsync("WatchSubmission", accepted.SubmissionId);
Console.WriteLine($"{StudentInfo.Tag} Dang theo doi submission:{accepted.SubmissionId}, cho toi da 15 giay...");

// B?????c 5: ch??? th??ng b??o (ho???c h???t gi???)
var finished = await Task.WhenAny(gradedNotification.Task, Task.Delay(TimeSpan.FromSeconds(15)));
if (finished != gradedNotification.Task)
{
    Console.WriteLine($"{StudentInfo.Tag} Qua thoi gian cho thong bao SubmissionGraded.");
}
