using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;
using var channel=GrpcChannel.ForAddress(args.FirstOrDefault()??"http://localhost:5200");
var client=new Calculator.CalculatorClient(channel);
var r=new CalcRequest{A=10,B=20};
Console.WriteLine($"Add(10, 20) = {(await client.AddAsync(r)).Result}");
Console.WriteLine($"Subtract(10, 3) = {(await client.SubtractAsync(new(){A=10,B=3})).Result}");
Console.WriteLine($"Multiply(7, 8) = {(await client.MultiplyAsync(new(){A=7,B=8})).Result}");
Console.WriteLine($"Divide(100, 4) = {(await client.DivideAsync(new(){A=100,B=4})).Result}");
try { await client.DivideAsync(new(){A=10,B=0}); } catch(RpcException ex){Console.WriteLine(ex.StatusCode);}
try { await client.AddAsync(r,deadline:DateTime.UtcNow.AddMilliseconds(-1)); } catch(RpcException ex){Console.WriteLine(ex.StatusCode);}
using var cts=new CancellationTokenSource(); cts.Cancel();
try { await client.AddAsync(r,cancellationToken:cts.Token); } catch(RpcException ex){Console.WriteLine(ex.StatusCode);}
using(var call=client.MultiplicationTable(new(){Number=7,DelayMs=200})) { await foreach(var row in call.ResponseStream.ReadAllAsync()) Console.WriteLine(row.Line); }
try { using var call=client.MultiplicationTable(new(){Number=7,DelayMs=300},deadline:DateTime.UtcNow.AddMilliseconds(700)); await foreach(var row in call.ResponseStream.ReadAllAsync()) Console.WriteLine(row.Line); } catch(RpcException ex){Console.WriteLine(ex.StatusCode);}
