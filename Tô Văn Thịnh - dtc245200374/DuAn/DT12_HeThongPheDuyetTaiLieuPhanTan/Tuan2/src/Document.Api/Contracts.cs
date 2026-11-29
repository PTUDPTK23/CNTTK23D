record CreateDocumentRequest(string? Title, string? Content, string? Creator, string? Approver,
    string? Category, DateTimeOffset? DueAt);
record ActionRequest(string? Actor, string? Reason);
record HistoryEntry(string Action, string Actor, string? Reason, DateTimeOffset At);
record DocumentDto(Guid Id, string Title, string Content, string Creator, string Approver,
    string Category, DateTimeOffset? DueAt, string Status, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt, HistoryEntry[] History);
record ApiError(string Code, string Message);
record DocumentEvent(Guid EventId, Guid DocumentId, string Title, string Status,
    string Creator, string Approver, DateTimeOffset UpdatedAt);
record NotificationDto(Guid EventId, Guid DocumentId, string Recipient, string Status,
    string Message, DateTimeOffset At);
