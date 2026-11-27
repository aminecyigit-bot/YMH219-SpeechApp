using System;

namespace YMH219_SpeechApp.Models
{
    public enum SpeechDirection
    {
        TextToSpeech,
        SpeechToText
    }

    public class SpeechRecord
    {
        public SpeechDirection Direction { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;

        public string FormatForList()
        {
            string label = Direction == SpeechDirection.TextToSpeech ? "TTS (Okuma)" : "STT (Dinleme)";
            return $"[{Timestamp:HH:mm:ss}] [{label}] {Text}";
        }
    }
}