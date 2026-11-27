using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using YMH219_SpeechApp.Models;
using YMH219_SpeechApp.Services;

namespace YMH219_SpeechApp
{
    public partial class Form1 : Form
    {
        private readonly TextToSpeechService _ttsService = new();
        private readonly SpeechToTextService _sttService = new();

        // TTS Kontrolleri
        private RichTextBox rtbTtsInput = null!;
        private ComboBox cmbVoices = null!;
        private TrackBar trkRate = null!;
        private Label lblRateValue = null!;
        private Button btnTtsStart = null!;
        private Button btnTtsPause = null!;
        private Button btnTtsStop = null!;
        private Button btnTtsClear = null!;

        // STT Kontrolleri
        private RichTextBox rtbSttOutput = null!;
        private Label lblHypothesis = null!;
        private Button btnSttStart = null!;
        private Button btnSttStop = null!;
        private Button btnSttClear = null!;
        private Button btnSaveTxt = null!;

        // Ortak Geçmiş ve Durum Kontrolleri
        private ListBox lstHistory = null!;
        private Label lblActiveProcess = null!;

        public Form1()
        {
            InitializeComponent();
            SetupCustomUI();
            LoadInstalledVoices();
            BindEvents();
        }

        private void SetupCustomUI()
        {
            this.Text = "YMH219 - Speech-to-Text & Text-to-Speech Uygulaması";
            this.Size = new Size(960, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9.5F);

            // Alt Durum Çubuğu (Aktif İşlem Göstergesi)
            Panel statusPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(240, 244, 248),
                Padding = new Padding(12, 8, 12, 8)
            };

            lblActiveProcess = new Label
            {
                Text = "Aktif İşlem: Hazır (Beklemede)",
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 64, 175),
                Location = new Point(12, 8)
            };
            statusPanel.Controls.Add(lblActiveProcess);

            // Alt Geçmiş Paneli (Zaman Damgalı Kayıtlar)
            GroupBox grpHistory = new GroupBox
            {
                Text = "Zaman Damgalı İşlem Geçmişi",
                Dock = DockStyle.Bottom,
                Height = 165,
                Padding = new Padding(10)
            };

            lstHistory = new ListBox
            {
                Dock = DockStyle.Fill,
                HorizontalScrollbar = true
            };
            grpHistory.Controls.Add(lstHistory);

