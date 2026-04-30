# Multi-stage build for .NET Core API
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore as distinct layers
COPY ["Presentation/TT.API/TT.API.csproj", "Presentation/TT.API/"]
COPY ["Core/TT.Application/TT.Application.csproj", "Core/TT.Application/"]
COPY ["Core/TT.Contract/TT.Contract.csproj", "Core/TT.Contract/"]
COPY ["Core/TT.Domain/TT.Domain.csproj", "Core/TT.Domain/"]
COPY ["Infrastructure/TT.Persistence/TT.Persistence.csproj", "Infrastructure/TT.Persistence/"]
COPY ["Infrastructure/TT.InnerInfrastructure/TT.InnerInfrastructure.csproj", "Infrastructure/TT.InnerInfrastructure/"]
COPY ["Infrastructure/TT.Validator/TT.Validator.csproj", "Infrastructure/TT.Validator/"]

RUN dotnet restore "Presentation/TT.API/TT.API.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/Presentation/TT.API"
RUN dotnet publish "TT.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final stage/image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Install fonts and native dependencies for SkiaSharp and QuestPDF
RUN apt-get update && apt-get install -y --no-install-recommends \
    fontconfig \
    libfreetype6 \
    libicu-dev \
    libpng16-16 \
    libgl1 \
    libglib2.0-0 \
    libexpat1 \
    fonts-liberation \
    fonts-dejavu-core \
    && fc-cache -f -v \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# Set library path for SkiaSharp
ENV LD_LIBRARY_PATH="/app"

ENTRYPOINT ["dotnet", "TT.API.dll"]
