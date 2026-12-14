using CalcGrpc;
using Grpc.Core;

sealed class CalculatorService(ILogger<CalculatorService> logger) : Calculator.CalculatorBase
{
    public override Task<CalcReply> Add(CalcRequest request, ServerCallContext context) =>
        Task.FromResult(new CalcReply { Result = request.A + request.B });

    public override Task<CalcReply> Subtract(CalcRequest request, ServerCallContext context) =>
        Task.FromResult(new CalcReply { Result = request.A - request.B });

    public override Task<CalcReply> Multiply(CalcRequest request, ServerCallContext context) =>
        Task.FromResult(new CalcReply { Result = request.A * request.B });

    public override Task<CalcReply> Divide(CalcRequest request, ServerCallContext context)
    {
        if (request.B == 0)
            throw Invalid("Khong the chia cho 0.");
        return Task.FromResult(new CalcReply { Result = request.A / request.B });
    }

    public override Task<CalcReply> Sqrt(SqrtRequest request, ServerCallContext context)
    {
        if (request.Value < 0)
            throw Invalid("So am khong co can bac hai.");
        return Task.FromResult(new CalcReply { Result = Math.Sqrt(request.Value) });
    }

    public override async Task MultiplicationTable(
        TableRequest request, IServerStreamWriter<TableRow> stream, ServerCallContext context)
    {
        if (request.Number is < 1 or > 9)
            throw Invalid("So phai tu 1 den 9.");
        if (request.DelayMs is < 0 or > 1000)
            throw Invalid("delay_ms phai tu 0 den 1000.");

        for (var step = 1; step <= 10; step++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            var row = new TableRow { Step = step, Line = $"{request.Number} x {step} = {request.Number * step}" };
            await stream.WriteAsync(row);
            logger.LogInformation("[Calc] Da gui dong {Step}: {Line}", row.Step, row.Line);
            if (step < 10)
                await Task.Delay(request.DelayMs, context.CancellationToken);
        }
    }

    public override async Task Countdown(
        CountdownRequest request, IServerStreamWriter<CountdownTick> stream, ServerCallContext context)
    {
        if (request.Number is < 0 or > 60)
            throw Invalid("So dem phai tu 0 den 60.");

        for (var value = request.Number; value >= 0; value--)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            await stream.WriteAsync(new CountdownTick { Value = value });
            if (value > 0)
                await Task.Delay(TimeSpan.FromSeconds(1), context.CancellationToken);
        }
    }

    private static RpcException Invalid(string detail) => new(new Status(StatusCode.InvalidArgument, detail));
}
