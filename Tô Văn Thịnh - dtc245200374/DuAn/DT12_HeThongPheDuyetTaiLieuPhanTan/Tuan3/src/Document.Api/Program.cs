using System.Text.Json;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<DocumentStore>();
builder.Services.AddHostedService<OutboxPublisher>();
var app = builder.Build();
var gate = new object(); // Một instance API: đồng bộ kiểm tra và cập nhật trong cùng vùng khóa.
var profile = builder.Configuration["Profile"] ?? "Thinh";
app.MapGet("/", () => Results.Ok(new { service = "Document.Api", profile, week = 3 }));
app.MapGet("/health", () => Results.Ok(new { status = "running" }));
app.MapPost("/documents", (CreateDocumentRequest request, DocumentStore store) =>
{
    var error = Validate(request, profile);
    if (error is not null) return Results.BadRequest(error);
    var now = DateTimeOffset.UtcNow;
    var doc = new DocumentDto(Guid.NewGuid(), request.Title!.Trim(), request.Content!.Trim(),
        request.Creator!.Trim(), request.Approver!.Trim(), request.Category!.Trim(), request.DueAt,
        "Draft", now, now, [new("Created", request.Creator.Trim(), null, now)]);
    lock (gate) store.Save(doc);
    return Results.Created($"/documents/{doc.Id}", doc);
});
app.MapGet("/documents", (string? status, string? approver, string? creator, bool? overdue, DocumentStore store) =>
{
    if (status is not null && !new[] { "Draft", "Submitted", "Approved", "Rejected" }.Contains(status))
        return Results.BadRequest(new ApiError("INVALID_STATUS", "Trạng thái không hợp lệ."));
    lock (gate)
    {
        var docs = store.All().Where(d => status is null || d.Status == status)
            .Where(d => approver is null || string.Equals(d.Approver, approver, StringComparison.OrdinalIgnoreCase))
            .Where(d => creator is null || string.Equals(d.Creator, creator, StringComparison.OrdinalIgnoreCase));
        if (overdue == true) docs = docs.Where(d => d.Status == "Submitted" && d.DueAt < DateTimeOffset.UtcNow);
        return Results.Ok(docs.OrderByDescending(d => d.CreatedAt).ToArray());
    }
});
app.MapGet("/documents/{id:guid}", (Guid id, DocumentStore store) =>
{
    lock (gate)
    {
        var d = store.Find(id);
        return d is null ? Results.NotFound(new ApiError("DOCUMENT_NOT_FOUND", "Không tìm thấy tài liệu.")) : Results.Ok(d);
    }
});
foreach (var action in new[] { "submit", "approve", "reject" })
{
    var selected = action;
    app.MapPost($"/documents/{{id:guid}}/{action}", (Guid id, ActionRequest request, DocumentStore store) =>
    {
        lock (gate)
        {
            var d = store.Find(id);
            if (d is null) return Results.NotFound(new ApiError("DOCUMENT_NOT_FOUND", "Không tìm thấy tài liệu."));
            if (string.IsNullOrWhiteSpace(request.Actor))
                return Results.BadRequest(new ApiError("ACTOR_REQUIRED", "Thiếu người thực hiện."));
            var expected = selected == "submit" ? d.Creator : d.Approver;
            if (!string.Equals(expected, request.Actor.Trim(), StringComparison.OrdinalIgnoreCase))
                return Results.Json(new ApiError("WRONG_ACTOR", "Người thực hiện không khớp hồ sơ."), statusCode: 403);
            var allowed = selected == "submit"
                ? d.Status == "Draft" || (profile == "Anh" && d.Status == "Rejected")
                : d.Status == "Submitted";
            if (!allowed) return Results.Conflict(new ApiError("INVALID_TRANSITION", "Không thể thực hiện ở trạng thái hiện tại."));
            var minReason = profile == "Anh" ? 10 : 1;
            if (selected == "reject" && (request.Reason?.Trim().Length ?? 0) < minReason)
                return Results.BadRequest(new ApiError("REASON_REQUIRED", $"Lý do từ chối cần ít nhất {minReason} ký tự."));
            var now = DateTimeOffset.UtcNow;
            var next = selected switch { "submit" => "Submitted", "approve" => "Approved", _ => "Rejected" };
            var updated = d with { Status = next, UpdatedAt = now,
                History = [..d.History, new(selected, request.Actor.Trim(), request.Reason?.Trim(), now)] };
            // Tuần 3: tài liệu và outbox cùng transaction; REST không chờ RabbitMQ.
            store.Save(updated);
            return Results.Ok(updated);
        }
    });
}
app.Run();

static ApiError? Validate(CreateDocumentRequest r, string profile)
{
    if (string.IsNullOrWhiteSpace(r.Title) || string.IsNullOrWhiteSpace(r.Content) ||
        string.IsNullOrWhiteSpace(r.Creator) || string.IsNullOrWhiteSpace(r.Approver) || string.IsNullOrWhiteSpace(r.Category))
        return new("INVALID_DOCUMENT", "Thiếu tiêu đề, nội dung, người tạo, người duyệt hoặc loại tài liệu.");
    if (r.Title.Trim().Length > 200 || r.Content.Length > 10000)
        return new("TEXT_TOO_LONG", "Tiêu đề tối đa 200, nội dung tối đa 10000 ký tự.");
    if (r.Creator.Trim().Equals(r.Approver.Trim(), StringComparison.OrdinalIgnoreCase))
        return new("SELF_APPROVAL", "Người tạo và người duyệt phải khác nhau.");
    string[] kinds = profile switch { "Duy" => ["HoSo", "DeNghi"], "Anh" => ["BaoCao", "KeHoach"], _ => ["QuyTrinh", "ThongBao"] };
    if (!kinds.Contains(r.Category.Trim())) return new("INVALID_CATEGORY", "Loại tài liệu không thuộc quy trình này.");
    if (profile == "Duy" && (r.DueAt is null || r.DueAt <= DateTimeOffset.UtcNow))
        return new("INVALID_DUE_DATE", "Hồ sơ phải có hạn xử lý trong tương lai.");
    if (profile == "Anh" && r.Content.Trim().Length < 20)
        return new("CONTENT_TOO_SHORT", "Nội dung báo cáo cần ít nhất 20 ký tự.");
    return null;
}
