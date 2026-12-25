using CalcGrpc;
using Grpc.Core;
namespace CalcGrpcService.Services;
public class CalculatorService : Calculator.CalculatorBase {
public override Task<CalcReply> Add(CalcRequest r, ServerCallContext c) => Task.FromResult(new CalcReply { Result = r.A + r.B });
public override Task<CalcReply> Subtract(CalcRequest r, ServerCallContext c) => Task.FromResult(new CalcReply { Result = r.A - r.B });
public override Task<CalcReply> Multiply(CalcRequest r, ServerCallContext c) => Task.FromResult(new CalcReply { Result = r.A * r.B });
public override Task<CalcReply> Divide(CalcRequest r, ServerCallContext c) => r.B==0 ? throw new RpcException(new Status(StatusCode.InvalidArgument,"Khong the chia cho 0.")) : Task.FromResult(new CalcReply {Result=r.A/r.B});
public override async Task MultiplicationTable(TableRequest r, IServerStreamWriter<TableRow> stream, ServerCallContext c) {
 if(r.DelayMs<0) throw new RpcException(new Status(StatusCode.InvalidArgument,"Delay must be nonnegative"));
 for(int i=1;i<=10;i++){c.CancellationToken.ThrowIfCancellationRequested(); await stream.WriteAsync(new TableRow{Step=i,Line=$"{r.Number} x {i} = {r.Number*i}"}); await Task.Delay(r.DelayMs,c.CancellationToken);}
}}
