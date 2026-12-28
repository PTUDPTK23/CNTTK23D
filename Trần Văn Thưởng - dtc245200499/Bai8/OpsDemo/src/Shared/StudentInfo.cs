namespace OpsDemo.Shared;
public static class StudentInfo { public const string Mssv = "dtc245200499"; }
public sealed record WorkRequest(long JobId, string Title);
public sealed record WorkResult(long TaskId, long JobId, bool Replay, DateTimeOffset CreatedAt, string Machine);
