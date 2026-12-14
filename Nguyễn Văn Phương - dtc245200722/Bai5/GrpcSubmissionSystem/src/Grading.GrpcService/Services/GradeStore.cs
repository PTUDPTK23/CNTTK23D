using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

// Kho nho trong bo nho: ghi lai moi lan cham (BT1). Dang ky Singleton.
public sealed class GradeStore
{
    private readonly List<GradeRecord> _records = [];
    private readonly object _gate = new();

    public void Add(GradeRecord record)
    {
        lock (_gate)
        {
            _records.Add(record);
        }
    }

    public List<GradeRecord> History(string studentId)
    {
        lock (_gate)
        {
            return _records.Where(r => r.StudentId == studentId).ToList();
        }
    }
}
