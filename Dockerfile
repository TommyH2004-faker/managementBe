# ============================================================
# GIAI ĐOẠN 1: Build source code bằng .NET 10 SDK
# ============================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1. Copy file csproj và restore dependencies trước (tận dụng Docker layer cache)
COPY ["EnterpriseTaskManagement.Domain/EnterpriseTaskManagement.Domain.csproj", "EnterpriseTaskManagement.Domain/"]
COPY ["EnterpriseTaskManagement.Application/EnterpriseTaskManagement.Application.csproj", "EnterpriseTaskManagement.Application/"]
COPY ["EnterpriseTaskManagement.Infrastructure/EnterpriseTaskManagement.Infrastructure.csproj", "EnterpriseTaskManagement.Infrastructure/"]
COPY ["EnterpriseTaskManagement.API/EnterpriseTaskManagement.API.csproj", "EnterpriseTaskManagement.API/"]

RUN dotnet restore "EnterpriseTaskManagement.API/EnterpriseTaskManagement.API.csproj"

# 2. Copy toàn bộ mã nguồn còn lại và publish bản Release
COPY . .
WORKDIR "/src/EnterpriseTaskManagement.API"
RUN dotnet publish "EnterpriseTaskManagement.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ============================================================
# GIAI ĐOẠN 2: Runtime siêu nhẹ (chỉ chứa môi trường chạy, ~150MB)
# ============================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Cài đặt múi giờ Việt Nam
ENV TZ=Asia/Ho_Chi_Minh
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && ln -snf /usr/share/zoneinfo/$TZ /etc/localtime \
    && echo $TZ > /etc/timezone

COPY --from=build /app/publish .

# Expose cổng 5000 nội bộ trong container
ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000

ENTRYPOINT ["dotnet", "EnterpriseTaskManagement.API.dll"]

