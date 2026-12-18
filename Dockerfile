FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY MBOS.Hub.CanvasserCash.sln ./
COPY CanvasserCash.Web/CanvasserCash.Web.csproj CanvasserCash.Web/
COPY CanvasserCash.Application/CanvasserCash.Application.csproj CanvasserCash.Application/
COPY CanvasserCash.core/CanvasserCash.core.csproj CanvasserCash.core/
COPY CanvasserCash.Infrastructure/CanvasserCash.Infrastructure.csproj CanvasserCash.Infrastructure/
RUN dotnet restore CanvasserCash.Web/CanvasserCash.Web.csproj

COPY CanvasserCash.Web/ CanvasserCash.Web/
COPY CanvasserCash.Application/ CanvasserCash.Application/
COPY CanvasserCash.core/ CanvasserCash.core/
COPY CanvasserCash.Infrastructure/ CanvasserCash.Infrastructure/

RUN dotnet publish CanvasserCash.Web/CanvasserCash.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "CanvasserCash.Web.dll"]
