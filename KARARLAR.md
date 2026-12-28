# Kararlar

## 1. İş kuralları Domain katmanında, `TaskItem` sınıfının içinde

- **Karar:** Durum sırası, alt görev şartı, 3 aktif görev sınırı ve yetki kontrolü `TaskItem` metotlarında. `Status` ve `AssigneeId` dışarıdan yazılamıyor, yalnızca `ChangeStatus` ve `AssignTo` ile değişiyor.
- **Neden:** 3 aktif görev sınırı iki ayrı yoldan aşılabiliyor: görevi başlatarak ve başlamış bir görevi başkasına atayarak. Kural endpoint'lerde dursaydı ikisinden birinde unutulabilirdi.
- **Alternatif:** Kuralları servis sınıflarına ya da endpoint'lere yazmak.
- **Bedeli:** `TaskItem` veritabanını göremediği için kişinin aktif görev sayısını parametre olarak alıyor. Sayının doğru ve güncel olması çağıranın sorumluluğunda.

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

## Belgede belirtilmeyen durumlar

- **Tamamlanmış göreve alt görev eklenemez.** İzin verilseydi Done bir görevin açık alt görevi olabilirdi, bu da 2. kuralla çelişir.
- **Tamamlanmış görev başkasına atanamaz.** Rapordaki ortalama tamamlama süresi görevi bitiren kişiye ait kalsın diye.
- **Bir üye, başkasının görevini önce kendine atayıp sonra ilerletebilir.** Belge güncellemeyi herkese açık bıraktığı için bu engellenmedi.
- **Durum yalnızca `PUT /tasks/{id}/status` ile değişir.** Genel güncellemede `status` gönderilirse istek sessizce yok sayılmaz, 400 döner.
