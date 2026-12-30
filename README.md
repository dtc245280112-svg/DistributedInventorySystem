# Distributed Inventory & Order System (.NET 10)

Hệ thống quản lý kho và đặt hàng phân tán xây dựng trên nền tảng **.NET 10**, áp dụng kiến trúc Microservices với giao tiếp **gRPC**, **RESTful API**, cơ chế **chịu lỗi (Resilience)** và đóng gói bằng **Docker Compose**.

## 1. Kiến trúc hệ thống

Hệ thống gồm 3 thành phần chính:
- **InventoryService (gRPC Server - Port 5291):** Quản lý dữ liệu sản phẩm và tồn kho sử dụng SQLite (`inventory.db`), cung cấp các RPC xem danh sách và trừ tồn kho.
- **OrderService (ASP.NET Core Web API - Port 5051):** Tiếp nhận yêu cầu từ người dùng qua REST API, gọi gRPC sang `InventoryService` để kiểm tra/cập nhật kho. Tích hợp logging và bắt lỗi `RpcException` trả về HTTP `503` khi dịch vụ kho gặp sự cố.
- **ClientApp (Console App):** Ứng dụng giao diện dòng lệnh tương tác giúp người dùng xem danh sách sản phẩm và đặt hàng.
## 2. Cấu trúc thư mục

```text
DistributedInventorySystem/
├── src/
│   ├── InventoryService/    # gRPC Server + EF Core SQLite + Dockerfile
│   ├── OrderService/        # Web API + gRPC Client + Dockerfile
│   └── ClientApp/           # Interactive Console Client
├── docs/                    # Tài liệu dự án
├── docker-compose.yml       # Điều phối 2 service trên Docker network
├── InventorySystem.slnx
└── README.md