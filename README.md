# Lingua Desk — YMH219 Çeviri Uygulaması

YMH219 Nesne Tabanlı Programlama dersi Ek Ödev 8 için hazırlanmış Windows masaüstü çeviri uygulaması. Metni seçilen kaynak dilden hedef dile MyMemory API üzerinden çevirir; yanıt gelene kadar arayüz yanıt vermeye devam eder.

**Öğrenci:** Muhammed AHMED

**Öğrenci numarası:** 250541604

## Ekran görüntüleri

Uygulamadan alınmış canlı deneme görüntüleri:

| İngilizce → Türkçe | Türkçe → İngilizce |
| --- | --- |
| ![İngilizceden Türkçeye çeviri sonucu](docs/screenshots/01-ceviri-ekrani.png) | ![Türkçeden İngilizceye çeviri sonucu](docs/screenshots/02-ters-ceviri.png) |

## Özellikler

- Kaynak ve hedef dil seçimi, dilleri tek düğmeyle değiştirme.
- Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca, Arapça, Felemenkçe, Portekizce, Rusça, Japonca ve Çince dilleri.
- `HttpClient`, `async/await` ve `CancellationToken` ile asenkron istek ve isteği durdurma.
- `System.Text.Json` ile API yanıtı ayrıştırma; ağ, HTTP, kota ve geçersiz yanıt durumlarında açıklayıcı mesajlar.
- UTF-8 bayt sayacı ve 500 bayt sınırı; tek paragraf doğrulaması.
- Sonucu panoya kopyalama ve uygulama açıkken son çevirileri görme. Geçmiş bellekte tutulur ve uygulama kapanınca silinir.
- Pencere boyutuna uyumlu WinForms yerleşimi ve uygulamaya özel simge.

## Teknolojiler ve yapı

- C# 14, .NET 10 ve Windows Forms.
- MyMemory REST API, `HttpClient`, `async/await`, `System.Text.Json`.
- `TranslationService` API iletişimi, doğrulama ve hata eşlemesini kapsar. `LanguageCatalog` dil seçeneklerini; `TranslationHistoryItem` geçmiş öğelerini; `MainForm` arayüzü ve kullanıcı etkileşimini yönetir.
- Harici NuGet paketi kullanılmaz.

## Gereksinimler

- Windows 10 veya Windows 11.
- Kaynaktan çalıştırmak için .NET 10 SDK.
- Çeviri yapmak için internet bağlantısı ve MyMemory servisine erişim.

## Klonlama ve çalıştırma

PowerShell'de:

```powershell
git clone https://github.com/MuhammedAHMED7/YMH219-Translator.git
cd YMH219-Translator
dotnet run --project .\YMH219.Translator.csproj
```

Release derlemesi:

```powershell
dotnet build .\YMH219.Translator.csproj -c Release
```

Derleme sonrasında uygulama `bin\Release\net10.0-windows\YMH219.Translator.exe` yolundadır. Depo GitHub Actions üzerinde Windows ortamında derleme ve uygulamanın açılış denetimini çalıştırır.

## Kullanım ve veri notları

1. Kaynak ve hedef dili seçin.
2. Çevrilecek metni yazıp **Çevir** düğmesine basın. `Ctrl+Enter` kısayolu da kullanılabilir.
3. Sonucu okuyun veya **Sonucu kopyala** düğmesini kullanın.

Çeviri isteği, girdiğiniz metni seçtiğiniz dillerle birlikte MyMemory sunucusuna gönderir. MyMemory koşulları gönderilen metinlerin uzun süre saklanabildiğini, IP adresi ve ziyaret zamanı gibi erişim kayıtlarının toplanabileceğini belirtir. Özel veya kişisel bilgi içeren metinleri göndermeyin. Uygulama çevrimdışı çeviri yapmaz. API isteği tek paragraf ve en fazla 500 UTF-8 bayt kabul edecek şekilde sınırlandırılmıştır. MyMemory'nin anonim kullanım limiti günlük 5.000 karakterdir; limit ve servis kullanılabilirliği değişebilir. Çeviri kalitesi hizmetin sağladığı eşleşmelere bağlıdır.

MyMemory'nin [API belgesi](https://mymemory.translated.net/doc/spec.php) ve [kullanım sınırları](https://mymemory.translated.net/doc/usagelimits.php) geçerlidir. Bu depo ders amaçlı bir örnektir. MyMemory'nin [kullanım koşulları](https://mymemory.translated.net/terms-and-conditions) hizmetin ayrıca izin alınmadan olduğu gibi yeniden satılamayacağını belirtir. Ücretli/ticari bir ürün için uygun lisansa sahip çeviri sağlayıcısı kullanın ve gerekli izinleri alın.

## Bilinen sınırlamalar

- İnternet/API erişimi olmadan çeviri yapılamaz.
- Ücretsiz anonim kota dolduğunda istek reddedilebilir.
- Bir istekte tek paragraf ve 500 UTF-8 baytı aşmayan metin kullanılır.
- Çeviri geçmişi kalıcı dosyaya yazılmaz.
- Kaynakta kimlik bilgisi veya API anahtarı yoktur.
