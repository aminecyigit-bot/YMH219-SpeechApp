using System;
using System.Collections.Generic;
using System.Linq;
using System.Speech.Synthesis;

namespace YMH219_SpeechApp.Services
{
    public class TextToSpeechService : IDisposable
    {
        private readonly SpeechSynthesizer _synthesizer;

        public event Action<string>? OnStatusChanged;
        public event Action? OnSpeakCompleted;

        public SynthesizerState State => _synthesizer.State;

        public TextToSpeechService()
        {
            _synthesizer = new SpeechSynthesizer();
            _synthesizer.SetOutputToDefaultAudioDevice();

            _synthesizer.SpeakStarted += (s, e) =>
                OnStatusChanged?.Invoke("Metin sesli okunuyor...");

            _synthesizer.SpeakCompleted += (s, e) =>
            {
                OnStatusChanged?.Invoke(e.Cancelled ? "Okuma durduruldu." : "Okuma tamamlandı.");
                OnSpeakCompleted?.Invoke();
            };
        }

        public List<string> GetInstalledVoices()
        {
            return _synthesizer.GetInstalledVoices()
                .Where(v => v.Enabled)
                .Select(v => v.VoiceInfo.Name)
                .ToList();
        }

        public void SetVoice(string voiceName)
        {
            if (!string.IsNullOrWhiteSpace(voiceName))
            {
                _synthesizer.SelectVoice(voiceName);
            }
        }

        // Hız aralığı: -10 (en yavaş) ile +10 (en hızlı) arası
        public void SetRate(int rate)
        {
            _synthesizer.Rate = Math.Clamp(rate, -10, 10);
        }

        public void SpeakAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Okunacak metin boş olamaz.");

            if (_synthesizer.State == SynthesizerState.Paused)
            {
                _synthesizer.Resume();
                OnStatusChanged?.Invoke("Okuma devam ediyor...");
                return;
            }

            if (_synthesizer.State == SynthesizerState.Speaking)
            {
                _synthesizer.SpeakAsyncCancelAll();
            }

            _synthesizer.SpeakAsync(text);
        }

        public void PauseOrResume()
        {
            if (_synthesizer.State == SynthesizerState.Speaking)
            {
                _synthesizer.Pause();
                OnStatusChanged?.Invoke("Okuma duraklatıldı.");
            }
            else if (_synthesizer.State == SynthesizerState.Paused)
            {
                _synthesizer.Resume();
                OnStatusChanged?.Invoke("Okuma devam ediyor...");
            }
        }

        public void Stop()
        {
            if (_synthesizer.State != SynthesizerState.Ready)
            {
                _synthesizer.SpeakAsyncCancelAll();
                OnStatusChanged?.Invoke("Okuma durduruldu.");
            }
        }
        public void SaveToWaveFile(string text, string filePath)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Kaydedilecek metin boş olamaz.");

            if (_synthesizer.State != SynthesizerState.Ready)
            {
                _synthesizer.SpeakAsyncCancelAll();
            }

            _synthesizer.SetOutputToWaveFile(filePath);
            _synthesizer.Speak(text);
            _synthesizer.SetOutputToDefaultAudioDevice();
            OnStatusChanged?.Invoke("Ses dosyası (.wav) kaydedildi.");
        }

        public void Dispose()
        {
            try
            {
                _synthesizer.SpeakAsyncCancelAll();
                _synthesizer.Dispose();
            }
            catch { }
        }
    }
}