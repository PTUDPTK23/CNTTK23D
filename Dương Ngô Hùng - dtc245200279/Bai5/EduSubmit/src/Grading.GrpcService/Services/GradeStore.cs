using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

// Kho nhỏ trong bộ nhớ ghi lại mỗi lần chấm; đăng ký Singleton vì lớp dịch vụ gRPC được tạo mới mỗi lời gọi.
public sealed class GradeStore
{
    private readonly List<GradeRecord> records = [];
    private readonly Lock gate = new();

    public void Add(GradeRecord record)
    {
        lock (gate) records.Add(record);
    }

    public List<GradeRecord> History(string studentId)
    {
        lock (gate) return records.Where(r => r.StudentId == studentId).ToList();
    }
}
