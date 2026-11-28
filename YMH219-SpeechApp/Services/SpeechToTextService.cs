using System;
using System.IO;
using System.Text.Json;
using NAudio.Wave;
using Vosk;

namespace YMH219_SpeechApp.Services
{
    public class SpeechToTextService : IDisposable
    {
        private Model? _model;
        private VoskRecognizer? _recognizer;
        private WaveInEvent? _waveIn;

        public bool IsListening { get; private set; }
        public string ActiveCultureName { get; private set; } = "Türkçe (tr-TR - Vosk Offline)";

        public event Action<string>? OnSpeechRecognized;
        public event Action<string>? OnSpeechHypothesized;
        public event Action<string>? OnStatusChanged;
        public event Action<string>? OnError;

        public bool InitializeEngine()
        {
            try
            {
                Vosk.Vosk.SetLogLevel(-1); // Konsol log kalabalığını kapat

                string modelPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vosk-model-small-tr-0.3");
                if (!Directory.Exists(modelPath))
                {
                    OnError?.Invoke($"Türkçe konuşma modeli bulunamadı.\nLütfen 'vosk-model-small-tr-0.3' klasörünü şu dizine kopyalayın:\n{AppDomain.CurrentDomain.BaseDirectory}");
                    return false;
                }

                _model ??= new Model(modelPath);
                _recognizer?.Dispose();
                _recognizer = new VoskRecognizer(_model, 16000.0f);

                if (WaveInEvent.DeviceCount == 0)
                {
                    OnError?.Invoke("Sistemde kullanılabilir bir mikrofon cihazı bulunamadı.");
                    return false;
                }

                _waveIn?.Dispose();
                _waveIn = new WaveInEvent
                {
                    DeviceNumber = 0,
                    WaveFormat = new WaveFormat(16000, 16, 1), // 16kHz, 16-bit, Mono
                    BufferMilliseconds = 250
                };

                _waveIn.DataAvailable += OnAudioDataAvailable;
                _waveIn.RecordingStopped += (s, e) =>
                {
                    if (e.Exception != null)
                    {
                        IsListening = false;
                        OnError?.Invoke($"Mikrofon kaydı kesildi: {e.Exception.Message}");
                    }
                };

                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Türkçe konuşma tanıma altyapısı başlatılamadı: {ex.Message}");
                return false;
            }
        }

        private void OnAudioDataAvailable(object? sender, WaveInEventArgs e)
        {
            if (_recognizer == null || !IsListening) return;

            try
            {
                if (_recognizer.AcceptWaveform(e.Buffer, e.BytesRecorded))
                {
                    string resultJson = _recognizer.Result();
                    string text = ExtractJsonField(resultJson, "text");
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        OnSpeechRecognized?.Invoke(text);
                    }
                }
                else
                {
                    string partialJson = _recognizer.PartialResult();
                    string partial = ExtractJsonField(partialJson, "partial");
                    if (!string.IsNullOrWhiteSpace(partial))
                    {
                        OnSpeechHypothesized?.Invoke(partial);
                    }
                }
            }
            catch { }
        }

        private static string ExtractJsonField(string json, string fieldName)
        {
            try
            {
                using JsonDocument doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty(fieldName, out JsonElement prop))
                {
                    return prop.GetString() ?? string.Empty;
                }
            }
            catch { }
            return string.Empty;
        }

        public void StartListening()
        {
            if (IsListening) return;

            if ((_recognizer == null || _waveIn == null) && !InitializeEngine())
            {
                return;
            }

            try
            {
                _waveIn!.StartRecording();
                IsListening = true;
                OnStatusChanged?.Invoke($"Mikrofon dinleniyor... [Dil: {ActiveCultureName}]");
            }
            catch (Exception ex)
            {
                IsListening = false;
                OnError?.Invoke($"Mikrofon başlatılamadı: {ex.Message}");
            }
        }

        public void StopListening()
        {
            if (!IsListening) return;

            try
            {
                IsListening = false;
                _waveIn?.StopRecording();

                if (_recognizer != null)
                {
                    string finalText = ExtractJsonField(_recognizer.FinalResult(), "text");
                    if (!string.IsNullOrWhiteSpace(finalText))
                    {
                        OnSpeechRecognized?.Invoke(finalText);
                    }
                }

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
                IsListening = false;
                _waveIn?.StopRecording();
                _waveIn?.Dispose();
                _recognizer?.Dispose();
                _model?.Dispose();
            }
            catch { }
        }
    }
}