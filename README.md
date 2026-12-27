# matrah-api

**Matrah** Ön Muhasebe & GİB E-Dönüşüm platformunun **.NET 10 LTS** tabanlı REST API backend servisidir.

## Mimari (4+1 Clean-Layered)
- `src/Matrah.Domain` — Saf iş kuralları, `TaxNumber` (VKN/TCKN checksum), `Result<T>`, `Company`, `User`
- `src/Matrah.Application` — Servisler, DTO sözleşmeleri, FluentValidation doğrulayıcıları, soyutlamalar
- `src/Matrah.Infrastructure` — EF Core 10, MSSQL (`Turkish_CI_AS`, `VARCHAR(11)`, Global Query Filter), `UnitOfWork`, JWT + Refresh Token Rotation, PBKDF2
- `src/Matrah.Api` — Controllers, `IExceptionHandler` (`ProblemDetails`), Serilog, `/health` MSSQL kontrolü, .NET 10 OpenAPI + **Scalar** (`/scalar/v1`)
- `tests/Matrah.UnitTests` — xUnit birim testleri

## Hızlı Başlangıç (Docker Compose + MSSQL)

```powershell
# 1. SQL Server 2025 (Turkish_CI_AS) container'ını başlat
docker compose up -d mssql

# 2. EF Core migration'ı uygula
dotnet ef database update --project src/Matrah.Infrastructure --startup-project src/Matrah.Api

# 3. API'yi çalıştır (HTTP: http://localhost:5080 | Scalar UI: http://localhost:5080/scalar/v1)
dotnet run --project src/Matrah.Api
```

## Faz 0 Endpoint'leri
- `GET /health` — API ve MSSQL bağlantı durumu
- `POST /api/v1/auth/register` — Şirket + Admin kullanıcı kaydı (VKN/TCKN doğrulamalı)
- `POST /api/v1/auth/login` — JWT Access + Refresh Token
- `POST /api/v1/auth/refresh` — Refresh Token Rotation
- `POST /api/v1/auth/logout` — Refresh Token iptali
- `GET /api/v1/auth/me` — Aktif kullanıcı bilgisi
- `GET / PUT /api/v1/company` — Şirket profili görüntüleme ve güncelleme (`Admin`)
