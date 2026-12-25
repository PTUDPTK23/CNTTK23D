using EventContracts;
string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}";
Console.WriteLine($"{StudentInfo.Tag} Exchange: {EventNames.Exchange}");
Console.WriteLine($"{StudentInfo.Tag} {string.Join(", ", RoutingKeys.All)}");
Console.WriteLine($"{StudentInfo.Tag} {NextId()}");
