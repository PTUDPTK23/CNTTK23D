using EventContracts;
using static EventContracts.EventNames;
using static EventContracts.RoutingKeys;
using static EventContracts.StudentInfo;

Console.WriteLine($"{StudentInfo.Tag} Exchange se dung: {EventNames.Exchange}");

Console.WriteLine($"{StudentInfo.Tag} So routing key: {RoutingKeys.All.Length}");

Console.WriteLine($"{StudentInfo.Tag} Vi du EventId: EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}");