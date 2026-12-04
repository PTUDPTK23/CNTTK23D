// Luoc do (SDL) cua EduSubmit GraphQL:
//
// type Assignment {
//   id: ID!
//   title: String!
//   description: String
//   dueDate: String
//   isOpen: Boolean!
//   submissionCount: Int!   # truong tinh ra, khong luu san
//   maxPoints: Int!         # BT1: diem toi da
// }
// type Query {
//   assignments: [Assignment!]!
// }

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Du lieu mau trong bo nho: 3 bai tap, moi bai co danh sach luot nop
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
        Description: "Xay dung diem cuoi /graphql cho danh sach bai tap.",
        DueDate: new DateOnly(2026, 4, 12), IsOpen: false, MaxPoints: 20,
        Submissions: [])
};

// Executor tao mot lan, dung lai cho moi yeu cau
var executor = new SimpleGraphqlExecutor(assignments);

// GET / : gioi thieu dich vu
app.MapGet("/", () => Results.Ok(new { service = "EduSubmitGraphqlApi", graphqlEndpoint = "/graphql" }));

// Mot diem cuoi duy nhat cho moi truy van GraphQL
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

// Chi de so sanh (buoc 7): REST tra du moi truong, ke ca mang submissions
app.MapGet("/api/assignments", () => Results.Ok(assignments));

app.Run();

// Than yeu cau: { "query": "..." }
record GraphqlRequest(string? Query);

// Kieu du lieu: Status la chuoi received / processing / graded nhu Bai 3
record Assignment(int Id, string Title, string Description, DateOnly DueDate,
    bool IsOpen, int MaxPoints, List<Submission> Submissions);
record Submission(string StudentCode, string Status);
