using System.Diagnostics;
using System.Net.Sockets;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using EduSubmit.Grpc;
using Grpc.Net.Client;

internal static class BenchmarkRunner
{
    public static async Task RunAsync(string grpcUrl, string restUrl)
    {
        const int n=100;
        var text="gRPC dung hop dong .proto de tao client stub va server stub.";
        var req=new GradeSubmissionRequest { SubmissionId=1001, AssignmentId=1, StudentId="BENCH", AnswerText=text };
        var json=JsonSerializer.Serialize(new { submissionId=req.SubmissionId, assignmentId=req.AssignmentId,
            studentId=req.StudentId, answerText=req.AnswerText }, new JsonSerializerOptions { Encoder=JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        Console.WriteLine($"Một request: JSON {Encoding.UTF8.GetByteCount(json)} B; Protobuf + frame {req.CalculateSize()+5} B.");
        var restBytes=new Meter(); var grpcBytes=new Meter();
        using var rh=new SocketsHttpHandler { ConnectCallback=(c,t)=>Connect(c,t,restBytes) };
        using var http=new HttpClient(rh);
        using var gh=new SocketsHttpHandler { EnableMultipleHttp2Connections=true, ConnectCallback=(c,t)=>Connect(c,t,grpcBytes) };
        using var channel=GrpcChannel.ForAddress(grpcUrl,new GrpcChannelOptions { HttpHandler=gh });
        var grpc=new GradingService.GradingServiceClient(channel);
        using(var warm=await http.PostAsJsonAsync(restUrl,new { submissionId=1001,assignmentId=1,studentId="BENCH",answerText=text })) warm.EnsureSuccessStatusCode();
        await grpc.BenchmarkSubmissionAsync(req,deadline:DateTime.UtcNow.AddSeconds(10));
        restBytes.Reset(); grpcBytes.Reset();
        var sw=Stopwatch.StartNew();
        for(var i=0;i<n;i++){using var r=await http.PostAsJsonAsync(restUrl,new { submissionId=2000+i,assignmentId=1,studentId="BENCH",answerText=text });r.EnsureSuccessStatusCode();await r.Content.ReadAsByteArrayAsync();}
        sw.Stop(); var restMs=sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        for(var i=0;i<n;i++){var r=req.Clone();r.SubmissionId=2000+i;await grpc.BenchmarkSubmissionAsync(r,deadline:DateTime.UtcNow.AddSeconds(10));}
        sw.Stop();
        var restTotal=restBytes.Read+restBytes.Written;var grpcTotal=grpcBytes.Read+grpcBytes.Written;
        Console.WriteLine($"REST x{n}: sent {restBytes.Written} B, received {restBytes.Read} B, total {restTotal} B, {restMs:F1} ms");
        Console.WriteLine($"gRPC x{n}: sent {grpcBytes.Written} B, received {grpcBytes.Read} B, total {grpcTotal} B, {sw.Elapsed.TotalMilliseconds:F1} ms");
        Console.WriteLine($"gRPC/REST byte ratio: {(double)grpcTotal/restTotal:P0}; timings vary by run. TCP counters include transport/protocol bytes, warm-up excluded.");
    }
    private static async ValueTask<Stream> Connect(SocketsHttpConnectionContext c,CancellationToken t,Meter m)
    { var tcp=new TcpClient(); try { await tcp.ConnectAsync(c.DnsEndPoint.Host,c.DnsEndPoint.Port,t); return new MeteredStream(tcp.GetStream(),tcp,m); } catch { tcp.Dispose();throw; } }
    private sealed class Meter { long w,r; public long Written=>Interlocked.Read(ref w); public long Read=>Interlocked.Read(ref r); public void AddW(int n)=>Interlocked.Add(ref w,n); public void AddR(int n)=>Interlocked.Add(ref r,n); public void Reset(){Interlocked.Exchange(ref w,0);Interlocked.Exchange(ref r,0);} }
    private sealed class MeteredStream(Stream s,TcpClient tcp,Meter m):Stream
    {
        public override bool CanRead=>s.CanRead; public override bool CanSeek=>false; public override bool CanWrite=>s.CanWrite;
        public override long Length=>throw new NotSupportedException(); public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
        public override void Flush()=>s.Flush(); public override Task FlushAsync(CancellationToken t)=>s.FlushAsync(t);
        public override long Seek(long o,SeekOrigin so)=>throw new NotSupportedException(); public override void SetLength(long v)=>throw new NotSupportedException();
        public override int Read(byte[] b,int o,int c){var n=s.Read(b,o,c);m.AddR(n);return n;} public override int Read(Span<byte>b){var n=s.Read(b);m.AddR(n);return n;}
        public override async Task<int> ReadAsync(byte[]b,int o,int c,CancellationToken t){var n=await s.ReadAsync(b,o,c,t);m.AddR(n);return n;}
        public override async ValueTask<int> ReadAsync(Memory<byte>b,CancellationToken t=default){var n=await s.ReadAsync(b,t);m.AddR(n);return n;}
        public override void Write(byte[]b,int o,int c){s.Write(b,o,c);m.AddW(c);} public override void Write(ReadOnlySpan<byte>b){s.Write(b);m.AddW(b.Length);}
        public override async Task WriteAsync(byte[]b,int o,int c,CancellationToken t){await s.WriteAsync(b,o,c,t);m.AddW(c);}
        public override async ValueTask WriteAsync(ReadOnlyMemory<byte>b,CancellationToken t=default){await s.WriteAsync(b,t);m.AddW(b.Length);}
        protected override void Dispose(bool d){if(d){s.Dispose();tcp.Dispose();}base.Dispose(d);} public override async ValueTask DisposeAsync(){await s.DisposeAsync();tcp.Dispose();GC.SuppressFinalize(this);}
    }
}
