using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
var studentId = "TEST" + Guid.NewGuid().ToString("N")[..8];
var passed = 0;
var failed = 0;
var firstSubmissionId = 0;
JsonDocument? firstResult = null;

async Task Check(string name, Func<Task<bool>> test)
{
    try
    {
        if (await test())
        {
            passed++;
            Console.WriteLine($"PASS {passed + failed:00}: {name}");
        }
        else
        {
            failed++;
            Console.WriteLine($"FAIL {passed + failed:00}: {name}");
        }
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"FAIL {passed + failed:00}: {name} ({ex.GetType().Name}: {ex.Message})");
    }
}

async Task<HttpResponseMessage> Post(object value) =>
    await http.PostAsJsonAsync("/api/submissions", value);

await Check("GET / returns 200", async () =>
{
    using var r = await http.GetAsync("/");
    return r.StatusCode == HttpStatusCode.OK;
});
await Check("health response names Submission.GrpcApi", async () =>
{
    var text = await http.GetStringAsync("/");
    return text.Contains("Submission.GrpcApi", StringComparison.Ordinal);
});
await Check("valid REST submission returns 200", async () =>
{
    using var r = await Post(new { assignmentId = 1, studentId, answerText = "This answer has enough words and detail to earn eight points." });
    if (r.StatusCode != HttpStatusCode.OK) return false;
    firstResult = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
    firstSubmissionId = firstResult.RootElement.GetProperty("submissionId").GetInt32();
    return true;
});
await Check("valid answer is graded 8", () => Task.FromResult(
    firstResult?.RootElement.GetProperty("score").GetInt32() == 8));
await Check("reply identifies the grading service", () => Task.FromResult(
    firstResult?.RootElement.GetProperty("grader").GetString() == "Grading.GrpcService"));
await Check("API assigns a positive submission ID", () => Task.FromResult(firstSubmissionId >= 1001));
await Check("history endpoint returns 200", async () =>
{
    using var r = await http.GetAsync($"/api/submissions/history/{studentId}");
    return r.StatusCode == HttpStatusCode.OK;
});
await Check("history response preserves the student ID", async () =>
{
    using var r = await http.GetAsync($"/api/submissions/history/{studentId}");
    using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
    return j.RootElement.GetProperty("studentId").GetString() == studentId;
});
await Check("history contains the submitted item", async () =>
{
    using var r = await http.GetAsync($"/api/submissions/history/{studentId}");
    using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
    return j.RootElement.GetProperty("records").EnumerateArray()
        .Any(x => x.GetProperty("submissionId").GetInt32() == firstSubmissionId);
});
await Check("history record keeps the grade", async () =>
{
    using var r = await http.GetAsync($"/api/submissions/history/{studentId}");
    using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
    return j.RootElement.GetProperty("records").EnumerateArray()
        .Any(x => x.GetProperty("submissionId").GetInt32() == firstSubmissionId && x.GetProperty("score").GetInt32() == 8);
});
await Check("unknown student has empty history", async () =>
{
    using var r = await http.GetAsync("/api/submissions/history/NO_RECORD_" + Guid.NewGuid().ToString("N"));
    using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
    return j.RootElement.GetProperty("records").GetArrayLength() == 0;
});
await Check("short answer is accepted", async () =>
{
    using var r = await Post(new { assignmentId = 1, studentId, answerText = "ok" });
    return r.StatusCode == HttpStatusCode.OK;
});
await Check("short answer receives 3 points", async () =>
{
    using var r = await Post(new { assignmentId = 1, studentId, answerText = "ok" });
    using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
    return j.RootElement.GetProperty("score").GetInt32() == 3;
});
await Check("80-character answer is accepted", async () =>
{
    using var r = await Post(new { assignmentId = 1, studentId, answerText = new string('A', 80) });
    return r.StatusCode == HttpStatusCode.OK;
});
await Check("80-character answer receives 10 points", async () =>
{
    using var r = await Post(new { assignmentId = 1, studentId, answerText = new string('A', 80) });
    using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
    return j.RootElement.GetProperty("score").GetInt32() == 10;
});
await Check("missing answerText returns 400", async () =>
{
    using var r = await Post(new { assignmentId = 1, studentId });
    return r.StatusCode == HttpStatusCode.BadRequest;
});
await Check("null answerText returns 400", async () =>
{
    using var r = await Post(new { assignmentId = 1, studentId, answerText = (string?)null });
    return r.StatusCode == HttpStatusCode.BadRequest;
});
await Check("empty answerText returns 400", async () =>
{
    using var r = await Post(new { assignmentId = 1, studentId, answerText = "" });
    return r.StatusCode == HttpStatusCode.BadRequest;
});
await Check("whitespace answerText returns 400", async () =>
{
    using var r = await Post(new { assignmentId = 1, studentId, answerText = "   " });
    return r.StatusCode == HttpStatusCode.BadRequest;
});
await Check("assignmentId zero returns 400", async () =>
{
    using var r = await Post(new { assignmentId = 0, studentId, answerText = "valid" });
    return r.StatusCode == HttpStatusCode.BadRequest;
});
await Check("missing studentId returns 400", async () =>
{
    using var r = await Post(new { assignmentId = 1, answerText = "valid" });
    return r.StatusCode == HttpStatusCode.BadRequest;
});
await Check("malformed JSON returns 400", async () =>
{
    using var request = new HttpRequestMessage(HttpMethod.Post, "/api/submissions")
    {
        Content = new StringContent("{invalid", Encoding.UTF8, "application/json")
    };
    using var r = await http.SendAsync(request);
    return r.StatusCode == HttpStatusCode.BadRequest;
});
await Check("missing Content-Type returns 415", async () =>
{
    using var request = new HttpRequestMessage(HttpMethod.Post, "/api/submissions")
    {
        Content = new ByteArrayContent(Encoding.UTF8.GetBytes("{}"))
    };
    using var r = await http.SendAsync(request);
    return r.StatusCode == HttpStatusCode.UnsupportedMediaType;
});
await Check("GET on POST-only route returns 405", async () =>
{
    using var r = await http.GetAsync("/api/submissions");
    return r.StatusCode == HttpStatusCode.MethodNotAllowed;
});

firstResult?.Dispose();
Console.WriteLine($"\nKết quả: {passed}/24 đạt, {failed} lỗi. API: {baseUrl}");
if (failed > 0) Environment.ExitCode = 1;