            // Orta Ana Alan (Sol: TTS, Sağ: STT)
            TableLayoutPanel mainGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10)
            };
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            // --- SOL PANEL: TEXT-TO-SPEECH ---
            GroupBox grpTts = new GroupBox
            {
                Text = "Metinden Sese (Text-to-Speech)",
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            Label lblVoice = new Label { Text = "Ses Seçimi:", AutoSize = true, Location = new Point(14, 28) };
            cmbVoices = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(95, 25),
                Width = 335
            };

            Label lblRate = new Label { Text = "Okuma Hızı:", AutoSize = true, Location = new Point(14, 62) };
            trkRate = new TrackBar
            {
                Minimum = -10,
                Maximum = 10,
                Value = 0,
                TickFrequency = 2,
                Location = new Point(95, 56),
                Width = 280
            };
            lblRateValue = new Label { Text = "0", AutoSize = true, Location = new Point(385, 62), Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };

            rtbTtsInput = new RichTextBox
            {
                Location = new Point(14, 98),
                Size = new Size(416, 220),
                Text = "Merhaba! Nesne Tabanlı Programlama dersi konuşma sentezi testi başarıyla çalışıyor."
            };

            btnTtsStart = new Button
            {
                Text = "Başlat",
                Location = new Point(14, 330),
                Size = new Size(95, 34),
                BackColor = Color.FromArgb(40, 167, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            btnTtsPause = new Button
            {
                Text = "Duraklat",
                Location = new Point(117, 330),
                Size = new Size(105, 34),
                BackColor = Color.FromArgb(255, 193, 7),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat
            };

            btnTtsStop = new Button
            {
                Text = "Durdur",
                Location = new Point(230, 330),
                Size = new Size(95, 34),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            btnTtsClear = new Button
            {
                Text = "Temizle",
                Location = new Point(333, 330),
                Size = new Size(97, 34)
            };

            grpTts.Controls.AddRange(new Control[]
            {
                lblVoice, cmbVoices, lblRate, trkRate, lblRateValue,
                rtbTtsInput, btnTtsStart, btnTtsPause, btnTtsStop, btnTtsClear
            });

            // --- SAĞ PANEL: SPEECH-TO-TEXT ---
            GroupBox grpStt = new GroupBox
            {
                Text = "Sesten Metne (Speech-to-Text)",
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            lblHypothesis = new Label
            {
                Text = "Canlı Algılama: -",
                AutoSize = false,
                Size = new Size(416, 24),
                Location = new Point(14, 28),
                ForeColor = Color.DimGray
            };

            rtbSttOutput = new RichTextBox
            {
                Location = new Point(14, 58),
                Size = new Size(416, 260),
                ReadOnly = false
            };

            btnSttStart = new Button
            {
                Text = "Dinlemeyi Başlat",
                Location = new Point(14, 330),
                Size = new Size(125, 34),
                BackColor = Color.FromArgb(0, 123, 255),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            btnSttStop = new Button
            {
                Text = "Durdur",
                Location = new Point(146, 330),
                Size = new Size(85, 34),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Enabled = false
            };

            btnSttClear = new Button
            {
                Text = "Temizle",
                Location = new Point(238, 330),
                Size = new Size(85, 34)
            };

            btnSaveTxt = new Button
            {
                Text = ".txt Kaydet",
                Location = new Point(330, 330),
                Size = new Size(100, 34)
            };

            grpStt.Controls.AddRange(new Control[]
            {
                lblHypothesis, rtbSttOutput, btnSttStart, btnSttStop, btnSttClear, btnSaveTxt
            });

            mainGrid.Controls.Add(grpTts, 0, 0);
            mainGrid.Controls.Add(grpStt, 1, 0);

            this.Controls.Add(mainGrid);
            this.Controls.Add(grpHistory);
            this.Controls.Add(statusPanel);
        }

        private void LoadInstalledVoices()
        {
            try
            {
                var voices = _ttsService.GetInstalledVoices();
                if (voices.Count > 0)
                {
                    cmbVoices.Items.AddRange(voices.ToArray());
                    cmbVoices.SelectedIndex = 0;
                }
                else
                {
                    cmbVoices.Items.Add("Varsayılan Sistem Sesi");
                    cmbVoices.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Yüklü sesler alınırken hata oluştu:\n{ex.Message}", "Ses Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BindEvents()
        {
            // TTS Olayları
            cmbVoices.SelectedIndexChanged += (s, e) =>
            {
                if (cmbVoices.SelectedItem is string voiceName && voiceName != "Varsayılan Sistem Sesi")
                {
                    try { _ttsService.SetVoice(voiceName); } catch { }
                }
            };

            trkRate.Scroll += (s, e) =>
            {
                lblRateValue.Text = trkRate.Value.ToString();
                _ttsService.SetRate(trkRate.Value);
            };

            btnTtsStart.Click += (s, e) =>
            {
                try
                {
                    string text = rtbTtsInput.Text.Trim();
                    _ttsService.SpeakAsync(text);
                    btnTtsPause.Text = "Duraklat";
                    AddHistoryRecord(SpeechDirection.TextToSpeech, text);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Seslendirme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            btnTtsPause.Click += (s, e) =>
            {
                _ttsService.PauseOrResume();
                btnTtsPause.Text = _ttsService.State == System.Speech.Synthesis.SynthesizerState.Paused
                    ? "Devam Et"
                    : "Duraklat";
            };

            btnTtsStop.Click += (s, e) =>
            {
                _ttsService.Stop();
                btnTtsPause.Text = "Duraklat";
            };

            btnTtsClear.Click += (s, e) =>
            {
                _ttsService.Stop();
                rtbTtsInput.Clear();
                btnTtsPause.Text = "Duraklat";
                UpdateActiveStatus("TTS metin alanı temizlendi.");
            };

            _ttsService.OnStatusChanged += status => UpdateActiveStatus($"[TTS] {status}");
            _ttsService.OnSpeakCompleted += () =>
            {
                if (InvokeRequired) Invoke(new Action(() => btnTtsPause.Text = "Duraklat"));
                else btnTtsPause.Text = "Duraklat";
            };

            // STT Olayları
            btnSttStart.Click += (s, e) =>
            {
                _sttService.StartListening();
                if (_sttService.IsListening)
                {
                    btnSttStart.Enabled = false;
                    btnSttStop.Enabled = true;
                }
            };

            btnSttStop.Click += (s, e) =>
            {
                _sttService.StopListening();
                btnSttStart.Enabled = true;
                btnSttStop.Enabled = false;
                lblHypothesis.Text = "Canlı Algılama: -";
            };

            btnSttClear.Click += (s, e) =>
            {
                rtbSttOutput.Clear();
                lblHypothesis.Text = "Canlı Algılama: -";
                UpdateActiveStatus("STT metin alanı temizlendi.");
            };

            btnSaveTxt.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(rtbSttOutput.Text))
                {
                    MessageBox.Show("Kaydedilecek dönüştürülmüş metin bulunmuyor.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using SaveFileDialog sfd = new SaveFileDialog
                {
                    Filter = "Metin Dosyası (*.txt)|*.txt",
                    FileName = $"KonusmaMetni_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
                };

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, rtbSttOutput.Text);
                    UpdateActiveStatus("Dönüştürülen metin .txt olarak kaydedildi.");
                    MessageBox.Show("Metin dosyası başarıyla kaydedildi.", "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            _sttService.OnSpeechHypothesized += partialText =>
            {
                if (InvokeRequired)
                    Invoke(new Action(() => lblHypothesis.Text = $"Canlı Algılama: {partialText}..."));
                else
                    lblHypothesis.Text = $"Canlı Algılama: {partialText}...";
            };

            _sttService.OnSpeechRecognized += recognizedText =>
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => HandleRecognizedSpeech(recognizedText)));
                }
                else
                {
                    HandleRecognizedSpeech(recognizedText);
                }
            };

            _sttService.OnStatusChanged += status => UpdateActiveStatus($"[STT] {status}");

            _sttService.OnError += errorMsg =>
            {
                if (InvokeRequired)
                {
                    Invoke(new Action(() => HandleSttError(errorMsg)));
                }
                else
                {
                    HandleSttError(errorMsg);
                }
            };

            this.FormClosing += (s, e) =>
            {
                _ttsService.Dispose();
                _sttService.Dispose();
            };
        }

        private void HandleRecognizedSpeech(string text)
        {
            lblHypothesis.Text = "Canlı Algılama: -";
            rtbSttOutput.AppendText(text + Environment.NewLine);
            AddHistoryRecord(SpeechDirection.SpeechToText, text);
        }

        private void HandleSttError(string errorMsg)
        {
            btnSttStart.Enabled = true;
            btnSttStop.Enabled = false;
            UpdateActiveStatus($"[HATA] {errorMsg}");
            MessageBox.Show(errorMsg, "Konuşma Tanıma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void AddHistoryRecord(SpeechDirection direction, string text)
        {
            var record = new SpeechRecord
            {
                Direction = direction,
                Text = text,
                Timestamp = DateTime.Now
            };
            lstHistory.Items.Add(record.FormatForList());
            lstHistory.TopIndex = lstHistory.Items.Count - 1;
        }

        private void UpdateActiveStatus(string statusText)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => lblActiveProcess.Text = $"Aktif İşlem: {statusText}"));
            }
            else
            {
                lblActiveProcess.Text = $"Aktif İşlem: {statusText}";
            }
        }
    }
}