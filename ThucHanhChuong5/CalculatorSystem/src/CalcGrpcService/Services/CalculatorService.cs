using CalcGrpc;
using Grpc.Core;

namespace CalcGrpcService.Services;

public class CalculatorService : Calculator.CalculatorBase
{
    private readonly ILogger<CalculatorService> _logger;

    public CalculatorService(ILogger<CalculatorService> logger)
    {
        _logger = logger;
    }

    public override Task<CalcReply> Add(CalcRequest request, ServerCallContext context)
    {
        _logger.LogInformation("Add({A}, {B})", request.A, request.B);
        return Task.FromResult(new CalcReply { Result = request.A + request.B });
    }

    public override Task<CalcReply> Subtract(CalcRequest request, ServerCallContext context)
    {
        _logger.LogInformation("Subtract({A}, {B})", request.A, request.B);
        return Task.FromResult(new CalcReply { Result = request.A - request.B });
    }

    public override Task<CalcReply> Multiply(CalcRequest request, ServerCallContext context)
    {
        _logger.LogInformation("Multiply({A}, {B})", request.A, request.B);
        return Task.FromResult(new CalcReply { Result = request.A * request.B });
    }

    public override Task<CalcReply> Divide(CalcRequest request, ServerCallContext context)
    {
        _logger.LogInformation("Divide({A}, {B})", request.A, request.B);
        if (request.B == 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Loi: Mau so b phai khac 0."));
        }
        return Task.FromResult(new CalcReply { Result = request.A / request.B });
    }
}
