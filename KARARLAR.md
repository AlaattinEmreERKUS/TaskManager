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

## Belgede belirtilmeyen durumlar

- **Tamamlanmış göreve alt görev eklenemez.** İzin verilseydi Done bir görevin açık alt görevi olabilirdi, bu da 2. kuralla çelişir.
- **Tamamlanmış görev başkasına atanamaz.** Rapordaki ortalama tamamlama süresi görevi bitiren kişiye ait kalsın diye.
- **Bir üye, başkasının görevini önce kendine atayıp sonra ilerletebilir.** Belge güncellemeyi herkese açık bıraktığı için bu engellenmedi.
