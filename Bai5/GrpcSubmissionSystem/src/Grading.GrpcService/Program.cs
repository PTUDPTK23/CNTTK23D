using EduSubmit.Grpc;
using Grading.GrpcService.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;
var builder=WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o=>o.ListenLocalhost(5102,l=>l.Protocols=HttpProtocols.Http1));
// Explicit endpoints: HTTP/2 for gRPC and HTTP/1 for the benchmark.
builder.WebHost.ConfigureKestrel(o=>o.ListenLocalhost(5101,l=>l.Protocols=HttpProtocols.Http2));
builder.Services.AddGrpc(); builder.Services.AddSingleton<GradeStore>();
var app=builder.Build(); app.MapGrpcService<Grading.GrpcService.Services.GradingService>();
app.MapPost("/api/grading",(GradeSubmissionRequest request,GradeStore store)=>store.Grade(request));
app.Run();
