# Hardware Forge

**Hardware Forge**, bilgisayar donanımlarını incelemek, karşılaştırmak, uyumlu parçalarla bilgisayar toplamak ve yapay zekâ desteğiyle donanım önerileri almak için geliştirilmiş Windows masaüstü uygulamasıdır. Proje, C# ve .NET 10 kullanılarak hazırlanmış; kullanıcı arayüzü DevExpress WinForms bileşenleriyle modern ve düzenli bir görünüme kavuşturulmuştur.

Bu depo, Yazılım Mühendisliği dersi kapsamında geliştirilen Hardware Forge projesinin kaynak kodlarını içerir.

## Ekran Görüntüleri - - -

## Projenin Amacı

Bilgisayar toplamak isteyen kullanıcılar çoğu zaman CPU, GPU, anakart, RAM, SSD ve monitör gibi parçaların teknik özelliklerini ayrı ayrı araştırmak zorunda kalır. Hardware Forge bu süreci tek uygulamada toplamayı amaçlar. Kullanıcı ürünleri görüntüleyebilir, karşılaştırabilir, kendi sistemlerini kaydedebilir ve AI Advisor üzerinden doğal dilde öneri isteyebilir.

Uygulama yalnızca ürün listesi göstermez. Ürün verilerini veritabanında tutar; karşılaştırma, uyumluluk, toplam fiyat ve AI önerisi gibi işlemleri backend servisleri üzerinden yürütür.

## Temel Özellikler

### 1. Home – Ürün Kataloğu
- CPU, GPU, Motherboard, RAM, SSD ve Monitor kategorilerini görüntüleme.
- Ürün adı, marka, kategori ve fiyat bilgilerini inceleme.
- Ürün arama ve fiyat sıralaması.
- DevExpress tabanlı tablo, kart ve düzenli veri sunum bileşenleriyle katalogda gezinme.

### 2. Compare – Ürün Karşılaştırma
- Aynı ürün kategorisindeki donanımları karşılaştırma.
- CPU ve GPU ürünlerini kendi benchmark değerlerine göre değerlendirme.
- Performans değerlerini fiyat bilgisiyle birlikte gösterme.
- Performansı temel ölçüt olarak ele alma; fiyat/performans oranını ek değerlendirme olarak sunma.

### 3. My Builds – Bilgisayar Toplama
- Birden fazla isimlendirilmiş bilgisayar sistemi oluşturma.
- Sisteme parça ekleme, çıkarma, değiştirme ve miktar düzenleme.
- Kayıtlı sistemleri tekrar açma ve güncelleme.
- DevExpress arayüzünde seçili sistemin parçalarını ve toplam maliyetini düzenli biçimde görüntüleme.

### 4. Build Report – Sistem Raporu
- Sistemdeki ürünleri ve miktarlarını listeleme.
- Ara toplamı hesaplama.
- %20 KDV tutarını hesaplama.
- KDV dâhil toplam maliyeti gösterme.
- Rapor görünümünü yazdırmaya veya incelemeye uygun biçimde sunma.

### 5. Compatibility – Uyumluluk Kontrolü
- CPU ve Motherboard soket uyumluluğunu kontrol etme.
- Uyumsuz işlemci-anakart eşleşmelerini backend tarafında engelleme.
- Kontrol sonucunu kullanıcıya anlaşılır biçimde bildirme.

> Uyumluluk kontrolü mevcut proje kapsamındaki CPU–Motherboard soket kontrolünü ifade eder. Her donanım standardının otomatik olarak doğrulandığı iddia edilmez.

### 6. AI Advisor – Yapay Zekâ Danışmanı
- Kullanıcıyla sohbet biçiminde iletişim kurma.
- Türkçe ve İngilizce mesajları destekleme.
- Gaming, Programming, Office ve benzeri kullanım amaçlarına göre donanım önerileri alma.
- Veritabanındaki gerçek ürün kayıtlarını öneriler için temel alma.
- Ürün kimliği, kategori, fiyat ve uyumluluk bilgilerini backend tarafında doğrulama.
- İsteğe bağlı bütçeye göre öneri oluşturma.
- Tek bir öneriyi veya doğrulanmış öneri listesini My Builds bölümüne ekleme.
- OpenRouter ve Google Gemini sağlayıcılarını kullanma; birincil sağlayıcı kullanılamadığında yedek sağlayıcı akışına geçme.

