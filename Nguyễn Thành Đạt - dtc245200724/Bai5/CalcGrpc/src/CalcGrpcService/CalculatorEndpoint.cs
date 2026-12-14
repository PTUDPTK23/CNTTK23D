using CalcGrpc;
using Grpc.Core;

sealed class CalculatorEndpoint : Calculator.CalculatorBase
{
    public override Task<CalcReply> Add(CalcRequest request, ServerCallContext context) =>
        Reply(request.A + request.B);

    public override Task<CalcReply> Subtract(CalcRequest request, ServerCallContext context) =>
        Reply(request.A - request.B);

    public override Task<CalcReply> Multiply(CalcRequest request, ServerCallContext context) =>
        Reply(request.A * request.B);

    public override Task<CalcReply> Divide(CalcRequest request, ServerCallContext context)
    {
        if (request.B == 0)
            throw BadInput("Mau so phai khac 0.");

        return Reply(request.A / request.B);
    }

    public override Task<CalcReply> Sqrt(SqrtRequest request, ServerCallContext context)
    {
        if (request.Value < 0)
            throw BadInput("Can bac hai chi nhan gia tri khong am.");

        return Reply(Math.Sqrt(request.Value));
    }

    public override async Task MultiplicationTable(TableRequest request,
        IServerStreamWriter<TableRow> stream, ServerCallContext context)
    {
        if (request.Number is < 1 or > 9 || request.DelayMs is < 0 or > 10_000)
            throw BadInput("So phai tu 1 den 9 va do tre phai tu 0 den 10000 ms.");

        for (var step = 1; step <= 10; step++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            await stream.WriteAsync(new TableRow
            {
                Step = step,
                Line = $"{request.Number} x {step} = {request.Number * step}"
            });

            if (step < 10)
                await Task.Delay(request.DelayMs, context.CancellationToken);
        }
    }

    public override async Task Countdown(CountdownRequest request,
        IServerStreamWriter<CountdownTick> stream, ServerCallContext context)
    {
        if (request.From < 0)
            throw BadInput("Gia tri bat dau phai khong am.");

        for (var value = request.From; value >= 0; value--)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            await stream.WriteAsync(new CountdownTick { Value = value });
            if (value > 0)
                await Task.Delay(TimeSpan.FromSeconds(1), context.CancellationToken);
        }
    }

    private static Task<CalcReply> Reply(double result) =>
        Task.FromResult(new CalcReply { Result = result });

    private static RpcException BadInput(string detail) => new(new Status(StatusCode.InvalidArgument, detail));
}
