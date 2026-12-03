# Surface Lab — YMH219 Görüntü Sınıflandırma

İki sınıflı beton yüzeyi görsel sınıflandırma uygulaması. ML.NET ile bir aktarım öğrenmesi modeli eğitir; seçilen görsel için **Çatlak** veya **Sağlam** tahmini ve sınıf skorlarını gösterir. Eğitim ve tahmin yerel bilgisayarda yapılır.

**Öğrenci:** Muhammed AHMED · **Numara:** 250541604

![Windows üzerinde çalışan Surface Lab arayüzü](docs/screenshots/01-arayuz.jpg)

![Eğitim dışı görsel için gerçek model tahmini](docs/screenshots/02-test-tahmini.png)

## Özellikler

- .NET 10 Windows Forms arayüzü; yeniden boyutlandırılabilir pencere ve görsel önizleme.
- ResNetV2-101 tabanlı ML.NET görüntü sınıflandırma ve model eğitme düğmesi.
- Çatlak/Sağlam sınıfları için olasılık skorları.
- Eğitim sırasında doğrulama kümesi kullanımı ve eğitimde bulunmayan ayrı test kümesinde doğruluk ölçümü.
- Test kümesinden örnek açma; görselin gerçek etiketi ile tahmini karşılaştırma.
- JPG, PNG ve BMP dosyalarını doğrulama; eksik/bozuk görsel ve model durumları için açıklayıcı hata mesajları.
- Eğitilen model %LOCALAPPDATA%\YMH219\ImageClassifier\model.zip konumunda tutulur; kişisel görseller ve model dosyası depoya eklenmez.

## Teknolojiler

- C# / .NET 10 Windows Forms
- ML.NET 6.0.0 ve Microsoft.ML.Vision 6.0.0
- SciSharp.TensorFlow.Redist 2.16.0 (CPU)
- ResNetV2-101 transfer learning

## Veri kümesi

Depodaki örnek veri, SDNET2018 beton çatlağı veri kümesinin 400 görsellik alt kümesidir: sınıf başına 160 eğitim ve 40 test örneği. Test klasörü eğitim sırasında kullanılmaz. Eğitim kümesinin yüzde 20'si de doğrulama amacıyla ayrılır. Kaynak bilgisi ve lisans Data/README.md ile THIRD-PARTY-NOTICES.md dosyalarındadır. Bu küçük örnek yalnızca eğitim amaçlıdır; gerçek yapı güvenliği değerlendirmesi için kullanılmamalıdır.

## Gereksinimler

- Windows 10/11
- .NET 10 SDK veya .NET 10 Desktop Runtime
- İlk model eğitimi sırasında önceden eğitilmiş ResNet ağının indirilebilmesi için internet bağlantısı
- CPU'da eğitim mümkündür; ilk eğitim bilgisayar hızına göre birkaç dakika sürebilir

## Klonlama ve çalıştırma

PowerShell veya Windows Terminal'de:

~~~powershell
git clone https://github.com/MuhammedAHMED7/YMH219-ImageClassifier.git
cd YMH219-ImageClassifier
dotnet restore .\YMH219.ImageClassifier\YMH219.ImageClassifier.csproj
dotnet run --project .\YMH219.ImageClassifier\YMH219.ImageClassifier.csproj
~~~

İlk açılışta uygulama eğitim dışı test kümesinden bir örnek gösterir. **Modeli eğit** düğmesine basın. Eğitim bittikten sonra **Görseli sınıflandır** ile tahmin alın; **Test örneği aç** düğmesi eğitimde kullanılmamış başka bir görsel seçer. Kendi görselinizi **Görsel seç** ile açabilirsiniz.

Visual Studio kullanıyorsanız YMH219-ImageClassifier.slnx dosyasını açıp YMH219.ImageClassifier projesini başlatın.

## Derleme

~~~powershell
dotnet build .\YMH219.ImageClassifier\YMH219.ImageClassifier.csproj -c Release
~~~

GitHub Actions her main gönderiminde ve pull request'te Windows üzerinde Release derlemesi yapar.

## Test notları

- Windows Release derlemesi 0 uyarı ve 0 hatayla tamamlandı. GitHub Actions, son gönderilen commit'i Windows üzerinde derler.
- Uygulama açılışı, 320 eğitim ve 80 bağımsız test görselinin sayımı, test örneği önizlemesi ve model eğitimi doğrulandı.
- 80 görsellik bağımsız test kümesinde doğruluk %63,8, makro doğruluk %63,8 ve kayıp 1,045 olarak ölçüldü.
- Eğitimde kullanılmamış `7001-159.jpg` ile `7001-145.jpg` örnekleri ayrı ayrı sınıflandırıldı. İkisinin gerçek etiketi Sağlamdı ve ikisi de doğru tahmin edildi. `7001-145.jpg` için en yüksek skor %94,6 oldu.
- İlk eğitimde gereken yaklaşık 179 MB ResNet ağı indirildi. Ağırlık dosyası ve eğitilmiş model yerel cihazda kalır; depoya eklenmez.

## Sınırlamalar

- Eğitim örneği küçüktür; yeni beton türleri ve görüntü koşulları için daha fazla etiketli veri gerekir.
- Gösterilen skorlar bu örnek veri kümesine ait model güven puanlarıdır; profesyonel mühendislik kararı değildir.
- Uygulama Windows içindir; Linux/macOS için WinForms kullanıcı arayüzü hedeflenmemiştir.