AI tarafından üretilen metin tek başına ürün veya fiyat kaynağı olarak kabul edilmez. Ürün bilgileri ve nihai fiyatlar uygulamanın veritabanından doğrulanır.

## Kullanıcı Arayüzü ve DevExpress

Uygulamanın masaüstü arayüzü DevExpress WinForms bileşenleri kullanılarak tamamlanmıştır. Amaç, temel WinForms kontrollerine göre daha tutarlı, modern ve kullanımı kolay bir deneyim sunmaktır.

Arayüzde:
- Sayfalar arasında gezinmek için düzenli bir navigation/sidebar yapısı,
- Ürünleri incelemek için gelişmiş grid ve editor kontrolleri,
- Ürün ve sistem bilgilerini ayıran kart ve panel düzenleri,
- Karşılaştırma sonuçlarını anlaşılır sunan görsel bileşenler,
- AI Advisor için sohbet ve öneri kartı alanları,
- Dark/Light görünüm tercihine uygun tema düzeni
kullanılır.

DevExpress bileşenleri kullanıcı arayüzünü oluşturur. Ürün, karşılaştırma, uyumluluk, build ve AI doğrulama işlemlerinin iş mantığı Services katmanında tutulur. Böylece arayüz değişse bile backend işlevleri korunur.

## Kullanılan Teknolojiler

- **C#** – Ana programlama dili.
- **.NET 10** – Uygulama platformu.
- **Windows Forms** – Windows masaüstü uygulama altyapısı.
- **DevExpress WinForms** – Modern masaüstü arayüz bileşenleri.
- **Entity Framework Core** – ORM ve veritabanı işlemleri.
- **SQLite** – Yerel veritabanı.
- **LINQ** – Veri sorgulama ve filtreleme.
- **Google Gemini API** – AI Advisor için yapay zekâ sağlayıcısı.
- **OpenRouter API** – Alternatif AI sağlayıcısı ve yedek bağlantı.
- **Git / GitHub** – Sürüm kontrolü ve kaynak kod yönetimi.
- **Visual Studio** – Geliştirme ortamı.

## Mimari ve Proje Yapısı

Proje tek bir WinForms çözümü ve uygulama projesi içinde düzenlenmiştir. Arayüz, veri erişimi ve iş mantığı mümkün olduğunca ayrı tutulmuştur.

```text
HardwareForge/
├── Data/           # DbContext ve başlangıç verileri
├── Forms/          # Formlar ve kullanıcı arayüzü
├── Helpers/        # Yardımcı sınıflar
├── Interfaces/     # Servis arayüzleri
├── Migrations/     # EF Core migration dosyaları
├── Models/         # Ürün, build ve diğer veri modelleri
├── Services/       # İş mantığı, AI ve backend servisleri
├── Program.cs      # Uygulama başlangıç noktası
└── HardwareForge.csproj
```

Önemli servisler:
- `ProductService`: Ürünleri listeleme, arama, kategoriye göre filtreleme ve ürün işlemleri.
- `ComparisonService`: Ürün ve performans karşılaştırmaları.
- `BuildService`: Build oluşturma ve bileşenleri yönetme.
- `BuildReportService`: Build raporu ve maliyet hesaplama.
- `CompatibilityService`: Desteklenen uyumluluk kurallarını kontrol etme.
- `AIAdvisorService`: Kullanıcı isteğini, ürün bağlamını ve öneri doğrulamasını yönetme.
- `GeminiService` ve `OpenRouterService`: Harici AI sağlayıcılarıyla iletişim.

## Veritabanı

Uygulama SQLite kullanır. Entity Framework Core, C# modelleri ile veritabanı arasındaki işlemleri yürütür. Veritabanında ürünler ve ürün kategorilerine ait özellikler ile kullanıcının kaydettiği build ve build bileşenleri saklanır.

Başlangıç verileri DataSeeder aracılığıyla eklenir. Projenin mevcut başlangıç kataloğunda 46 örnek ürün kaydı bulunmaktadır. Seeder, mevcut kayıtları gereksiz yere silip yeniden oluşturmak yerine eksik ürünleri ekleyecek şekilde kullanılır.

