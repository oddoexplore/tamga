# Tamga

- **AmaÃ§:** (Tamga) SQL Server veritabanlarÄ±nÄ± tarihli yedekleyen ve klasÃ¶rdeki en yeni yedeÄŸi geri yÃ¼kleyen masaÃ¼stÃ¼ programÄ± (Ã§ok datalÄ± mÃ¼ÅŸterilerde elle yedeklemeyi hÄ±zlandÄ±rmak iÃ§in).
- **TÃ¼r:** program
- **Dil/teknoloji:** C# .NET 8 WinForms, Microsoft.Data.SqlClient 6.1.1 (8.x .NET 8'i desteklemiyor), xUnit
- **NasÄ±l Ã§alÄ±ÅŸtÄ±rÄ±lÄ±r:** `yayinla.ps1` â†’ `publish\Tamga.exe` (tek dosya, .NET kurulumu gerekmez; `publish\` git'e girmez). SQL Server'Ä±n kurulu olduÄŸu bilgisayara kopyalayÄ±p Ã§alÄ±ÅŸtÄ±rÄ±n.
- **Testler:** `dotnet test` (SQL gerektirmeyenler). GerÃ§ek SQL testi iÃ§in `SQLTEST_CONN` ortam deÄŸiÅŸkeni tanÄ±mlayÄ±n; test yalnÄ±zca kendi aÃ§Ä±p sildiÄŸi `zz_SqlYedekTest_*` veritabanÄ±na dokunur.

## KullanÄ±m
1. **Sunucu:** listeden seÃ§ ("AÄŸÄ± tara") veya adÄ± yaz, kimlik doÄŸrulamayÄ± seÃ§, BaÄŸlan. "HatÄ±rla" iÅŸaretliyse sunucu (ÅŸifre DPAPI ile ÅŸifreli) `%AppData%\SqlYedekleme\baglantilar.json` iÃ§ine kaydedilir.
2. **Yedekle:** veritabanlarÄ±nÄ± iÅŸaretle, klasÃ¶rÃ¼ seÃ§ (sunucunun diskinde olmalÄ±), baÅŸlat. Eski yedek varsa silinsin mi diye sorar; silme yeni yedek baÅŸarÄ±lÄ± bittikten sonra olur.
3. **Geri yÃ¼kle:** klasÃ¶rÃ¼ seÃ§, her DB iÃ§in bulunan en yeni yedeÄŸi iÅŸaretle, onayla. Tek DB iÅŸaretliyken hedef ad deÄŸiÅŸtirilerek yeni adla da geri yÃ¼klenebilir.

## Logo ve ad
- Ad: **Tamga**. Logo: KayÄ± boyunun ok-yay tamgasÄ±nÄ±n sadeleÅŸtirilmiÅŸ, kÃ¶ÅŸeli yorumu (iki yanda ok, ortada oklu yay, alta mÃ¼hÃ¼r Ã§izgisi).
- Yeniden Ã¼retmek iÃ§in: `tools\ikon-uret.ps1` â†’ `assets\tamga-logo.png` ve `src\Tamga\Assets\Tamga.ico`.
- Eski adÄ± SqlYedekleme idi; kayÄ±tlÄ± baÄŸlantÄ±lar `%AppData%\SqlYedekleme` konumundan ilk aÃ§Ä±lÄ±ÅŸta `%AppData%\Tamga` konumuna otomatik kopyalanÄ±r.

