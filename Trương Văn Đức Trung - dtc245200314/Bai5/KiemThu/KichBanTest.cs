using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

var baseUrl = args.FirstOrDefault() ?? "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
var passed = 0;
var failed = 0;
void Check(bool condition, string name)
{
    if (condition) { passed++; Console.WriteLine($"PASS {passed + failed,2}: {name}"); }
    else { failed++; Console.WriteLine($"FAIL {passed + failed,2}: {name}"); }
}
Task<HttpResponseMessage> PostJson(string json) => http.PostAsync("/api/submissions",
    new StringContent(json, Encoding.UTF8, "application/json"));

var root = await http.GetAsync("/");
Check(root.StatusCode == HttpStatusCode.OK, "GET / returns 200");

var valid = await PostJson("{\"assignmentId\":1,\"studentId\":\"SV001\",\"answerText\":\"gRPC dung hop dong .proto de tao client stub va server stub.\"}");
var validText = await valid.Content.ReadAsStringAsync();
using var validJson = JsonDocument.Parse(validText);
var validRoot = validJson.RootElement;
var validId = validRoot.GetProperty("submissionId").GetInt32();
Check(valid.StatusCode == HttpStatusCode.OK, "valid submission returns 200");
Check(validRoot.GetProperty("score").GetInt32() == 8, "60-character answer scores 8");
Check(validRoot.GetProperty("grader").GetString() == "Grading.GrpcService", "grader proves internal gRPC call");
Check(validId > 0, "server returns a submission id");

var shortAnswer = await PostJson("{\"assignmentId\":1,\"studentId\":\"SV001\",\"answerText\":\"ok\"}");
using var shortJson = JsonDocument.Parse(await shortAnswer.Content.ReadAsStringAsync());
Check(shortAnswer.StatusCode == HttpStatusCode.OK, "short answer is accepted");
Check(shortJson.RootElement.GetProperty("score").GetInt32() == 3, "short answer scores 3");
Check(shortJson.RootElement.GetProperty("submissionId").GetInt32() > validId, "submission ids increase");

var missingAnswer = await PostJson("{\"assignmentId\":1,\"studentId\":\"SV001\"}");
Check(missingAnswer.StatusCode == HttpStatusCode.BadRequest, "missing answerText returns 400");
var missingStudent = await PostJson("{\"assignmentId\":1,\"answerText\":\"answer\"}");
Check(missingStudent.StatusCode == HttpStatusCode.BadRequest, "missing studentId returns 400");
var zeroAssignment = await PostJson("{\"assignmentId\":0,\"studentId\":\"SV001\",\"answerText\":\"answer\"}");
Check(zeroAssignment.StatusCode == HttpStatusCode.BadRequest, "assignmentId zero returns 400");
var blankAnswer = await PostJson("{\"assignmentId\":1,\"studentId\":\"SV001\",\"answerText\":\"  \"}");
Check(blankAnswer.StatusCode == HttpStatusCode.BadRequest, "blank answer returns 400");

var malformed = await http.PostAsync("/api/submissions", new StringContent("{bad json", Encoding.UTF8, "application/json"));
Check(malformed.StatusCode == HttpStatusCode.BadRequest, "malformed JSON returns 400");
var wrongMediaType = await http.PostAsync("/api/submissions", new StringContent("{}", Encoding.UTF8, "text/plain"));
Check(wrongMediaType.StatusCode == HttpStatusCode.UnsupportedMediaType, "wrong Content-Type returns 415");
var noContentType = await http.PostAsync("/api/submissions", new ByteArrayContent(Encoding.UTF8.GetBytes("{}")));
Check(noContentType.StatusCode == HttpStatusCode.UnsupportedMediaType, "missing Content-Type returns 415");

var history = await http.GetAsync("/api/submissions/SV001/history");
var historyText = await history.Content.ReadAsStringAsync();
using var historyJson = JsonDocument.Parse(historyText);
var records = historyJson.RootElement.GetProperty("records");
Check(history.StatusCode == HttpStatusCode.OK, "history endpoint returns 200");
Check(historyJson.RootElement.GetProperty("studentId").GetString() == "SV001", "history echoes student id");
Check(records.GetArrayLength() >= 2, "history contains both graded submissions");
Check(records.EnumerateArray().Any(r => r.GetProperty("submissionId").GetInt32() == validId), "history contains first id");
Check(records.EnumerateArray().Any(r => r.GetProperty("score").GetInt32() == 8), "history contains score 8");
Check(records.EnumerateArray().Any(r => r.GetProperty("score").GetInt32() == 3), "history contains score 3");

var unknownHistory = await http.GetAsync("/api/submissions/UNKNOWN/history");
using var unknownJson = JsonDocument.Parse(await unknownHistory.Content.ReadAsStringAsync());
Check(unknownHistory.StatusCode == HttpStatusCode.OK, "unknown student history returns 200");
Check(unknownJson.RootElement.GetProperty("records").GetArrayLength() == 0, "unknown student history is empty");
var wrongRoute = await http.GetAsync("/api/submissions");
Check(wrongRoute.StatusCode == HttpStatusCode.MethodNotAllowed, "GET on POST-only route returns 405");
Console.WriteLine($"RESULT: {passed}/24 passed; {failed} failed.");
return failed == 0 ? 0 : 1;
