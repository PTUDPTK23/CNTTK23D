using CalcGrpc.Server;
using Grpc.Core;

namespace CalcGrpc.Server.Services;

public sealed class CalculatorService : Calculator.CalculatorBase
{
    public override Task<CalculationReply> Add(BinaryOperationRequest request, ServerCallContext context) =>
        Task.FromResult(new CalculationReply { Result = request.Left + request.Right });

    public override Task<CalculationReply> Subtract(BinaryOperationRequest request, ServerCallContext context) =>
        Task.FromResult(new CalculationReply { Result = request.Left - request.Right });

    public override Task<CalculationReply> Multiply(BinaryOperationRequest request, ServerCallContext context) =>
        Task.FromResult(new CalculationReply { Result = request.Left * request.Right });

    public override Task<CalculationReply> Divide(BinaryOperationRequest request, ServerCallContext context)
    {
        if (request.Right == 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "The divisor cannot be zero."));
        }

        return Task.FromResult(new CalculationReply { Result = request.Left / request.Right });
    }

    public override async Task MultiplicationTable(
        MultiplicationTableRequest request,
        IServerStreamWriter<MultiplicationTableRow> responseStream,
        ServerCallContext context)
    {
        for (var multiplier = 1; multiplier <= 10; multiplier++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            await responseStream.WriteAsync(new MultiplicationTableRow
            {
                Multiplier = multiplier,
                Result = request.Number * multiplier
            });
        }
    }
}
