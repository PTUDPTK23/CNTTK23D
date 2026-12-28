using Microsoft.AspNetCore.SignalR.Client;
using System.Net.Http.Json;

var api = args.ElementAtOrDefault(0) ?? "http://submission-api:8080";
var notify = args.ElementAtOrDefault(1) ?? "http://notification-api:8080";
var hub = new HubConnectionBuilder().WithUrl(notify + "/hubs/submissions").WithAutomaticReconnect().Build();
hub.On<int, string, int>("SubmissionGraded", (id, student, score) => Console.WriteLine($"[{student}] SignalR: submission {id} da cham xong, score={score}"));
await hub.StartAsync();
Console.WriteLine("Da ket noi SignalR: " + notify + "/hubs/submissions");
using var http = new HttpClient();
var response = await http.PostAsJsonAsync(api + "/api/submissions", new { content = "bai tap" });
var result = await response.Content.ReadFromJsonAsync<Submission>();
Console.WriteLine($"Da nop submission {result?.SubmissionId}, status={result?.Status}");
Console.WriteLine("Dang theo doi submission, cho toi da 15 giay...");
await Task.Delay(15000);
record Submission(int SubmissionId, string Status);
