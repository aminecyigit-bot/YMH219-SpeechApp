# YMH219-SpeechApp — Speech-to-Text ve Text-to-Speech Uygulaması

**Ders:** Nesne Tabanlı Programlama (YMH 219)  
**Öğrenci Numarası:** 250541048  
**GitHub:** [aminecyigit-bot](https://github.com/aminecyigit-bot)

---

## 1. Projenin Amacı
Bu proje, metin ve ses arasında çift yönlü dönüşüm yapabilen nesne tabanlı bir Windows Forms masaüstü uygulamasıdır. Kullanıcı yazdığı metni seçtiği sistem sesi ve okuma hızıyla sesli olarak dinleyebilir, mikrofon üzerinden yaptığı Türkçe konuşmaları gerçek zamanlı olarak metne dönüştürebilir, kontrollü düzenleme moduyla metni güncelleyebilir ve `.txt` dosyası olarak dışa aktarabilir.

---

## 2. Kullanılan Teknolojiler ve Ders Kavramları
* **Dil ve Çatı:** C# / .NET Windows Forms (WinForms, x64)
* **Text-to-Speech (TTS):** `System.Speech.Synthesis` (`SpeechSynthesizer`)
* **Speech-to-Text (STT):** Offline Türkçe konuşma tanıma için `Vosk` (`vosk-model-small-tr-0.3`) ve mikrofon ses yakalama için `NAudio` (`WaveInEvent`)
* **Özel Arayüz Çizimi (GDI+):** `OwnerDrawFixed` `ListBox` ve `GraphicsPath` ile köşeleri yuvarlatılmış saat/işlem türü rozetleri ve dinamik durum butonları
* **Kaynak Yönetimi ve Hata Kontrolü:** `IDisposable` arayüzü ile ses/mikrofon kaynaklarının güvenli serbest bırakılması ve cihaz/model eksikliğinde kullanıcı dostu hata bildirimleri
* **Nesne Tabanlı Tasarım (OOP):**
  * `SpeechRecord`: İşlem yönünü (`TextToSpeech` / `SpeechToText`), metni ve zaman damgasını kapsülleyen kayıt modeli.
  * `TextToSpeechService`: Ses seçimi, hız ayarı (`Rate`), başlatma, duraklatma/devam ettirme ve durdurma işlemlerini yöneten servis sınıfı.
  * `SpeechToTextService`: Mikrofon akışını işleyen, canlı tahmin (`PartialResult`) ve kesinleşen metin (`Result`) olaylarını arayüze aktaran servis sınıfı.

---

## 3. Uygulama Özellikleri
* Yüklü sistem sesleri arasından seçim yapma ve `-10` ile `+10` arasında konuşma hızı ayarlama
* Aktif işlem durumuna göre dinamik olarak saydamlaşan durum butonları ve canlı işlem bildirim şeritleri
* Türkçe konuşmayı gerçek zamanlı canlı önizleme ile metne dökme
* Kazara değişiklikleri önlemek için varsayılan olarak kilitli gelen ve **Düzenle / Kilitle** butonuyla açılan kontrollü metin alanı
* Dönüştürülen metni `.txt` dosyası olarak kaydetme
* Tüm TTS ve STT işlemlerini köşeleri yuvarlatılmış saat ve işlem türü rozetleriyle geçmiş listesinde takip etme (çift tıklama ile tam metin önizleme)

---

## 4. Kurulum ve Çalıştırma Adımları
1. Depoyu bilgisayarınıza klonlayın:
   ```bash
   git clone [https://github.com/aminecyigit-bot/YMH219-SpeechApp.git](https://github.com/aminecyigit-bot/YMH219-SpeechApp.git)