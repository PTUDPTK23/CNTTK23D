using System.Collections.Concurrent;
using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

// gRPC tao GradingService moi cho moi loi goi, nen lich su phai nam trong mot singleton.
// Luu trong bo nho: tat dich vu la mat.
public sealed class GradeStore
{
    private readonly ConcurrentQueue<GradeRecord> _records = new();

    public void Add(GradeRecord record) => _records.Enqueue(record);

    public IEnumerable<GradeRecord> History(string studentId) =>
        _records.Where(r => r.StudentId == studentId);
}
