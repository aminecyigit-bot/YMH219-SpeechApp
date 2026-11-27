using System;
using System.Globalization;
using System.Linq;
using System.Speech.Recognition;

namespace YMH219_SpeechApp.Services
{
    public class SpeechToTextService : IDisposable
    {
        private SpeechRecognitionEngine? _recognizer;
        public bool IsListening { get; private set; }
        public string ActiveCultureName { get; private set; } = "Yok";

        public event Action<string>? OnSpeechRecognized;
        public event Action<string>? OnSpeechHypothesized;
        public event Action<string>? OnStatusChanged;
        public event Action<string>? OnError;

        public bool InitializeEngine()
        {
            try
            {
                var installedRecognizers = SpeechRecognitionEngine.InstalledRecognizers();
                if (installedRecognizers.Count == 0)
                {
                    OnError?.Invoke("Sistemde yüklü bir Windows Konuşma Tanıma (Speech Recognition) dil paketi bulunamadı.");
                    return false;
                }

                // Önce Türkçe varsa onu, yoksa sistem dilini, o da yoksa yüklü ilk tanıma motorunu seç
                RecognizerInfo? selectedInfo =
                    installedRecognizers.FirstOrDefault(r => r.Culture.Name.StartsWith("tr", StringComparison.OrdinalIgnoreCase))
                    ?? installedRecognizers.FirstOrDefault(r => r.Culture.Equals(CultureInfo.CurrentUICulture))
                    ?? installedRecognizers[0];

                _recognizer = new SpeechRecognitionEngine(selectedInfo);
                ActiveCultureName = $"{selectedInfo.Culture.DisplayName} ({selectedInfo.Culture.Name})";

                _recognizer.LoadGrammar(new DictationGrammar());
                _recognizer.SetInputToDefaultAudioDevice();

                _recognizer.SpeechRecognized += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e.Result?.Text))
                    {
                        OnSpeechRecognized?.Invoke(e.Result.Text);
                    }
                };

                _recognizer.SpeechHypothesized += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e.Result?.Text))
                    {
                        OnSpeechHypothesized?.Invoke(e.Result.Text);
                    }
                };

                _recognizer.RecognizeCompleted += (s, e) =>
                {
                    if (e.Error != null)
                    {
                        IsListening = false;
                        OnError?.Invoke($"Konuşma tanıma hatası: {e.Error.Message}");
                    }
                };

                return true;
            }
            catch (InvalidOperationException)
            {
                OnError?.Invoke("Varsayılan mikrofon cihazına erişilemedi. Lütfen mikrofon bağlantısını ve Windows gizlilik izinlerini kontrol edin.");
                return false;
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Konuşma tanıma altyapısı başlatılamadı: {ex.Message}");
                return false;
            }
        }

        public void StartListening()
        {
            if (IsListening) return;

            if (_recognizer == null && !InitializeEngine())
            {
                return;
            }

            try
            {
                _recognizer!.RecognizeAsync(RecognizeMode.Multiple);
                IsListening = true;
                OnStatusChanged?.Invoke($"Mikrofon dinleniyor... [Dil: {ActiveCultureName}]");
            }
            catch (InvalidOperationException)
            {
                IsListening = false;
                OnError?.Invoke("Mikrofon bulunamadı veya başka bir uygulama tarafından kullanılıyor.");
            }
            catch (Exception ex)
            {
                IsListening = false;
                OnError?.Invoke($"Dinleme başlatılırken hata oluştu: {ex.Message}");
            }
        }

        public void StopListening()
        {
            if (!IsListening || _recognizer == null) return;

            try
            {
                _recognizer.RecognizeAsyncCancel();
                IsListening = false;
                OnStatusChanged?.Invoke("Mikrofon dinleme durduruldu.");
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Dinleme durdurulurken hata oluştu: {ex.Message}");
            }
        }

        public void Dispose()
        {
            try
            {
                if (_recognizer != null)
                {
                    _recognizer.RecognizeAsyncCancel();
                    _recognizer.Dispose();
                }
            }
            catch { }
        }
    }
}