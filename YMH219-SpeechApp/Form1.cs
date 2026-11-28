using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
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
        private Label lblTtsLiveBanner = null!;
        private Button btnTtsStart = null!;
        private Button btnTtsPause = null!;
        private Button btnTtsStop = null!;
        private Button btnTtsClear = null!;

        // STT Kontrolleri
        private RichTextBox rtbSttOutput = null!;
        private Label lblSttLiveBanner = null!;
        private Label lblHypothesis = null!;
        private Button btnSttStart = null!;
        private Button btnSttStop = null!;
        private Button btnSttEdit = null!;
        private Button btnSttClear = null!;
        private Button btnSaveTxt = null!;

        // Ortak Geçmiş ve Durum Kontrolleri
        private ListBox lstHistory = null!;
        private Label lblActiveProcess = null!;

        // Renk Paleti (Canlı ve Saydam/Pasif Tonlar)
        private readonly Color _clrGreenActive = Color.FromArgb(34, 150, 80);
        private readonly Color _clrGreenFaded = Color.FromArgb(185, 228, 202);

        private readonly Color _clrAmberActive = Color.FromArgb(235, 175, 25);
        private readonly Color _clrAmberFaded = Color.FromArgb(248, 232, 185);

        private readonly Color _clrRedActive = Color.FromArgb(215, 58, 73);
        private readonly Color _clrRedFaded = Color.FromArgb(244, 194, 199);

        private readonly Color _clrBlueActive = Color.FromArgb(25, 113, 225);
        private readonly Color _clrBlueFaded = Color.FromArgb(186, 214, 248);

        private readonly Color _clrPurpleActive = Color.FromArgb(109, 40, 217);
        private readonly Color _clrPurpleFaded = Color.FromArgb(221, 214, 254);

        private readonly Color _clrNeutralActive = Color.FromArgb(233, 238, 244);
        private readonly Color _clrNeutralFaded = Color.FromArgb(245, 247, 250);

        public Form1()
        {
            InitializeComponent();
            SetupCustomUI();
            LoadInstalledVoices();
            BindEvents();
            ResetTtsButtonStates();
            ResetSttButtonStates();
        }

        private void SetupCustomUI()
        {
            this.Text = "YMH219 - Speech-to-Text & Text-to-Speech Stüdyosu";
            this.Size = new Size(1020, 700);
            this.MinimumSize = new Size(940, 640);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(244, 246, 250);
            this.Font = new Font("Segoe UI", 9.5F);

            // Alt Durum Çubuğu
            Panel statusPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 38,
                BackColor = Color.FromArgb(232, 237, 245),
                Padding = new Padding(14, 9, 14, 9)
            };

            lblActiveProcess = new Label
            {
                Text = "● Aktif İşlem: Hazır (Beklemede)",
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 64, 175),
                Location = new Point(14, 9)
            };
            statusPanel.Controls.Add(lblActiveProcess);

            // Alt Geçmiş Paneli (Köşeleri Yuvarlatılmış Rozetli ListBox)
            Panel historyContainer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 195,
                Padding = new Padding(14, 4, 14, 10),
                BackColor = Color.FromArgb(244, 246, 250)
            };

            GroupBox grpHistory = new GroupBox
            {
                Text = "  Zaman Damgalı İşlem Geçmişi  ",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85),
                BackColor = Color.White,
                Padding = new Padding(10)
            };

            lstHistory = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 34,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
            };
            lstHistory.DrawItem += LstHistory_DrawItem;
            grpHistory.Controls.Add(lstHistory);
            historyContainer.Controls.Add(grpHistory);

            // Orta Ana Alan (Sol: TTS, Sağ: STT)
            TableLayoutPanel mainGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(12, 10, 12, 4),
                BackColor = Color.FromArgb(244, 246, 250)
            };
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            // --- SOL PANEL: TEXT-TO-SPEECH ---
            GroupBox grpTts = new GroupBox
            {
                Text = "  Metinden Sese (Text-to-Speech)  ",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                BackColor = Color.White,
                Padding = new Padding(12)
            };

            Font regularFont = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            Label lblVoice = new Label { Text = "Ses Seçimi:", AutoSize = true, Location = new Point(16, 32), Font = regularFont };
            cmbVoices = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(100, 29),
                Width = 355,
                Font = regularFont
            };

            Label lblRate = new Label { Text = "Okuma Hızı:", AutoSize = true, Location = new Point(16, 68), Font = regularFont };
            trkRate = new TrackBar
            {
                Minimum = -10,
                Maximum = 10,
                Value = 0,
                TickFrequency = 2,
                Location = new Point(100, 62),
                Width = 300
            };
            lblRateValue = new Label
            {
                Text = "0",
                AutoSize = true,
                Location = new Point(410, 68),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(34, 150, 80)
            };

            lblTtsLiveBanner = new Label
            {
                Text = "🔊 Okuma için hazır — Metni yazıp Başlat'a basın",
                AutoSize = false,
                Size = new Size(440, 28),
                Location = new Point(16, 104),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            rtbTtsInput = new RichTextBox
            {
                Location = new Point(16, 140),
                Size = new Size(440, 200),
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                BorderStyle = BorderStyle.FixedSingle,
                Text = "Merhaba! Nesne Tabanlı Programlama dersi konuşma sentezi testi başarıyla çalışıyor."
            };

            btnTtsStart = CreateModernButton("▶ Başlat", new Point(16, 352), new Size(105, 36));
            btnTtsPause = CreateModernButton("⏸ Duraklat", new Point(128, 352), new Size(110, 36));
            btnTtsStop = CreateModernButton("⏹ Durdur", new Point(245, 352), new Size(102, 36));
            btnTtsClear = CreateModernButton("🧹 Temizle", new Point(354, 352), new Size(102, 36));

            grpTts.Controls.AddRange(new Control[]
            {
                lblVoice, cmbVoices, lblRate, trkRate, lblRateValue,
                lblTtsLiveBanner, rtbTtsInput, btnTtsStart, btnTtsPause, btnTtsStop, btnTtsClear
            });

            // --- SAĞ PANEL: SPEECH-TO-TEXT ---
            GroupBox grpStt = new GroupBox
            {
                Text = "  Sesten Metne (Speech-to-Text • Türkçe)  ",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                BackColor = Color.White,
                Padding = new Padding(12)
            };

            lblSttLiveBanner = new Label
            {
                Text = "🎙️ Dinleme kapalı — Başlamak için Dinlemeyi Başlat'a basın",
                AutoSize = false,
                Size = new Size(440, 28),
                Location = new Point(16, 30),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            lblHypothesis = new Label
            {
                Text = "Canlı Algılama: -",
                AutoSize = false,
                Size = new Size(440, 24),
                Location = new Point(16, 66),
                ForeColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 9F, FontStyle.Italic)
            };

            rtbSttOutput = new RichTextBox
            {
                Location = new Point(16, 96),
                Size = new Size(440, 244),
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                BorderStyle = BorderStyle.FixedSingle,
                ReadOnly = true,
                BackColor = Color.FromArgb(248, 250, 252)
            };

            btnSttStart = CreateModernButton("🎙 Başlat", new Point(16, 352), new Size(88, 36));
            btnSttStop = CreateModernButton("⏹ Durdur", new Point(109, 352), new Size(82, 36));
            btnSttEdit = CreateModernButton("✏️ Düzenle", new Point(196, 352), new Size(88, 36));
            btnSttClear = CreateModernButton("🧹 Temizle", new Point(289, 352), new Size(82, 36));
            btnSaveTxt = CreateModernButton("💾 Kaydet", new Point(376, 352), new Size(80, 36));

            grpStt.Controls.AddRange(new Control[]
            {
                lblSttLiveBanner, lblHypothesis, rtbSttOutput,
                btnSttStart, btnSttStop, btnSttEdit, btnSttClear, btnSaveTxt
            });

            mainGrid.Controls.Add(grpTts, 0, 0);
            mainGrid.Controls.Add(grpStt, 1, 0);

            this.Controls.Add(mainGrid);
            this.Controls.Add(historyContainer);
            this.Controls.Add(statusPanel);
        }

        private static Button CreateModernButton(string text, Point location, Size size)
        {
            return new Button
            {
                Text = text,
                Location = location,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 }
            };
        }

        private static void SetButtonVisualState(Button btn, bool isAvailable, Color activeBack, Color fadedBack, Color activeFore)
        {
            btn.Enabled = isAvailable;
            if (isAvailable)
            {
                btn.BackColor = activeBack;
                btn.ForeColor = activeFore;
            }
            else
            {
                btn.BackColor = fadedBack;
                btn.ForeColor = Color.FromArgb(130, 140, 155);
            }
        }

        private void SetSttEditMode(bool canEdit)
        {
            rtbSttOutput.ReadOnly = !canEdit;
            if (canEdit)
            {
                rtbSttOutput.BackColor = Color.White;
                btnSttEdit.Text = "✔ Kilitle";
                SetButtonVisualState(btnSttEdit, true, _clrAmberActive, _clrAmberFaded, Color.Black);
                rtbSttOutput.Focus();
                UpdateActiveStatus("[STT] Metin düzenleme modu açık.");
            }
            else
            {
                rtbSttOutput.BackColor = Color.FromArgb(248, 250, 252);
                btnSttEdit.Text = "✏️ Düzenle";
                SetButtonVisualState(btnSttEdit, true, _clrPurpleActive, _clrPurpleFaded, Color.White);
                UpdateActiveStatus("[STT] Metin kilitlendi (Salt okunur).");
            }
        }

        private void ResetTtsButtonStates()
        {
            SetButtonVisualState(btnTtsStart, true, _clrGreenActive, _clrGreenFaded, Color.White);
            SetButtonVisualState(btnTtsPause, false, _clrAmberActive, _clrAmberFaded, Color.Black);
            SetButtonVisualState(btnTtsStop, false, _clrRedActive, _clrRedFaded, Color.White);
            SetButtonVisualState(btnTtsClear, true, _clrNeutralActive, _clrNeutralFaded, Color.FromArgb(51, 65, 85));

            btnTtsPause.Text = "⏸ Duraklat";
            lblTtsLiveBanner.Text = "🔊 Okuma için hazır — Metni yazıp Başlat'a basın";
            lblTtsLiveBanner.BackColor = Color.FromArgb(241, 245, 249);
            lblTtsLiveBanner.ForeColor = Color.FromArgb(71, 85, 105);
        }

        private void ResetSttButtonStates()
        {
            SetButtonVisualState(btnSttStart, true, _clrBlueActive, _clrBlueFaded, Color.White);
            SetButtonVisualState(btnSttStop, false, _clrRedActive, _clrRedFaded, Color.White);
            SetButtonVisualState(btnSttClear, true, _clrNeutralActive, _clrNeutralFaded, Color.FromArgb(51, 65, 85));
            SetButtonVisualState(btnSaveTxt, true, _clrNeutralActive, _clrNeutralFaded, Color.FromArgb(51, 65, 85));

            SetSttEditMode(false);

            lblSttLiveBanner.Text = "🎙️ Dinleme kapalı — Başlamak için Başlat'a basın";
            lblSttLiveBanner.BackColor = Color.FromArgb(241, 245, 249);
            lblSttLiveBanner.ForeColor = Color.FromArgb(71, 85, 105);
            lblHypothesis.Text = "Canlı Algılama: -";
        }

        private void LstHistory_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstHistory.Items.Count) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Varsayılan koyu mavi seçim yerine yumuşak vurgu arka planı çiz
            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush bgBrush = new SolidBrush(isSelected ? Color.FromArgb(241, 245, 249) : Color.White))
            {
                g.FillRectangle(bgBrush, e.Bounds);
            }

            if (lstHistory.Items[e.Index] is SpeechRecord record)
            {
                int x = e.Bounds.Left + 6;
                int y = e.Bounds.Top + 5;
                int badgeHeight = e.Bounds.Height - 10;

                // 1. Saat Kutucuğu
                string timeText = record.TimeBadge;
                SizeF timeSize = g.MeasureString(timeText, e.Font!);
                Rectangle timeRect = new Rectangle(x, y, (int)timeSize.Width + 16, badgeHeight);

                using (GraphicsPath timePath = CreateRoundedRect(timeRect, 8))
                using (SolidBrush timeBrush = new SolidBrush(Color.FromArgb(226, 232, 240)))
                using (SolidBrush timeTextBrush = new SolidBrush(Color.FromArgb(51, 65, 85)))
                {
                    g.FillPath(timeBrush, timePath);
                    g.DrawString(timeText, new Font(e.Font!, FontStyle.Bold), timeTextBrush, timeRect.X + 8, timeRect.Y + 4);
                }

                x += timeRect.Width + 8;

                // 2. İşlem Türü Kutucuğu
                bool isTts = record.Direction == SpeechDirection.TextToSpeech;
                string typeText = record.DirectionBadge;
                SizeF typeSize = g.MeasureString(typeText, e.Font!);
                Rectangle typeRect = new Rectangle(x, y, (int)typeSize.Width + 18, badgeHeight);

                Color badgeBg = isTts ? Color.FromArgb(215, 243, 226) : Color.FromArgb(219, 234, 254);
                Color badgeFg = isTts ? Color.FromArgb(21, 128, 61) : Color.FromArgb(29, 78, 216);

                using (GraphicsPath typePath = CreateRoundedRect(typeRect, 8))
                using (SolidBrush typeBrush = new SolidBrush(badgeBg))
                using (SolidBrush typeTextBrush = new SolidBrush(badgeFg))
                {
                    g.FillPath(typeBrush, typePath);
                    g.DrawString(typeText, new Font(e.Font!, FontStyle.Bold), typeTextBrush, typeRect.X + 9, typeRect.Y + 4);
                }

                x += typeRect.Width + 10;

                // 3. Çok satırlı metni tek satıra normalize et ve taşmayı engelle
                string singleLineText = string.Join(" / ",
                    record.Text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                               .Select(line => line.Trim()));

                Rectangle textRect = new Rectangle(x, y + 3, e.Bounds.Right - x - 8, badgeHeight);
                TextRenderer.DrawText(g, singleLineText, e.Font, textRect, Color.FromArgb(30, 41, 59),
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
        private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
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

                    SetButtonVisualState(btnTtsStart, false, _clrGreenActive, _clrGreenFaded, Color.White);
                    SetButtonVisualState(btnTtsPause, true, _clrAmberActive, _clrAmberFaded, Color.Black);
                    SetButtonVisualState(btnTtsStop, true, _clrRedActive, _clrRedFaded, Color.White);
                    btnTtsPause.Text = "⏸ Duraklat";

                    lblTtsLiveBanner.Text = "🔊 Şu an yazı sesli okunuyor...";
                    lblTtsLiveBanner.BackColor = Color.FromArgb(220, 252, 231);
                    lblTtsLiveBanner.ForeColor = Color.FromArgb(22, 101, 52);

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
                if (_ttsService.State == SynthesizerState.Paused)
                {
                    btnTtsPause.Text = "▶ Devam Et";
                    lblTtsLiveBanner.Text = "⏸ Okuma duraklatıldı — Devam etmek için tıklayın";
                    lblTtsLiveBanner.BackColor = Color.FromArgb(254, 249, 195);
                    lblTtsLiveBanner.ForeColor = Color.FromArgb(133, 77, 14);
                }
                else
                {
                    btnTtsPause.Text = "⏸ Duraklat";
                    lblTtsLiveBanner.Text = "🔊 Şu an yazı sesli okunuyor...";
                    lblTtsLiveBanner.BackColor = Color.FromArgb(220, 252, 231);
                    lblTtsLiveBanner.ForeColor = Color.FromArgb(22, 101, 52);
                }
            };

            btnTtsStop.Click += (s, e) =>
            {
                _ttsService.Stop();
                ResetTtsButtonStates();
            };

            btnTtsClear.Click += (s, e) =>
            {
                _ttsService.Stop();
                rtbTtsInput.Clear();
                ResetTtsButtonStates();
                UpdateActiveStatus("TTS metin alanı temizlendi.");
            };

            _ttsService.OnStatusChanged += status => UpdateActiveStatus($"[TTS] {status}");
            _ttsService.OnSpeakCompleted += () =>
            {
                if (InvokeRequired) Invoke(new Action(ResetTtsButtonStates));
                else ResetTtsButtonStates();
            };

            // STT Olayları
            btnSttStart.Click += (s, e) =>
            {
                _sttService.StartListening();
                if (_sttService.IsListening)
                {
                    // Dinleme sırasında kazara düzenlemeyi engelle ve Düzenle butonunu saydamlaştır
                    SetSttEditMode(false);
                    SetButtonVisualState(btnSttEdit, false, _clrPurpleActive, _clrPurpleFaded, Color.White);
                    SetButtonVisualState(btnSttStart, false, _clrBlueActive, _clrBlueFaded, Color.White);
                    SetButtonVisualState(btnSttStop, true, _clrRedActive, _clrRedFaded, Color.White);

                    lblSttLiveBanner.Text = "🔴 Şu an ses dinleniyor, konuşabilirsiniz...";
                    lblSttLiveBanner.BackColor = Color.FromArgb(219, 234, 254);
                    lblSttLiveBanner.ForeColor = Color.FromArgb(30, 64, 175);
                }
            };

            btnSttStop.Click += (s, e) =>
            {
                _sttService.StopListening();
                ResetSttButtonStates();
            };

            btnSttEdit.Click += (s, e) =>
            {
                SetSttEditMode(rtbSttOutput.ReadOnly);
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
                    Invoke(new Action(() => HandleRecognizedSpeech(recognizedText)));
                else
                    HandleRecognizedSpeech(recognizedText);
            };

            _sttService.OnStatusChanged += status => UpdateActiveStatus($"[STT] {status}");

            _sttService.OnError += errorMsg =>
            {
                if (InvokeRequired)
                    Invoke(new Action(() => HandleSttError(errorMsg)));
                else
                    HandleSttError(errorMsg);
            };

            this.FormClosing += (s, e) =>
            {
                _ttsService.Dispose();
                _sttService.Dispose();
            };
            lstHistory.DoubleClick += (s, e) =>
            {
                if (lstHistory.SelectedItem is SpeechRecord rec)
                {
                    MessageBox.Show(rec.Text, $"{rec.DirectionBadge} • {rec.TimeBadge}", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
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
            ResetSttButtonStates();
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
            lstHistory.Items.Add(record);
            lstHistory.TopIndex = lstHistory.Items.Count - 1;
        }

        private void UpdateActiveStatus(string statusText)
        {
            if (InvokeRequired)
                Invoke(new Action(() => lblActiveProcess.Text = $"● Aktif İşlem: {statusText}"));
            else
                lblActiveProcess.Text = $"● Aktif İşlem: {statusText}";
        }
    }
}