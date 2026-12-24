# syntax=docker/dockerfile:1
# Context = thư mục `dotnet publish` của CI (đã test), không build lại trong image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
WORKDIR /app
COPY . .
EXPOSE 8080
ENTRYPOINT ["dotnet", "KycService.Api.dll"]
