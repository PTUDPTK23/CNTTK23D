var url = args.FirstOrDefault() ?? "http://localhost:5200";
try
{
    using var http = GraphqlConsole.CreateClient(url);
    var ok = await GraphqlConsole.SendQueryAsync(http, "Truy van rut gon - id va title", """
        query { books { id title } }
        """);
    ok &= await GraphqlConsole.SendQueryAsync(http, "Truy van day du - nam truong", """
        query { books { id title author year genre } }
        """);
    ok &= await GraphqlConsole.SendQueryAsync(http, "Truy van loi - price", """
        query { books { id price } }
        """, expectedStatus: 400);
    return ok ? 0 : 1;
}
catch (ArgumentException ex) { Console.Error.WriteLine(ex.Message); return 1; }
