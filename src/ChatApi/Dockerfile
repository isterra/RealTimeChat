# ===========================
# STAGE 1: build
# ===========================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copia apenas o projeto do ChatApi
COPY . .

# Restaura dependências
RUN dotnet restore

# Publica em Release
RUN dotnet publish -c Release -o /app/publish

# ===========================
# STAGE 2: runtime
# ===========================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Copia SOMENTE a saída publicada (não copia código-fonte nem global.json)
COPY --from=build /app/publish .

# Define porta interna da aplicação
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Aqui é ChatApi.dll (não AuthApi.dll)
ENTRYPOINT ["dotnet", "ChatApi.dll"]
