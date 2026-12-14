using Grpc.Core;

namespace CalcGrpc;

public sealed class CalculatorService : Calculator.CalculatorBase
{
    public override Task<CalcReply> Add(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A + request.B });

    public override Task<CalcReply> Subtract(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A - request.B });

    public override Task<CalcReply> Multiply(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A * request.B });

    public override Task<CalcReply> Divide(CalcRequest request, ServerCallContext context)
    {
        if (request.B == 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Khong the chia cho 0."));

        return Task.FromResult(new CalcReply { Result = request.A / request.B });
    }

    public override async Task MultiplicationTable(TableRequest request,
        IServerStreamWriter<TableRow> responseStream, ServerCallContext context)
    {
        if (request.DelayMs < 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "delay_ms phai >= 0."));

        for (var i = 1; i <= 10; i++)
        {
            if (i > 1)
                await Task.Delay(request.DelayMs, context.CancellationToken);

            await responseStream.WriteAsync(new TableRow
            {
                Step = i,
                Line = $"{request.Number} x {i} = {(long)request.Number * i}"
            }, context.CancellationToken);
            Console.WriteLine($"[Server] da gui dong {i} cua bang {request.Number}");
        }
    }

    public override Task<CalcReply> Sqrt(SqrtRequest request, ServerCallContext context)
    {
        if (request.Value < 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "So am khong co can bac hai."));

        return Task.FromResult(new CalcReply { Result = Math.Sqrt(request.Value) });
    }

    public override async Task Countdown(CountdownRequest request,
        IServerStreamWriter<CountdownTick> responseStream, ServerCallContext context)
    {
        if (request.From < 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "from phai >= 0."));

        for (var value = request.From; value >= 0; value--)
        {
            if (value < request.From)
                await Task.Delay(TimeSpan.FromSeconds(1), context.CancellationToken);

            await responseStream.WriteAsync(new CountdownTick { Value = value }, context.CancellationToken);
        }
    }
}
