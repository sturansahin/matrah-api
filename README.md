# Matrah API

MatrahDesk için .NET 10 ve SQL Server tabanlı REST API. Proje, ön muhasebe iş akışlarını yerelde incelemek ve denemek için geliştirilmiş bir portföy demosudur.

## Özellikler

- VKN/TCKN doğrulamasıyla şirket ve yönetici kaydı.
- JWT erişim belirteci, yenileme belirteci rotasyonu ve şirket profili.
- SQL Server sağlık kontrolü, OpenAPI, Scalar ve hata yanıtlarında `ProblemDetails`.
- Domain kuralları, uygulama servisleri ve altyapı için ayrı katmanlar.

## Yerel kurulum

.NET 10 SDK, EF Core 10 CLI aracı ve Linux motoru açık Docker Desktop gerekir.

```powershell
# EF Core CLI yüklü değilse bir kez çalıştır
dotnet tool install --global dotnet-ef --version '10.*'

docker compose up -d --wait mssql
dotnet ef database update --project src/Matrah.Infrastructure --startup-project src/Matrah.Api
dotnet run --project src/Matrah.Api --launch-profile http
```

| Adres | İşlev |
| --- | --- |
| [localhost:5080/health](http://localhost:5080/health) | API ve SQL Server sağlık kontrolü |
| [localhost:5080/scalar/v1](http://localhost:5080/scalar/v1) | Etkileşimli API dokümantasyonu |
| [localhost:5080/openapi/v1.json](http://localhost:5080/openapi/v1.json) | OpenAPI sözleşmesi |

Docker SQL portu IPv4 loopback'e bağlandığında Windows'ta `localhost` zaman aşımına uğrarsa, migration ve API için aynı SQL adresini kullan:

```powershell
$sql = (Get-Content src/Matrah.Api/appsettings.json -Raw | ConvertFrom-Json).ConnectionStrings.DefaultConnection
$sql = $sql -replace '^Server=localhost,1433;', 'Server=tcp:127.0.0.1,1433;'
$env:MATRAH_DESIGN_CONNECTION_STRING = $sql
$env:ConnectionStrings__DefaultConnection = $sql
```

Varsayılan SQL parolası ve JWT imzalama anahtarı yerel demo değerleridir. Yerel testte sentetik veri kullan.

## Faz 1 · Ön muhasebe

| Uç | İşlev |
| --- | --- |
| `/api/v1/accounts` | Cari kartları, VKN/TCKN doğrulama, arama ve pasife alma |
| `/api/v1/products` | Ürün ve hizmet kartları, açılış stoku, birim ve KDV |
| `/api/v1/invoices` | Satış faturası taslağı, satır iskontosu, KDV ve kesinleştirme |
| `/api/v1/accounts/{id}/statement` | Tarih aralığı, açılış bakiyesi ve yürüyen cari bakiye |
| `/api/v1/payments` | Cari tahsilat ve ödeme, faturaya bağlı tahsilat |
| `/api/v1/catalogs/gib-codes` | Demo birim ve KDV seçenekleri |

Faz 1 işlemleri şirket bazındadır ve TRY kullanır. Fatura kesinleştirmesinde `UPDLOCK, HOLDLOCK` ile ayrılan seri numarası, ETTN, cari borç ve stok çıkışı tek transaction içinde kaydedilir. Tahsilat istekleri bir `requestId` ile yinelenen gönderimlere karşı korunur.

## Faz 2 · UBL-TR satış belgesi

`TEMELFATURA`, `TICARIFATURA` ve `EARSIVFATURA` senaryolarında TRY cinsinden `SATIS`, `TEVKIFAT`, `ISTISNA` ve `IADE` demo belgeleri üretilir. Tevkifat, demo kod kataloğunu ve doğrulanmış 2024–2026 sınırlarını kullanır. İade, kaynak satış faturasının tamamını ters kaydeder. Belge, karekodlu XSLT görünümü ve şema raporuyla birlikte sunulur. Yeni faturalarda taraf bilgileri kesinleşmede saklanır. Önceki sürümde kesinleşen faturalarda mevcut taraf bilgileri kullanılır ve raporda belirtilir.

- `GET /api/v1/invoices/{id}/document` XML, XSLT önizlemesi ve XSD sonucunu döndürür.
- `GET /api/v1/invoices/{id}/xml` XML dosyasını indirir.
- `/api/v1/xslt-templates` şirkete ait şablonları yönetir.
- `POST /api/v1/edocument/preview-raw-xml` yerel fatura XML’ini doğrular ve önizler.

Özel şablonlarda tek kök XSLT 1.0 şablonu, basit ad alanlı alan yolları, koşullar ve tek seviyeli fatura satırı döngüleri desteklenir. Desteklenmeyen gömülü şablonlarda yerleşik görüntü kullanılır. Logo ve IBAN yerleşik şablonda uygulanır. [GİB karekod kılavuzu](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/Karekod_veya_Barkod_Standardi_Kilavuzu_V.1.0.pdf) · [Yıllık fatura düzenleme sınırları](https://gib.gov.tr/yardim-ve-kaynaklar/yararli-bilgiler/fatura-duzenleme-siniri)

XSD kontrolü için resmî paketi aç ve hem `common` hem de `maindoc` klasörünü içeren `xsdrt` dizinini ayarla. [GİB UBL-TR 1.2.1 paketi](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/UBL-TR1.2.1_Paketi.zip)

```powershell
$env:UblTr__SchemaDirectory = 'C:\gib-ubltr\xsdrt'
dotnet ef database update --project src/Matrah.Infrastructure --startup-project src/Matrah.Api
dotnet run --project src/Matrah.Api --launch-profile http
```

Çıktı imzasız bir demo belgesidir. XSD raporu şema yapısını kontrol eder. Gönderim, mali mühür ve senaryoya özgü kurallar için GİB teknik kılavuzuna bak. [GİB e-Fatura entegrasyon kılavuzu](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/e-FaturaUygulamasiEntegrasyonKilavuzu-v1.9.pdf)

## Faz 3 · Mock GİB ve gelen kutusu

Kesinleşmiş ve şema kontrolünden geçmiş bir demo fatura `POST /api/v1/invoices/{id}/send-gib` ile yerel simülasyon kuyruğuna alınır. Aynı fatura tekrar gönderilirse mevcut zarf döner. `GET /api/v1/invoices/{id}/gib-envelope` zarf geçmişini, `GET /api/v1/edocument/mock/outbox` son 50 zarfı gösterir.

`POST /api/v1/edocument/mock/advance-status/{id}` çağrısı `expectedStatusCode` ile bir sonraki adıma geçer. Simülasyon sırası 1000 → 1100 → 1200 → 1220 → 1300 ve arka plan çalışanı varsayılan olarak ilerletir. Manuel test için `MockGib__AutoAdvance=false` kullanılabilir.

- `GET /api/v1/accounts/check-taxpayer/{taxNo}` yalnızca demo mükellef kataloğuna bakar.
- `POST /api/v1/edocument/sync-inbox` seçilen aktif ürün için imzasız ticari örnek fatura üretir.
- `GET /api/v1/edocument/inbox` gelen faturaları listeler. Detaydan cari ve stok kaydı, `KABUL` veya `RED` uygulama yanıtı ve mock iptal işlemleri yapılabilir. Muhasebeleştirilmiş belgede red/iptal ters cari ve stok hareketi üretir.
- `GET /api/v1/dashboard/summary` satış, satış KDV’si, vadesi geçmiş alacaklar ve kuyruk adetlerini döndürür.
- `GET /api/v1/edocument/monthly-export` gelen ve giden belge kimliklerini aylık dışa aktarım için sayfalar.

Kabul/red XML’i yerel GİB `UBL-ApplicationResponse-2.1.xsd` ile doğrulanır. Sekiz günlük sayaç simülasyon akışına aittir. [GİB e-Fatura entegrasyon kılavuzu](https://ebelge.gib.gov.tr/dosyalar/kilavuzlar/e-FaturaUygulamasiEntegrasyonKilavuzu-v1.9.pdf)

## Depo yapısı

| Dizin | Sorumluluk |
| --- | --- |
| `src/Matrah.Domain` | İş kuralları, modeller ve değer nesneleri |
| `src/Matrah.Application` | Kullanım senaryoları, DTO'lar ve doğrulama |
| `src/Matrah.Infrastructure` | EF Core, SQL Server, migration ve kimlik altyapısı |
| `src/Matrah.Api` | HTTP uçları, yetkilendirme ve OpenAPI |
| `tests/Matrah.UnitTests` | xUnit testleri |

```powershell
dotnet test Matrah.sln
```

## İlgili depolar

- [MatrahDesk mimari dokümanları](https://github.com/sturansahin/MatrahDesk)
- [Windows masaüstü istemcisi](https://github.com/sturansahin/matrah-desktop)
