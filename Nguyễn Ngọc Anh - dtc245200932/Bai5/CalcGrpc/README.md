# CalcGrpc

A unary and server-streaming gRPC calculator. The server listens for plaintext HTTP/2 on `http://localhost:5200`.

## Run

From this directory, start the server:

```powershell
dotnet run --project .\CalcGrpc.Server
```

In another terminal, run the sample client:

```powershell
dotnet run --project .\CalcGrpc.Client
```

The client demonstrates the four unary arithmetic methods, maps division by zero to gRPC `InvalidArgument`, and reads a streamed multiplication table. Calls use deadlines; the streaming call also accepts a cancellation token. The `.proto` contract is compiled during each project build; generated files should not be edited.
