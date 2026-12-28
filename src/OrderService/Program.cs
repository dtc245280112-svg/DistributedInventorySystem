using Grpc.Core;
using Grpc.Net.Client;
using InventoryService.Grpc;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình Logging rõ ràng trên Console
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

// Địa chỉ của InventoryService đang chạy ở cổng 5291
var inventoryServiceUrl = builder.Configuration["InventoryServiceUrl"] ?? "http://localhost:5291";
// 1. API kiểm tra nhanh OrderService có đang sống không
app.MapGet("/", () => "OrderService đang hoạt động!");

// 2. API xem toàn bộ sản phẩm (gọi gRPC sang InventoryService)
app.MapGet("/api/products", async (ILogger<Program> logger) =>
{
    logger.LogInformation("[OrderService] Nhận yêu cầu GET /api/products. Đang gọi gRPC tới {Url}...", inventoryServiceUrl);
    try
    {
        using var channel = GrpcChannel.ForAddress(inventoryServiceUrl);
        var client = new InventoryGrpc.InventoryGrpcClient(channel);

        var response = await client.GetAllProductsAsync(new EmptyRequest());
        logger.LogInformation("[OrderService] Lấy thành công {Count} sản phẩm từ InventoryService.", response.Products.Count);
        return Results.Ok(response.Products);
    }
    catch (RpcException ex)
    {
        logger.LogError(ex, "[OrderService] Lỗi kết nối gRPC tới InventoryService khi lấy sản phẩm. Status: {Status}", ex.StatusCode);
        return Results.Json(
            new { Message = "Hệ thống kho đang bảo trì, vui lòng thử lại sau." },
            statusCode: StatusCodes.Status503ServiceUnavailable
        );
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "[OrderService] Lỗi không xác định khi lấy sản phẩm.");
        return Results.Json(
            new { Message = "Đã xảy ra lỗi hệ thống, vui lòng thử lại sau." },
            statusCode: StatusCodes.Status500InternalServerError
        );
    }
});

// 3. API tạo đơn hàng (gọi gRPC ReserveStock để kiểm tra & trừ kho)
app.MapPost("/api/orders", async (CreateOrderRequest request, ILogger<Program> logger) =>
{
    logger.LogInformation("[OrderService] Nhận yêu cầu POST /api/orders cho sản phẩm {ProductId}, số lượng {Quantity}.",
        request.ProductId, request.Quantity);

    if (string.IsNullOrWhiteSpace(request.ProductId) || request.Quantity <= 0)
    {
        return Results.BadRequest(new { Message = "Mã sản phẩm không hợp lệ hoặc số lượng phải lớn hơn 0." });
    }

    try
    {
        using var channel = GrpcChannel.ForAddress(inventoryServiceUrl);
        var client = new InventoryGrpc.InventoryGrpcClient(channel);

        logger.LogInformation("[OrderService] Đang gọi gRPC ReserveStock tới InventoryService...");
        var reserveResponse = await client.ReserveStockAsync(new ReserveStockRequest
        {
            ProductId = request.ProductId,
            Quantity = request.Quantity
        });

        if (!reserveResponse.Success)
        {
            logger.LogWarning("[OrderService] Từ chối đơn hàng {ProductId}: {Reason}", request.ProductId, reserveResponse.Message);
            return Results.BadRequest(new
            {
                Message = reserveResponse.Message
            });
        }

        var orderId = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();
        var totalPrice = reserveResponse.UnitPrice * request.Quantity;

        logger.LogInformation("[OrderService] Xác nhận đơn hàng {OrderId} thành công. Tổng tiền: {TotalPrice}.", orderId, totalPrice);

        return Results.Ok(new
        {
            OrderId = orderId,
            request.ProductId,
            request.Quantity,
            UnitPrice = reserveResponse.UnitPrice,
            TotalPrice = totalPrice,
            Status = "Confirmed",
            Message = "Đặt hàng thành công!"
        });
    }
    catch (RpcException ex)
    {
        logger.LogError(ex, "[OrderService] Mất kết nối tới InventoryService khi tạo đơn {ProductId}. Status: {Status}",
            request.ProductId, ex.StatusCode);

        return Results.Json(
            new { Message = "Hệ thống kho đang bảo trì, vui lòng thử lại sau." },
            statusCode: StatusCodes.Status503ServiceUnavailable
        );
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "[OrderService] Lỗi không xác định khi tạo đơn hàng.");
        return Results.Json(
            new { Message = "Đã xảy ra lỗi hệ thống, vui lòng thử lại sau." },
            statusCode: StatusCodes.Status500InternalServerError
        );
    }
});

app.Run();

// Model nhận dữ liệu JSON từ Client/Postman
record CreateOrderRequest(string ProductId, int Quantity);