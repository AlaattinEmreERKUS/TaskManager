# Ekip Görev API'si

Küçük bir yazılım ekibinin görevlerini takip ettiği REST API. Görevler atanır, alt görevlere bölünür ve To Do, In Progress, Done sırasıyla ilerler. Kurallara uymayan istekler nedeniyle birlikte reddedilir.

**Teknolojiler:** .NET 10, ASP.NET Core, EF Core, PostgreSQL 17, xUnit, Testcontainers

Tasarım kararları ve gerekçeleri: [KARARLAR.md](KARARLAR.md)

## Gerekenler

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (açık olmalı)

## Çalıştırma

Komutlar deponun ana klasöründe çalıştırılır.

```bash
docker compose up -d --wait
dotnet run --project src/TeamTasks.Api
```

Tablolar ve dört kullanıcı ilk açılışta kendiliğinden oluşur. API'yi denemek için:

- **Swagger:** http://localhost:5080/swagger
- **Hazır istekler:** [istekler.http](istekler.http) (Visual Studio, Rider veya VS Code REST Client eklentisi)

## Farklı kullanıcılarla istek atma

Her istekte `X-User-Id` başlığı gönderilir. Başlık yoksa veya kullanıcı bulunamazsa cevap 401 olur.

| Id | Kullanıcı | Rol |
|---|---|---|
| 1 | Ayşe | Yönetici |
| 2 | Mehmet | Üye |
| 3 | Zeynep | Üye |
| 4 | Can | Üye |

Swagger'da sağ üstteki **Authorize** düğmesine kullanıcı numarasını yazmak yeterlidir. Komut satırından:

```bash
curl -H "X-User-Id: 2" http://localhost:5080/tasks
```

## Adresler

| İstek | Açıklama |
|---|---|
| `GET /tasks?status=&assigneeId=&page=&pageSize=` | Sayfalı görev listesi |
| `POST /tasks` | Görev oluşturur |
| `GET /tasks/{id}` | Görevi alt görevleriyle getirir |
| `PUT /tasks/{id}` | Başlık, atanan kişi, öncelik ve son tarihi günceller |
| `DELETE /tasks/{id}` | Görevi siler |
| `PUT /tasks/{id}/status` | Durumu ilerletir |
| `GET /tasks/{id}/status-changes` | Durum geçmişi |
| `POST /tasks/{id}/subtasks` | Alt görev ekler |
| `PUT /tasks/{id}/subtasks/{subTaskId}/complete` | Alt görevi tamamlar |
| `GET /reports/workload` | İş yükü raporu |

Durumlar: `ToDo`, `InProgress`, `Done`. Öncelikler: `Low`, `Medium`, `High`.

İki `POST` adresi de isteğe bağlı `Idempotency-Key` başlığını kabul eder: aynı anahtarla tekrarlanan istek ikinci bir kayıt oluşturmaz.

### Hata cevabı

Bütün hatalar aynı biçimdedir. `code` alanı sabittir, `detail` nedeni açıklar:

```json
{
  "title": "Conflict",
  "status": 409,
  "detail": "Bir kullanıcının aynı anda en fazla 3 görevi InProgress olabilir.",
  "code": "in_progress_limit_reached"
}
```

| Kod | Ne zaman |
|---|---|
| 400 | Eksik veya geçersiz alan |
| 401 | Kullanıcı belirtilmemiş veya bulunamadı |
| 403 | Bu görevin durumunu değiştirme yetkisi yok |
| 404 | Görev veya alt görev bulunamadı |
| 409 | İstek bir iş kuralıyla çelişiyor |
| 429 | Dakikada 300 istek sınırı aşıldı |

## Testler

```bash
dotnet test
```

Entegrasyon testleri kendi geçici PostgreSQL konteynerini açar, bu yüzden Docker'ın çalışıyor olması gerekir. Yukarıdaki veritabanına dokunmazlar. Yalnızca iş kuralı testleri (Docker gerekmez):

```bash
dotnet test tests/TeamTasks.Domain.Tests
```

## Örnek veri

10.000 görev ekler:

```bash
dotnet run --project src/TeamTasks.Api -- seed 10000
```

Veritabanını sıfırlamak için:

```bash
docker compose down -v
```

## Proje yapısı

```text
src/
  TeamTasks.Domain          Görev, alt görev ve iş kuralları
  TeamTasks.Application     İşlemler ve veritabanı arayüzleri
  TeamTasks.Infrastructure  EF Core, PostgreSQL sorguları, migration'lar
  TeamTasks.Api             Adresler, kullanıcı kontrolü, hata cevapları
tests/
  TeamTasks.Domain.Tests        İş kuralları
  TeamTasks.IntegrationTests    Veritabanı ve HTTP
```
