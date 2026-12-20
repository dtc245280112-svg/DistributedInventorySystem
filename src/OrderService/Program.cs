using Grpc.Net.Client;
using InventoryService.Grpc;
var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// Địa chỉ của InventoryService đang chạy ở cổng 5291
var inventoryServiceUrl = "http://localhost:5291";

// 1. API kiểm tra nhanh OrderService có đang sống không
app.MapGet("/", () => "OrderService đang hoạt động!");

// 2. API xem toàn bộ sản phẩm (gọi gRPC sang InventoryService)
app.MapGet("/api/products", async () =>
{
    using var channel = GrpcChannel.ForAddress(inventoryServiceUrl);
    var client = new InventoryGrpc.InventoryGrpcClient(channel);

    var response = await client.GetAllProductsAsync(new EmptyRequest());
    return Results.Ok(response.Products);
});

// 3. API tạo đơn hàng (gọi gRPC ReserveStock để kiểm tra & trừ kho)
app.MapPost("/api/orders", async (CreateOrderRequest request) =>
{
    using var channel = GrpcChannel.ForAddress(inventoryServiceUrl);
    var client = new InventoryGrpc.InventoryGrpcClient(channel);

    var reserveResponse = await client.ReserveStockAsync(new ReserveStockRequest
    {
        ProductId = request.ProductId,
        Quantity = request.Quantity
    });

    if (!reserveResponse.Success)
    {
        return Results.BadRequest(new
        {
            Message = reserveResponse.Message
        });
    }

    var totalPrice = reserveResponse.UnitPrice * request.Quantity;

    return Results.Ok(new
    {
        OrderId = Guid.NewGuid().ToString().Substring(0, 8).ToUpper(),
        request.ProductId,
        request.Quantity,
        UnitPrice = reserveResponse.UnitPrice,
        TotalPrice = totalPrice,
        Status = "Confirmed",
        Message = "Đặt hàng thành công!"
    });
});

app.Run();

// Model nhận dữ liệu JSON từ Postman
record CreateOrderRequest(string ProductId, int Quantity);