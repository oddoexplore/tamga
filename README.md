# Tamga

- **Amaç:** (Tamga) SQL Server veritabanlarını tarihli yedekleyen ve klasördeki en yeni yedeği geri yükleyen masaüstü programı (çok datalı müşterilerde elle yedeklemeyi hızlandırmak için).
- **Tür:** program
- **Dil/teknoloji:** C# .NET 8 WinForms, Microsoft.Data.SqlClient 6.1.1 (8.x .NET 8'i desteklemiyor), xUnit
- **Nasıl çalıştırılır:** `yayinla.ps1` → `publish\Tamga.exe` (tek dosya, .NET kurulumu gerekmez; `publish\` git'e girmez). SQL Server'ın kurulu olduğu bilgisayara kopyalayıp çalıştırın.
- **Testler:** `dotnet test` (SQL gerektirmeyenler). Gerçek SQL testi için `SQLTEST_CONN` ortam değişkeni tanımlayın; test yalnızca kendi açıp sildiği `zz_SqlYedekTest_*` veritabanına dokunur.

## Kullanım
1. **Sunucu:** listeden seç ("Ağı tara") veya adı yaz, kimlik doğrulamayı seç, Bağlan. "Hatırla" işaretliyse sunucu (şifre DPAPI ile şifreli) `%AppData%\Tamga\baglantilar.json` içine kaydedilir.
2. **Yedekle:** veritabanlarını işaretle, klasörü seç (sunucunun diskinde olmalı), başlat. Eski yedek varsa silinsin mi diye sorar; silme yeni yedek başarılı bittikten sonra olur.
3. **Geri yükle:** klasörü seç, her DB için bulunan en yeni yedeği işaretle, onayla. Tek DB işaretliyken hedef ad değiştirilerek yeni adla da geri yüklenebilir.

## Logo ve ad
- Ad: **Tamga**. Logo: Kayı boyunun ok-yay tamgasının sadeleştirilmiş, köşeli yorumu (iki yanda ok, ortada oklu yay, alta mühür çizgisi).
- Yeniden üretmek için: `tools\ikon-uret.ps1` → `assets\tamga-logo.png` ve `src\Tamga\Assets\Tamga.ico`.
- Eski adı SqlYedekleme idi; kayıtlı bağlantılar `%AppData%\SqlYedekleme` konumundan ilk açılışta `%AppData%\Tamga` konumuna otomatik kopyalanır.

## Yeni sürüm yayınlama
`.\surum-yayinla.ps1 -Surum 1.0.2 -Not "Ne değişti"` : testleri çalıştırır, exe üretir, kaynağı herkese açık `oddoexplore/tamga` reposuna gönderir ve release açar. `-Deneme` ile hiçbir şey göndermeden önizler. İç notlar (DURUM/KARARLAR) açık repoya gitmez.

