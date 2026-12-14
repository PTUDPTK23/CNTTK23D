using CalcGrpc;
using Grpc.Core;

namespace CalcGrpcService.Services;

public sealed class CalculatorService : Calculator.CalculatorBase
{
    private readonly ILogger<CalculatorService> _logger;

    public CalculatorService(ILogger<CalculatorService> logger) => _logger = logger;

    public override Task<CalcReply> Add(CalcRequest request, ServerCallContext context) =>
        Reply(request.A + request.B);

    public override Task<CalcReply> Subtract(CalcRequest request, ServerCallContext context) =>
        Reply(request.A - request.B);

    public override Task<CalcReply> Multiply(CalcRequest request, ServerCallContext context) =>
        Reply(request.A * request.B);

    public override Task<CalcReply> Divide(CalcRequest request, ServerCallContext context)
    {
        if (request.B == 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Không thể chia cho 0."));
        }

        return Reply(request.A / request.B);
    }

    public override Task<CalcReply> Sqrt(SqrtRequest request, ServerCallContext context)
    {
        if (request.Value < 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Số âm không có căn bậc hai trong tập số thực."));
        }

        return Reply(Math.Sqrt(request.Value));
    }

    public override async Task MultiplicationTable(
        TableRequest request,
        IServerStreamWriter<TableRow> responseStream,
        ServerCallContext context)
    {
        if (request.Number is < 1 or > 9)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Số phải từ 1 đến 9."));
        }

        var delayMs = request.DelayMs <= 0 ? 200 : Math.Clamp(request.DelayMs, 1, 5000);

        try
        {
            for (var step = 1; step <= 10; step++)
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                var line = $"{request.Number} x {step} = {request.Number * step}";
                await responseStream.WriteAsync(new TableRow { Step = step, Line = line });
                _logger.LogInformation("[Server] đã gửi dòng {Step}: {Line}", step, line);

                if (step < 10)
                {
                    await Task.Delay(delayMs, context.CancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Service method MultiplicationTable canceled");
        }
    }

    public override async Task Countdown(
        CountdownRequest request,
        IServerStreamWriter<CountdownTick> responseStream,
        ServerCallContext context)
    {
        if (request.From is < 0 or > 100)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Giá trị đếm phải từ 0 đến 100."));
        }

        try
        {
            for (var value = request.From; value >= 0; value--)
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                await responseStream.WriteAsync(new CountdownTick { Value = value });
                _logger.LogInformation("[Server] countdown gửi {Value}", value);

                if (value > 0)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), context.CancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Service method Countdown canceled");
        }
    }

    private static Task<CalcReply> Reply(double result) =>
        Task.FromResult(new CalcReply { Result = result });
}
