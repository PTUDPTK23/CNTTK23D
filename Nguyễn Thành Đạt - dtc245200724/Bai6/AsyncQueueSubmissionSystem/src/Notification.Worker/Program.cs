using EduSubmit.Contracts;

await GradingQueueConsumer.RunAsync("Notification", (job, _, _) =>
{
    Console.WriteLine($"[Notification] Ghi nhat ky: submission {job.SubmissionId} cua {job.StudentId}");
    return Task.CompletedTask;
});
