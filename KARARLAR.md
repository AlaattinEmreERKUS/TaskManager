# Kararlar

## 1. İş kuralları Domain katmanında, `TaskItem` sınıfının içinde

- **Karar:** Durum sırası, alt görev şartı, 3 aktif görev sınırı ve yetki kontrolü `TaskItem` metotlarında. `Status` ve `AssigneeId` dışarıdan yazılamıyor, yalnızca `ChangeStatus` ve `AssignTo` ile değişiyor.
- **Neden:** 3 aktif görev sınırı iki ayrı yoldan aşılabiliyor: görevi başlatarak ve başlamış bir görevi başkasına atayarak. Kural endpoint'lerde dursaydı ikisinden birinde unutulabilirdi.
- **Alternatif:** Kuralları servis sınıflarına ya da endpoint'lere yazmak.
- **Bedeli:** `TaskItem` veritabanını göremediği için kişinin aktif görev sayısını parametre olarak alıyor. Sayının doğru ve güncel olması çağıranın sorumluluğunda; `TaskService` bunu kilitle sağlıyor.

## 2. Clean Architecture

- **Karar:** Dört proje: Domain, Application, Infrastructure, Api. Bağımlılıklar içe doğru; Domain hiçbir projeye ve pakete bağlı değil.
- **Neden:** Kurallar veritabanı ve HTTP olmadan test edilebiliyor. Domain testleri bu yüzden veritabanı kurulumu istemiyor.
- **Alternatif:** Klasörlere ayrılmış tek bir API projesi.
- **Bedeli:** Bu boyutta bir API için dosya ve proje sayısı fazla; basit bir alan eklemek birden çok katmana dokunuyor.

## 3. PostgreSQL ve Docker Compose

- **Karar:** Veritabanı PostgreSQL, `docker-compose.yml` ile açılıyor. Tablolar ve dört başlangıç kullanıcısı, uygulama ilk açıldığında migration ile oluşuyor. Entegrasyon testleri de geçici bir PostgreSQL konteynerinde çalışıyor.
- **Neden:** 3 aktif görev sınırı aynı anda gelen iki istekte de korunmalı; PostgreSQL'in satır kilidi buna uygun. Testlerin aynı veritabanında çalışması, sorguların gerçekte de aynı davranacağını gösteriyor.
- **Alternatif:** Kurulum istemeyen SQLite.
- **Bedeli:** Projeyi çalıştırmak ve entegrasyon testleri için Docker gerekiyor.

## 4. Generic repository

- **Karar:** Ortak işlemler (`GetByIdAsync`, `Add`, `Remove`) `Repository<T>` içinde. Göreve özel sorgular ondan türeyen `TaskRepository`'de. Kaydetme `IUnitOfWork` üzerinden tek yerden yapılıyor.
- **Neden:** Application katmanı EF Core'u tanımıyor. `TaskRepository`, görevi her zaman alt görevleriyle yüklüyor; bu unutulsaydı tamamlanmamış alt görevi olan bir görev Done yapılabilirdi.
- **Alternatif:** `DbContext`'i Application katmanında doğrudan kullanmak.
- **Bedeli:** EF Core'un `DbSet`'i zaten bir repository gibi çalıştığı için araya bir katman daha giriyor. Her yeni sorgu için arayüze de metot eklemek gerekiyor.

## 5. İsteği yapan kullanıcı `X-User-Id` başlığıyla belirtiliyor

- **Karar:** Her istek `X-User-Id` başlığında kullanıcı numarasını gönderiyor. `CurrentUserFilter` bütün controller'lardan önce çalışıyor; başlık yoksa veya kullanıcı bulunamazsa 401 dönüyor.
- **Neden:** Belge giriş ekranı ve JWT istemiyor. Kontrol tek yerde olduğu için yeni eklenen bir adreste unutulamaz.
- **Alternatif:** Numarayı adreste veya istek gövdesinde göndermek. GET ve DELETE isteklerinde gövde kullanılmadığı için iki farklı yöntem gerekirdi.
- **Bedeli:** Güvenli değil: isteyen herkes başka bir kullanıcının numarasını yazabilir. Gerçek kullanımda yerine kimlik doğrulama gelmeli.

## İş yükü raporu

**Sorgu:** Tek SQL sorgusu (`ReportRepository`). `Users` tablosundan `LEFT JOIN` ile başlıyor, bu yüzden hiç görevi olmayan kullanıcı da raporda kalıyor. Üç değer aynı okumada `COUNT ... FILTER` ve `AVG` ile hesaplanıyor. Süreler için `Tasks` tablosunda `StartedAt` ve `CompletedAt` tutuluyor; durum geçmişi tablosuna gitmek gerekmiyor. Bunun bedeli, aynı bilginin geçmişte de bulunması.

**İndeks:** `Tasks(CompletedAt)`. Açık görevlerde bu alan null olduğu için hem açık görevler hem son 30 günde bitenler aynı indeksten bulunuyor.

