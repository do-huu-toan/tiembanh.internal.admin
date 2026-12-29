FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY FlowerShop.Domain/FlowerShop.Domain.csproj FlowerShop.Domain/
COPY FlowerShop.Application/FlowerShop.Application.csproj FlowerShop.Application/
COPY FlowerShop.Infrastructure/FlowerShop.Infrastructure.csproj FlowerShop.Infrastructure/
COPY FlowerShop.Api/FlowerShop.Api.csproj FlowerShop.Api/
RUN dotnet restore FlowerShop.Api/FlowerShop.Api.csproj

COPY . ./
RUN dotnet publish FlowerShop.Api/FlowerShop.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends tzdata \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish ./

RUN mkdir -p /app/data /app/wwwroot/uploads

ENV ASPNETCORE_URLS=http://+:5081
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/flowershop.db"
ENV TZ=Asia/Ho_Chi_Minh

EXPOSE 5081

ENTRYPOINT ["dotnet", "FlowerShop.Api.dll"]
