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
        if (request.Number is < 1 or > 9)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "So phai tu 1 den 9."));
        }

        if (request.DelayMs < 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "DelayMs khong duoc am."));
        }

        var cancellationToken = context.CancellationToken;
        try
        {
            for (var step = 1; step <= 10; step++)
            {
                if (step > 1)
                {
                    await Task.Delay(request.DelayMs, cancellationToken);
                }

                var line = $"{request.Number} x {step} = {request.Number * step}";
                await responseStream.WriteAsync(new TableRow { Step = step, Line = line }, cancellationToken);
                Console.WriteLine($"[Server] da gui dong {step}: {line}");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Console.WriteLine("[Server] Service method MultiplicationTable canceled");
            throw;
        }
    }
}
