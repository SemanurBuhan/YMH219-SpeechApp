# Ses ve Metin Dönüştürücü 🎤🔊

Nesne Tabanlı Programlama dersi için yaptığım, ses ile metin arasında **iki yönlü dönüşüm** yapan bir Windows Forms uygulaması.

- **Text-to-Speech:** Yazılan metni sesli okuyor. Okunan kelime sarı renkle işaretleniyor.
- **Speech-to-Text:** Mikrofondan söylenenleri Türkçe olarak yazıya çeviriyor. İnternet gerektirmiyor, bilgisayarın içinde çalışıyor.

## Ekran Görüntüleri

**Konuşmayı yazıya çevirme:** Mikrofondan söylenen cümleler sağ tarafa yazıldı ve zamanıyla listelendi, sonra "Okuma Alanına Aktar" ile sol tarafa aktarıldı.

<img src="screenshots/01-konusmayi-yaziya-cevirme.png" width="700">

**Metni sesli okuma:** Okunan kelime sarı ile işaretleniyor, alttaki çubuk aktif işlemi gösteriyor.

<img src="screenshots/02-metni-sesli-okuma.png" width="700">

## Kullanılan Teknolojiler

- C# ve .NET 10
- Windows Forms
- Visual Studio 2026
- NuGet paketleri:
  - **System.Speech** (10.0.10): Windows'un konuşma motoru ile metni sesli okumak için
  - **NAudio** (2.2.1): mikrofondan ses almak için
  - **Vosk** (0.3.38): sesi yazıya çevirmek için (çevrimdışı konuşma tanıma)
- **Vosk Türkçe modeli:** `vosk-model-small-tr-0.3` (yaklaşık 35 MB, Apache 2.0 lisanslı)

## Nasıl Çalıştırılır?

1. Projeyi klonlayın:
   ```
   git clone https://github.com/SemanurBuhan/YMH219-SpeechApp.git
   ```
2. `SesUygulamasi.sln` dosyasını Visual Studio ile açıp **F5** ile çalıştırın. NuGet paketleri ilk derlemede otomatik iner.
3. **Metni okuma** hemen çalışır. Windows'ta Türkçe ses (Microsoft Tolga) varsa otomatik seçilir.
4. **Konuşma tanıma için model gerekli.** Model büyük olduğu için repoya koymadım:
   - https://alphacephei.com/vosk/models adresinden `vosk-model-small-tr-0.3.zip` dosyasını indirin.
   - Zip'i bir klasöre çıkarın (örneğin `C:\Users\<kullanıcı>\Downloads`).
   - Uygulamada **Model Klasörü Seç** ile o klasörü seçin. Uygulama seçilen klasörü hatırlıyor, bir sonraki açılışta model kendiliğinden yükleniyor.
5. Mikrofon için Windows Ayarlar > Gizlilik ve güvenlik > Mikrofon kısmından masaüstü uygulamalarına izin verilmiş olmalı.

## Özellikler

**Metni Sesli Okuma (Text-to-Speech)**
- **Oku**, **Duraklat / Devam Et**, **Durdur** ve **Temizle** butonları.
- Okunan kelime metin içinde **sarı renkle işaretleniyor**. Okuma sırasında metin kutusu değiştirilemiyor.
- **Ses seçimi:** Bilgisayarda yüklü sesler listeleniyor, Türkçe ses varsa o seçiliyor.
- **Hız** (-10 ile +10 arası) ve **ses seviyesi** (0-100) ayarlanabiliyor.
- **TXT dosyasından metin açma.**
- **Sesi WAV dosyası olarak kaydetme.**