**Ölçüm** (geliştirme bilgisayarım, Docker'da PostgreSQL 17, `EXPLAIN ANALYZE`, 5 çalıştırmanın ortancası):

| Görev sayısı | İndekssiz | `CompletedAt` | `AssigneeId, CompletedAt` |
|---|---|---|---|
| 10.000 | 4,8 ms | 3,2 ms | 4,4 ms (kullanılmadı) |
| yaklaşık 200.000 | 46,6 ms | 2,3 ms | 40,5 ms (kullanılmadı) |

10.000 görevde API cevabı HTTP dahil ortanca 10,6 ms. Bu boyutta indeksin kazancı küçük. Asıl farkı, biten görevler biriktikçe ortaya çıkıyor: indeksle eski görevler hiç okunmuyor. Kişiye göre başlayan indeksi PostgreSQL kullanmadı, çünkü rapor zaten bütün kullanıcıları istiyor.

**Örnek veri:** `dotnet run --project src/TeamTasks.Api -- seed 10000`. Can'a bilerek görev verilmiyor.

## Düşünme sorusu: aynı anda gelen iki istek

**1. Bu kodda ne olur?** İkisinden yalnızca biri başarılı olur, diğeri 409 (`in_progress_limit_reached`) alır. Her iki istek de saymadan önce `Users` tablosunda Mehmet'in satırını kilitliyor. İkinci istek, birincinin transaction'ı bitene kadar bekliyor, sonra sayınca 3 görüyor ve reddediliyor.

**2. Sınırın aşılması nasıl önlendi?** Kilit eklenmeden önce iki istek de kaydetmeden önce "2 aktif görev" okuyordu ve ikisi de geçiyordu. Önce bunu gösteren testi yazdım: 9 istek aynı anda gönderildiğinde Mehmet 11 aktif göreve çıkabiliyordu. Kilitten sonra aynı test her turda 3'te kalıyor (`In_progress_limit_holds_when_requests_arrive_at_the_same_time`).

## Ek özellikler

### Race condition önlemi

- **Karar:** Görevi değiştiren her işlem bir transaction içinde önce görev satırını, sınırı ilgilendiriyorsa ardından atanan kişinin satırını kilitliyor (`SELECT ... FOR NO KEY UPDATE`).
- **Neden:** Sınır tek bir göreve değil kişiye ait. İki istek farklı görevlere dokunduğu için yalnızca görevi kilitlemek yetmezdi. Görev kilidi ise aynı görevin iki kez başlatılmasını ve görev tamamlanırken alt görev eklenmesini önlüyor.
- **Alternatif:** `Serializable` transaction ve hata alınca yeniden deneme, ya da satır sürümü (optimistic concurrency). Sürüm kontrolü farklı iki görevi değiştiren istekleri yakalayamazdı.
- **Bedeli:** Aynı kişinin görevlerini değiştiren istekler sırayla çalışıyor. Kilit SQL'i PostgreSQL'e özel.

### Idempotency

- **Karar:** `POST /tasks` ve `POST /tasks/{id}/subtasks` isteğe bağlı bir `Idempotency-Key` başlığı kabul ediyor. Aynı kullanıcı aynı anahtarla isteği tekrarlarsa yeni kayıt oluşmuyor, ilk cevap `Idempotency-Replayed: true` başlığıyla geri dönüyor. Aynı anahtar farklı bir içerikle gelirse 409 dönüyor.
- **Neden:** Cevap ağda kaybolursa istemci görevin oluşup oluşmadığını bilemez ve isteği tekrarlar. Anahtar olmadan aynı görev iki kez açılırdı. PUT ve DELETE için gerekmedi: tekrarlanan durum değişikliğini 1. kural zaten reddediyor, diğerleri aynı sonuca varıyor.
- **Alternatif:** Cevapları bellekte ya da Redis'te tutmak. Anahtar ile görev aynı transaction'da yazılmadığı için, ikisinin arasında bir hata olursa görev yine iki kez oluşabilirdi.
- **Bedeli:** Fazladan bir tablo. Eski anahtarları silen bir temizlik işi yazılmadı, tablo zamanla büyür.

### Hız sınırı

- **Karar:** IP adresi başına dakikada 300 istek (`RateLimit:RequestsPerMinute`). Aşan istek 429 ve `Retry-After` başlığı alıyor. .NET'in hazır `RateLimiter`'ı kullanıldı, ek paket yok.
- **Neden:** Hatalı bir istemci döngüye girerse veritabanını tek başına meşgul etmesin. Sınır `X-User-Id`'ye göre değil, çünkü bu başlık doğrulanmıyor; değiştiren sınırı aşardı.
- **Alternatif:** Kullanıcı başına sınır. Gerçek kimlik doğrulama eklenirse daha doğru olur.
- **Bedeli:** Aynı ofisten, aynı IP ile çıkan kişiler sınırı paylaşıyor. Sayaç bellekte olduğu için API birden çok kopya çalışırsa her kopya ayrı sayar.

## Belgede belirtilmeyen durumlar

- **Tamamlanmış göreve alt görev eklenemez.** İzin verilseydi Done bir görevin açık alt görevi olabilirdi, bu da 2. kuralla çelişir.
- **Tamamlanmış görev başkasına atanamaz.** Rapordaki ortalama tamamlama süresi görevi bitiren kişiye ait kalsın diye.
- **Bir üye, başkasının görevini önce kendine atayıp sonra ilerletebilir.** Belge güncellemeyi herkese açık bıraktığı için bu engellenmedi.
- **Durum yalnızca `PUT /tasks/{id}/status` ile değişir.** Genel güncellemede `status` gönderilirse istek sessizce yok sayılmaz, 400 döner.
- **Son tarihi bugün olan görev gecikmiş sayılmaz.** Gün UTC'ye göre belirleniyor; Türkiye'de gece 00:00 ile 03:00 arasında rapor bir önceki günü kullanır.
