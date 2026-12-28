# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj của OrderService và file proto từ InventoryService (nếu OrderService tham chiếu tới)
COPY ["src/OrderService/OrderService.csproj", "src/OrderService/"]
COPY ["src/InventoryService/Protos/", "src/InventoryService/Protos/"]
RUN dotnet restore "src/OrderService/OrderService.csproj"

COPY ["src/OrderService/", "src/OrderService/"]
WORKDIR "/src/src/OrderService"
RUN dotnet publish "OrderService.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Run
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "OrderService.dll"]