**Konuşmayı Yazıya Çevirme (Speech-to-Text)**
- **Dinlemeye Başla**, **Durdur** ve **Temizle** butonları.
- **Mikrofon seçimi:** Bilgisayardaki mikrofonlar listeleniyor.
- Konuşurken **mikrofon seviye çubuğu** hareket ediyor ve o an duyulan kelimeler "Duyulan: ..." satırında anlık görünüyor.
- Cümle bitince yazı alanına ekleniyor ve aşağıdaki listeye **saatiyle** yazılıyor.
- Yazı **TXT dosyasına** kaydedilebiliyor. Dosyaya tanınan cümleler de saatleriyle yazılıyor.
- **Okuma Alanına Aktar:** Söylenenler sol tarafa aktarılıp sesli dinlenebiliyor.

**Aktif işlemin gösterilmesi**
- Pencerenin altındaki çubuk hangi işlemin yapıldığını rengiyle ve yazısıyla gösteriyor:
  - gri: hazır
  - yeşil: metin okunuyor
  - turuncu: okuma duraklatıldı
  - kırmızı: dinleniyor
  - mavi: model yükleniyor
- O an kullanılamayan butonlar pasif oluyor.

**Hata kontrolleri**
- Mikrofon yoksa, mikrofon izni verilmemişse ya da başka program kullanıyorsa anlaşılır bir hata mesajı çıkıyor.
- Konuşma modeli seçilmemişse ne yapılacağını anlatan bir uyarı çıkıyor ve indirme sayfasını açmayı öneriyor.
- Yanlış bir klasör model olarak seçilirse uyarı veriliyor.
- Bilgisayarda okuma sesi yoksa ya da konuşma servisi açılamazsa uyarı veriliyor.
- Dinleme sırasında mikrofon çıkarılırsa uygulama kapanmıyor, kullanıcıya bildiriliyor.

## Kodun Yapısı

- **Servisler/MetinOkuyucu:** SpeechSynthesizer ile okuma, duraklatma, devam ettirme, durdurma ve WAV kaydetme. Okunan kelimenin yerini ve okumanın durumunu forma olaylarla (event) bildiriyor.
- **Servisler/KonusmaTanima:** NAudio ile mikrofondan saniyede 16.000 örnekle ses alıp Vosk'a veriyor. Anlık sonucu, tamamlanan cümleyi ve ses seviyesini olaylarla bildiriyor. Mikrofon sesi ayrı bir iş parçacığında geldiği için sonuçları pencereye güvenli şekilde aktarıyor.
- **Modeller/OkumaDurumu:** Hazır, Okunuyor, Duraklatıldı durumları.
- **Modeller/TanimaKaydi:** Tanınan cümle ve zamanı.
- **Yardimcilar/VoskSonucu:** Vosk'un JSON olarak verdiği sonuçtan metni alıyor.
- **Yardimcilar/AyarDeposu:** Seçilen model klasörünü hatırlıyor.
- **AnaForm:** Arayüz ve butonların yaptığı işler.

Derste gördüğümüz sınıflar, kapsülleme, enum, olaylar (event), `IDisposable` ile kaynakları serbest bırakma, async/await ve hata yakalama (try-catch) konularını bu projede kullandım.

## Bilinen Sınırlamalar

- Türkçe model küçük bir model olduğu için bazı kelimeleri yanlış yazabiliyor. Gürültülü ortamda başarı düşüyor.
- Vosk noktalama işareti koymuyor. Cümle başını büyük harf yapıp sonuna nokta koymayı ben ekledim.
- Model dosyası repoda yok, ayrıca indirilmesi gerekiyor.
- Okuma sesleri Windows'ta yüklü seslere bağlı. Türkçe ses yüklü değilse Windows Ayarlar > Zaman ve dil > Konuşma bölümünden eklenmesi gerekiyor.
- Sadece Windows'ta ve 64 bit sistemde çalışıyor. Model klasörünün yolunda Türkçe karakter olmaması daha güvenli.

## Hazırlayan

- **Ad Soyad:** Semanur Buhan
- **Öğrenci No:** 250541007
- **Ders:** YMH219 Nesne Tabanlı Programlama
