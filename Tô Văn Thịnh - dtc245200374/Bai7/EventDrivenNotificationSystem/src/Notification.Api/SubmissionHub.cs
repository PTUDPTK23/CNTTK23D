using Microsoft.AspNetCore.SignalR;

public sealed class SubmissionHub : Hub
{
    public Task WatchSubmission(int submissionId) =>
        Groups.AddToGroupAsync(
            Context.ConnectionId,
            SubmissionGroups.ForSubmission(submissionId));
}

public static class SubmissionGroups
{
    public static string ForSubmission(int submissionId) => $"submission:{submissionId}";
}
