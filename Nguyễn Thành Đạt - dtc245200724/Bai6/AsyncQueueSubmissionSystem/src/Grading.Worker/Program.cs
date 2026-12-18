using EduSubmit.Contracts;

var name = Environment.GetEnvironmentVariable("WORKER_NAME") ?? "W1";
var delayValue = Environment.GetEnvironmentVariable("GRADING_DELAY_SECONDS") ?? "2";
if (!int.TryParse(delayValue, out var delay) || delay < 1)
{
    Console.Error.WriteLine("GRADING_DELAY_SECONDS phai la so nguyen duong.");
    return 2;
}

await GradingQueueConsumer.RunAsync(name, async (job, redelivered, cancellationToken) =>
{
    Console.WriteLine($"[{name}] Nhan #{job.SubmissionId} (priority={job.Priority})" +
        $"{(redelivered ? " GIAO LAI" : "")}, cham {delay}s...");
    if (string.IsNullOrWhiteSpace(job.AnswerText))
        throw new InvalidDataException("Thieu answerText. Chua ACK.");

    await Task.Delay(TimeSpan.FromSeconds(delay), cancellationToken);
    var score = job.AnswerText.Length switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };

    Console.WriteLine($"[{name}] Da cham submission {job.SubmissionId}: score={score}, " +
        $"student={job.StudentId}, priority={job.Priority}");
});

return 0;
