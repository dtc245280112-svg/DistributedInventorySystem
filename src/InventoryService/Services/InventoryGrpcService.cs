using Grpc.Core;
using InventoryService.Data;
using InventoryService.Grpc;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Services;

public class InventoryGrpcService : InventoryGrpc.InventoryGrpcBase
{
    private readonly InventoryDbContext _db;
    private readonly ILogger<InventoryGrpcService> _logger;

    public InventoryGrpcService(InventoryDbContext db, ILogger<InventoryGrpcService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public override async Task<CheckStockResponse> CheckStock(CheckStockRequest request, ServerCallContext context)
    {
        _logger.LogInformation("Checking stock for ProductId: {ProductId}", request.ProductId);
        var product = await _db.Products.FindAsync(request.ProductId);

        if (product == null)
            return new CheckStockResponse { Exists = false, AvailableQuantity = 0 };

        return new CheckStockResponse
        {
            Exists = true,
            ProductName = product.Name,
            Price = (double)product.Price,
            AvailableQuantity = product.StockQuantity
        };
    }

    public override async Task<ReserveStockResponse> ReserveStock(ReserveStockRequest request, ServerCallContext context)
    {
        _logger.LogInformation("Reserving {Quantity} units for ProductId: {ProductId}", request.Quantity, request.ProductId);
        var product = await _db.Products.FindAsync(request.ProductId);

        if (product == null)
            return new ReserveStockResponse { Success = false, Message = "Sản phẩm không tồn tại." };

        if (request.Quantity <= 0 || product.StockQuantity < request.Quantity)
        {
            return new ReserveStockResponse
            {
                Success = false,
                Message = $"Không đủ hàng tồn kho (Còn lại: {product.StockQuantity})."
            };
        }

        product.StockQuantity -= request.Quantity;
        await _db.SaveChangesAsync();

        return new ReserveStockResponse
        {
            Success = true,
            Message = "Giữ hàng thành công.",
            UnitPrice = (double)product.Price
        };
    }

    public override async Task<ProductListResponse> GetAllProducts(EmptyRequest request, ServerCallContext context)
    {
        var products = await _db.Products.ToListAsync();
        var response = new ProductListResponse();
        response.Products.AddRange(products.Select(p => new ProductItem
        {
            Id = p.Id,
            Name = p.Name,
            Price = (double)p.Price,
            StockQuantity = p.StockQuantity
        }));
        return response;
    }
}