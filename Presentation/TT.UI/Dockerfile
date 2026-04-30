# Build Stage
# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

# Ensure UTF-8 encoding during build (Razor view precompilation)
ENV LANG=C.UTF-8 \
    LC_ALL=C.UTF-8 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

WORKDIR /src

# Proje dosyalarını kopyala
COPY ["Presentation/TT.UI/TT.UI.csproj", "Presentation/TT.UI/"]
COPY ["Presentation/TT.API/TT.API.csproj", "Presentation/TT.API/"]
COPY ["Core/TT.Application/TT.Application.csproj", "Core/TT.Application/"]
COPY ["Core/TT.Contract/TT.Contract.csproj", "Core/TT.Contract/"]
COPY ["Core/TT.Domain/TT.Domain.csproj", "Core/TT.Domain/"]
COPY ["Infrastructure/TT.Persistence/TT.Persistence.csproj", "Infrastructure/TT.Persistence/"]
COPY ["Infrastructure/TT.InnerInfrastructure/TT.InnerInfrastructure.csproj", "Infrastructure/TT.InnerInfrastructure/"]
COPY ["Infrastructure/TT.OuterInfrastructure/TT.OuterInfrastructure.csproj", "Infrastructure/TT.OuterInfrastructure/"]
COPY ["Infrastructure/TT.Validator/TT.Validator.csproj", "Infrastructure/TT.Validator/"]

# Bağımlılıkları geri yükle
RUN dotnet restore "Presentation/TT.UI/TT.UI.csproj"

# Geri kalan her şeyi kopyala
COPY . .
WORKDIR "/src/Presentation/TT.UI"

# Publish (Build'i de kapsar, tek adımda yapıp yer kazanıyoruz)
RUN dotnet publish "TT.UI.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Fontlar ve SkiaSharp/QuestPDF için gerekli kütüphaneler + UTF-8 locale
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
    locales \
    && sed -i '/tr_TR.UTF-8/s/^# //g' /etc/locale.gen \
    && locale-gen \
    && fc-cache -f -v \
    && rm -rf /var/lib/apt/lists/*

ENV LANG=tr_TR.UTF-8 \
    LC_ALL=tr_TR.UTF-8

COPY --from=build /app/publish .

ENV LD_LIBRARY_PATH="/app"
ENTRYPOINT ["dotnet", "TT.UI.dll"]