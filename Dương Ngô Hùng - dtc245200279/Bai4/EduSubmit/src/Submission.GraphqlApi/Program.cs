var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Ba bai tap mau trong bo nho; Status cua luot nop la chuoi received / processing / graded nhu Bai 3.
var assignments = new List<Assignment>
{
    new(Id: 1, Title: "Bai tap REST API",
        Description: "Xay dung API quan ly bai tap va luot nop.",
        DueDate: new DateOnly(2026, 3, 15), IsOpen: true, MaxPoints: 10,
        Submissions: [new Submission("SV001", "received"), new Submission("SV002", "graded")]),
    new(Id: 2, Title: "Bai tap SignalR",
        Description: "Day trang thai luot nop theo thoi gian thuc.",
        DueDate: new DateOnly(2026, 3, 29), IsOpen: true, MaxPoints: 10,
        Submissions: [new Submission("SV001", "processing")]),
    new(Id: 3, Title: "Bai tap GraphQL",
        Description: "Truy van danh sach bai tap theo truong can dung.",
        DueDate: new DateOnly(2026, 4, 12), IsOpen: false, MaxPoints: 20,
        Submissions: [])
};

// Executor tao mot lan, dung lai cho moi yeu cau; du lieu nam trong executor.
var executor = new SimpleGraphqlExecutor(assignments);

app.MapGet("/", () => Results.Ok(new { service = "EduSubmitGraphqlApi", graphqlEndpoint = "/graphql" }));

// Kieu REST (Bai 2) chi de so sanh: luon tra du moi truong, ke ca mang submissions.
app.MapGet("/api/assignments", () => Results.Ok(assignments));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});

app.Run();

record GraphqlRequest(string? Query);

// Luoc do SDL:
// type Assignment { id: ID!  title: String!  description: String!  dueDate: String!  isOpen: Boolean!  maxPoints: Int!  submissionCount: Int! }
// type Query { assignments: [Assignment!]! }
record Assignment(int Id, string Title, string Description, DateOnly DueDate, bool IsOpen, int MaxPoints, List<Submission> Submissions);

record Submission(string StudentCode, string Status);
