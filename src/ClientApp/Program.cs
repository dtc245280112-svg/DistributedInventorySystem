using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var orderServiceUrl = "http://localhost:5051";
using var httpClient = new HttpClient { BaseAddress = new Uri(orderServiceUrl) };
var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

while (true)
{
    Console.WriteLine("\n========================================");
    Console.WriteLine("   HỆ THỐNG ĐẶT HÀNG (CLIENT APP)");
    Console.WriteLine("========================================");
    Console.WriteLine("1. Xem danh sách sản phẩm trong kho");
    Console.WriteLine("2. Đặt hàng mới");
    Console.WriteLine("0. Thoát");
    Console.Write("Chọn chức năng (0-2): ");

    var choice = Console.ReadLine()?.Trim();
    Console.WriteLine();

    switch (choice)
    {
        case "1":
            await GetProductsAsync(httpClient, jsonOptions);
            break;
        case "2":
            await CreateOrderAsync(httpClient, jsonOptions);
            break;
        case "0":
            Console.WriteLine("Đã thoát ứng dụng Client.");
            return;
        default:
            Console.WriteLine("Lựa chọn không hợp lệ, vui lòng chọn lại.");
            break;
    }
}

static async Task GetProductsAsync(HttpClient client, JsonSerializerOptions options)
{
    try
    {
        var response = await client.GetAsync("/api/products");
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"[Lỗi HTTP {(int)response.StatusCode}] {ExtractMessage(content, options)}");
            return;
        }

        var products = JsonSerializer.Deserialize<List<ProductDto>>(content, options) ?? new();
        Console.WriteLine("--- DANH SÁCH SẢN PHẨM ---");
        foreach (var p in products)
        {
            Console.WriteLine($"Mã: {p.Id,-6} | Tên: {p.Name,-30} | Giá: {p.Price:N0} VNĐ | Tồn kho: {p.StockQuantity}");
        }
    }
    catch (HttpRequestException)
    {
        Console.WriteLine("[Lỗi] Không thể kết nối tới OrderService (kiểm tra xem đã chạy cổng 5051 chưa).");
    }
}

static async Task CreateOrderAsync(HttpClient client, JsonSerializerOptions options)
{
    Console.Write("Nhập mã sản phẩm (ví dụ P001): ");
    var productId = Console.ReadLine()?.Trim();

    Console.Write("Nhập số lượng muốn mua: ");
    if (!int.TryParse(Console.ReadLine(), out var quantity) || quantity <= 0)
    {
        Console.WriteLine("[Lỗi] Số lượng phải là số nguyên lớn hơn 0.");
        return;
    }

    try
    {
        var payload = new { ProductId = productId, Quantity = quantity };
        var response = await client.PostAsJsonAsync("/api/orders", payload);
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"[Thất bại - HTTP {(int)response.StatusCode}] {ExtractMessage(content, options)}");
            return;
        }

        var order = JsonSerializer.Deserialize<OrderResponseDto>(content, options);
        Console.WriteLine("\n--- ĐẶT HÀNG THÀNH CÔNG ---");
        Console.WriteLine($"Mã đơn hàng : {order?.OrderId}");
        Console.WriteLine($"Sản phẩm    : {order?.ProductId}");
        Console.WriteLine($"Số lượng    : {order?.Quantity}");
        Console.WriteLine($"Đơn giá     : {order?.UnitPrice:N0} VNĐ");
        Console.WriteLine($"Tổng tiền   : {order?.TotalPrice:N0} VNĐ");
        Console.WriteLine($"Trạng thái  : {order?.Status}");
        Console.WriteLine($"Thông báo   : {order?.Message}");
    }
    catch (HttpRequestException)
    {
        Console.WriteLine("[Lỗi] Không thể kết nối tới OrderService (kiểm tra xem đã chạy cổng 5051 chưa).");
    }
}

static string ExtractMessage(string json, JsonSerializerOptions options)
{
    try
    {
        var err = JsonSerializer.Deserialize<ErrorDto>(json, options);
        return !string.IsNullOrWhiteSpace(err?.Message) ? err.Message : json;
    }
    catch
    {
        return json;
    }
}

record ProductDto(string Id, string Name, double Price, int StockQuantity);
record OrderResponseDto(string OrderId, string ProductId, int Quantity, double UnitPrice, double TotalPrice, string Status, string Message);
record ErrorDto(string Message);