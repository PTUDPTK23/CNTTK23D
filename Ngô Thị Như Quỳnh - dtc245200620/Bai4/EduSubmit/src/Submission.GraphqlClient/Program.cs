var url = args.FirstOrDefault() ?? "http://localhost:5000";
try
{
    using var http = GraphqlConsole.CreateClient(url);
    var ok = await GraphqlConsole.SendQueryAsync(http, "Danh sach cho sinh vien", """
        query { assignments { id title isOpen } }
        """);
    ok &= await GraphqlConsole.SendQueryAsync(http, "Bang dieu khien giang vien", """
        query { assignments { id title dueDate submissionCount } }
        """);
    ok &= await GraphqlConsole.SendQueryAsync(http, "Truy van loi - score", """
        query { assignments { id score } }
        """, expectedStatus: 400);
    ok &= await Measurements.RunAsync(http);
    return ok ? 0 : 1;
}
catch (ArgumentException ex) { Console.Error.WriteLine(ex.Message); return 1; }
