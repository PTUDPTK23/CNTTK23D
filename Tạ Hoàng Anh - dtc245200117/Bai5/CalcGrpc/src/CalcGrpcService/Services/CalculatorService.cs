using CalcGrpc;
using Grpc.Core;

namespace CalcGrpcService.Services;

public class CalculatorService : Calculator.CalculatorBase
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
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Khong the chia cho 0."));
        }

        return Task.FromResult(new CalcReply { Result = request.A / request.B });
    }

    public override async Task MultiplicationTable(
        TableRequest request,
        IServerStreamWriter<TableRow> responseStream,
        ServerCallContext context)
    {
        if (request.DelayMs < 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "DelayMs khong duoc am."));
        }

        for (var step = 1; step <= 10; step++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            await responseStream.WriteAsync(new TableRow
            {
                Step = step,
                Line = $"{request.Number} x {step} = {(long)request.Number * step}"
            });
            Console.WriteLine($"[Server] da gui dong {step}: bang {request.Number}");

            if (step < 10)
            {
                await Task.Delay(request.DelayMs, context.CancellationToken);
            }
        }
    }
}
