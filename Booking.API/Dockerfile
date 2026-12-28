# ---------- build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy only the project files first, so "restore" is cached until packages change
COPY global.json ./
COPY Booking.Domain/Booking.Domain.csproj Booking.Domain/
COPY Booking.Application/Booking.Application.csproj Booking.Application/
COPY Booking.Infrastructure/Booking.Infrastructure.csproj Booking.Infrastructure/
COPY Booking.API/Booking.API.csproj Booking.API/
RUN dotnet restore Booking.API/Booking.API.csproj

COPY . .
RUN dotnet publish Booking.API/Booking.API.csproj -c Release -o /app/publish --no-restore

# ---------- runtime stage (small image, no SDK) ----------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Run as a non-root user; the image listens on port 8080 by default
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Booking.API.dll"]