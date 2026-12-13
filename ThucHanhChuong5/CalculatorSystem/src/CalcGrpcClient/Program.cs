using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new Calculator.CalculatorClient(channel);

var add = await client.AddAsync(new CalcRequest { A = 10, B = 20 });
Console.WriteLine($"Add(10, 20) = {add.Result}");

var sub = await client.SubtractAsync(new CalcRequest { A = 20, B = 8 });
Console.WriteLine($"Subtract(20, 8) = {sub.Result}");

var mul = await client.MultiplyAsync(new CalcRequest { A = 7, B = 8 });
Console.WriteLine($"Multiply(7, 8) = {mul.Result}");

var div = await client.DivideAsync(new CalcRequest { A = 100, B = 4 });
Console.WriteLine($"Divide(100, 4) = {div.Result}");

try
{
    await client.DivideAsync(new CalcRequest { A = 10, B = 0 });
}
catch (RpcException ex)
{
    Console.WriteLine($"Chia 0: {ex.StatusCode} - {ex.Status.Detail}");
}

try
{
    await client.AddAsync(
        new CalcRequest { A = 1, B = 2 },
        deadline: DateTime.UtcNow.AddMilliseconds(-1));
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
{
    Console.WriteLine($"Deadline: {ex.StatusCode}");
}

using var cts = new CancellationTokenSource();
cts.Cancel();
try
{
    await client.AddAsync(
        new CalcRequest { A = 3, B = 4 },
        cancellationToken: cts.Token);
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
{
    Console.WriteLine($"Huy yeu cau: {ex.StatusCode}");
}