## Kurulum ve Çalıştırma

### Gereksinimler
- Windows 10 veya Windows 11.
- .NET 10 SDK.
- Visual Studio 2026 veya .NET 10 destekleyen Visual Studio sürümü.
- Projede kullanılan DevExpress WinForms sürümü için geçerli erişim/lisans.
- NuGet paketlerine erişim.
- AI Advisor kullanılacaksa internet bağlantısı ve en az bir sağlayıcı API anahtarı.

### Depoyu klonlama

```bash
git clone https://github.com/azekra/Hardware-Forge.git
cd Hardware-Forge
```

Visual Studio ile `HardwareForge.slnx` dosyasını açın. NuGet Restore işleminin tamamlanmasını bekleyin. DevExpress paketleri özel NuGet kaynağı veya kimlik doğrulaması gerektiriyorsa DevExpress hesabınızın paket kaynağı ayarlarını yapın.

Komut satırından:

```bash
dotnet restore HardwareForge.slnx
dotnet build HardwareForge.slnx
```

### Uygulamayı çalıştırma

Visual Studio'da `HardwareForge` projesini başlangıç projesi seçin ve `F5` tuşuna basın.

Komut satırından:

```bash
dotnet run --project HardwareForge
```

Uygulama başlangıcında veritabanı migration ve başlangıç verileri kontrol edilir.

## AI Advisor API Ayarları

AI sağlayıcı anahtarları kaynak koduna yazılmaz. Windows Environment Variables üzerinden tanımlanır.

Kullanılan değişken adları:
- `OPENROUTER_API_KEY`
- `GEMINI_API_KEY`

PowerShell örneği:

```powershell
[Environment]::SetEnvironmentVariable("OPENROUTER_API_KEY", "YOUR_OPENROUTER_KEY", "User")
[Environment]::SetEnvironmentVariable("GEMINI_API_KEY", "YOUR_GEMINI_KEY", "User")
```

Gerçek anahtarları örnek metin yerine kendi anahtarınızla değiştirin. Değişkenleri ekledikten sonra Visual Studio'yu kapatıp yeniden açın. En az bir sağlayıcı anahtarı yapılandırılmalıdır. Sağlayıcıların ücretsiz kullanım limitleri, model erişimi ve yanıt süreleri değişebilir.

**Güvenlik:** Gerçek API anahtarlarını GitHub'a, README dosyasına, ekran görüntülerine veya kaynak koduna eklemeyin.

## Testler

Backend işlevlerini kontrol etmek için projedeki test runner kullanılabilir:

```bash
dotnet run --project HardwareForge -- --test-backend
```

Test runner, mevcut backend testlerini PASS, FAIL ve SKIP olarak raporlar. AI servislerinin canlı bağlantı testi için geçerli API anahtarı ve internet bağlantısı gerekir. Test sayıları çalıştırılan kod sürümüne ve test ortamına göre değişebilir.

## Ekran Görüntüleri

Gerçek uygulama ekran görüntülerini depodaki `screenshots/` klasörüne ekleyin. Önerilen dosyalar:

- `screenshots/home.png`
- `screenshots/compare.png`
- `screenshots/my-builds.png`
- `screenshots/ai-advisor.png`

Markdown görüntü örneği:

```markdown
![Home](screenshots/home.png)
![Compare](screenshots/compare.png)
![My Builds](screenshots/my-builds.png)
![AI Advisor](screenshots/ai-advisor.png)
```

## Geliştirici

- **Ad Soyad:** [Adınızı yazın]
- **Üniversite:** Fırat Üniversitesi
- **Bölüm:** Yazılım Mühendisliği
- **Ders:** [Ders adını yazın]
- **Proje:** Hardware Forge
- **GitHub:** https://github.com/azekra/Hardware-Forge

## Lisans ve Kullanım

Bu proje eğitim amacıyla hazırlanmıştır. Depoda ayrıca bir açık kaynak lisansı bulunmuyorsa, kaynak kodunun yeniden dağıtımı ve ticari kullanımı için depo sahibinden izin alınmalıdır.
