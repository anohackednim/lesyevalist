# Lesyevalist

**Windows 11 için Touchpad Kenar Kontrolü + Türkiye Top 100 Müzik Çalar.**

Masaüstünde ekranın üst-ortasında görünür-görünmez ince bir çubuk olarak duran, çok düşük RAM (~35 MB) tüketen hafif bir müzik çalar ve Precision Touchpad kenar kontrol aracı.

## Özellikler

- **Touchpad Kenar Kontrolü (Sadece en dış kenarlarda, normal kullanımı bozmaz):**
  - **En sağ kenar (yukarı / aşağı):** Ses aç / kıs *(Windows'un kendi ses çubuğu çıkar)*
  - **En üst kenar (sağa / sola):** Sonraki / Önceki şarkı
  - Sol ve alt kenarlar tamamen serbesttir; parmak ortaya kaydığında kontrol anında durur.
- **Türkiye Top 100 Müzik Çalar:**
  - Resmi YouTube Music **Top 100 Songs Turkey** listesini karışık olarak çalar.
  - Tamamen online çalar, şarkıları bilgisayara indirmez. Sıradaki şarkıların çalma adresini önceden hazırladığı için geçişler hızlıdır.
- **Sade Masaüstü Adacığı:**
  - Sadece masaüstünde (pencerelerin altında) ekranın üst-ortasında ince bir çubuk olarak durur, tarayıcı sekmeleriyle karışmaz.
  - Üzerine gelince veya parça değiştirince yumuşak animasyonla açılıp albüm kapağı, şarkı bilgisi ve kontrolleri gösterir; sonra tekrar ince çubuğa döner.
- **Sistem Tepsisi:** Duraklat/Devam Et, Karışık Çal, Touchpad Kontrolünü Aç/Kapat, Listeyi Yenile, Windows Açılışında Başlat (varsayılan kapalı) ve Çıkış.

## Gereksinimler

- Windows 10 / 11 (Precision Touchpad destekli dizüstü bilgisayar)
- `yt-dlp` ve `ffplay` (FFmpeg):
  ```powershell
  winget install yt-dlp.yt-dlp
  winget install Gyan.FFmpeg.Essentials
  ```

## Kurulum ve Çalıştırma

1. Depoyu indir:
   ```powershell
   git clone https://github.com/anohackednim/lesyevalist.git
   cd lesyevalist
   ```
2. Başlat Menüsü kısayolunu oluştur *(isteğe bağlı)*:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Kurulum.ps1
   ```
3. Çalıştır:
   - Başlat Menüsü'nden **Lesyevalist** yazıp aç, veya:
   ```powershell
   powershell -STA -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File .\TopHitsIsland.ps1
   ```

## Kapatma

Sağ alttaki sistem tepsisinde **Lesyevalist** simgesine sağ tıklayıp **Çıkış** demen yeterli; tüm arka plan işlemleri tamamen kapanır.
