using EduSubmit.GraphqlApi;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Slide 55: Dữ liệu mẫu 3 bài tập (có thêm MaxPoints của BT1)
var assignments = new List<Assignment>
{
    new(Id: 1, Title: "Bai tap REST API",
        Description: "Xay dung API quan ly bai tap va luot nop.",
        DueDate: new DateOnly(2026, 3, 15), IsOpen: true, MaxPoints: 10,
        Submissions: [
            new Submission("SV001", "received"),
            new Submission("SV002", "graded")
        ]),
    new(Id: 2, Title: "Bai tap SignalR",
        Description: "Day trang thai cham bai thoi gian thuc.",
        DueDate: new DateOnly(2026, 3, 22), IsOpen: true, MaxPoints: 10,
        Submissions: [
            new Submission("SV001", "processing")
        ]),
    new(Id: 3, Title: "Bai tap GraphQL",
        Description: "Truy van linh hoat theo man hinh.",
        DueDate: new DateOnly(2026, 3, 29), IsOpen: false, MaxPoints: 10,
        Submissions: [])
};

var executor = new SimpleGraphqlExecutor(assignments);

app.MapGet("/", () => Results.Ok(new
{
    service = "SubmissionGraphqlApi",
    graphqlEndpoint = "/graphql",
    restCompareEndpoint = "/api/assignments"
}));

// Điểm cuối REST để đo so sánh kích thước byte với GraphQL (Slide 51, 59)
app.MapGet("/api/assignments", () => Results.Ok(assignments));

// Điểm cuối GraphQL duy nhất
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

app.Run();