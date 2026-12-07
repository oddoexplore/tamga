# Tamga

SQL Server veritabanlarını tarihli olarak yedekleyen ve klasördeki en yeni yedeği geri yükleyen Windows programı. Çok veriye sahip sunucularda elle yedeklemeyi hızlandırmak için yapıldı.

## İndir

**[Tamga.exe'yi indir](https://github.com/oddoexplore/tamga/releases/latest/download/Tamga.exe)** (en son sürüm, yaklaşık 71 MB)

Tek dosyadır, kurulum gerektirmez; 64 bit Windows 10/11'de çalışır. Kopyalayıp çalıştırmak yeterlidir. İlk açılışta Windows SmartScreen uyarı çıkarırsa **Ek bilgi → Yine de çalıştır** deyin (program imzalı değildir). Tüm sürümler: [Releases](https://github.com/oddoexplore/tamga/releases)

## Kullanım

1. **Sunucu:** Listeden seçin ("Ağı tara") veya sunucu adını yazın, kimlik doğrulamayı seçip Bağlan'a basın. "Hatırla" işaretliyse sunucu kaydedilir (şifre Windows hesabına bağlı şifrelenir).
2. **Yedekle:** Veritabanlarını işaretleyin, klasörü seçin (sunucunun diskinde olmalı), başlatın. Dosyalar tarihli adlandırılır (`Mikro_2026-12-02_153005.bak`). Eski yedek varsa silinsin mi diye sorar; silme yeni yedek başarıyla bittikten sonra yapılır.
3. **Geri yükle:** Yedek klasörünü seçin, her veritabanı için bulunan en yeni yedeği işaretleyin, onaylayın. Tek veritabanı işaretliyken hedef ad değiştirilerek yeni adla da geri yüklenebilir.
