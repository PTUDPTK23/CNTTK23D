using EventContracts;

Console.WriteLine($"{StudentInfo.Tag} Exchange: {EventNames.Exchange}");
Console.WriteLine($"{StudentInfo.Tag} So routing key: {RoutingKeys.All.Length}");
Console.WriteLine($"{StudentInfo.Tag} EventId: {StudentInfo.NextId()}");
