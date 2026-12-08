using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Text;
using YMH219.Translator.Models;
using YMH219.Translator.Services;

namespace YMH219.Translator.UI;

public sealed class MainForm : Form
{
    private static readonly Color Navy = Color.FromArgb(19, 42, 59);
    private static readonly Color Ink = Color.FromArgb(33, 53, 68);
    private static readonly Color Muted = Color.FromArgb(105, 125, 138);
    private static readonly Color Teal = Color.FromArgb(14, 153, 139);
    private static readonly Color TealBright = Color.FromArgb(28, 185, 166);
    private static readonly Color Canvas = Color.FromArgb(239, 244, 246);
    private static readonly Color Line = Color.FromArgb(218, 228, 232);
    private static readonly Color Error = Color.FromArgb(179, 67, 64);

    private readonly TranslationService _translationService = new();
    private readonly BindingList<TranslationHistoryItem> _history = [];
    private readonly ComboBox _sourceLanguage = CreateLanguageCombo();
    private readonly ComboBox _targetLanguage = CreateLanguageCombo();
    private readonly RichTextBox _sourceText = CreateEditor(readOnly: false);
    private readonly RichTextBox _translatedText = CreateEditor(readOnly: true);
    private readonly Label _byteCount = new();
    private readonly Label _statusText = new();
    private readonly Label _historyEmpty = new();
    private readonly ListBox _historyList = new();
    private readonly Button _translateButton = new();
    private readonly Button _cancelButton = new();
    private readonly Button _copyButton = new();
    private readonly Button _clearButton = new();
    private readonly Button _clearHistoryButton = new();
    private readonly Button _swapButton = new();
    private CancellationTokenSource? _activeRequest;
    private bool _closeAfterCancel;
    private bool _loadingHistory;

    public MainForm()
    {
        Text = "Lingua Desk | YMH219 Çeviri";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1360, 850);
        MinimumSize = new Size(1080, 720);
        BackColor = Canvas;
        ForeColor = Ink;
        Font = new Font("Segoe UI", 10F);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        BuildButtons();
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Canvas,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        shell.Controls.Add(BuildHeader(), 0, 0);
        shell.Controls.Add(BuildWorkspace(), 0, 1);
        shell.Controls.Add(BuildStatusBar(), 0, 2);
        Controls.Add(shell);

        _sourceLanguage.DataSource = LanguageCatalog.All.ToList();
        _targetLanguage.DataSource = LanguageCatalog.All.ToList();
        _sourceLanguage.SelectedItem = LanguageCatalog.All.Single(language => language.Code == "en");
        _targetLanguage.SelectedItem = LanguageCatalog.All.Single(language => language.Code == "tr");
        _historyList.DataSource = _history;
        _historyList.DisplayMember = nameof(TranslationHistoryItem.Preview);

        _sourceText.TextChanged += (_, _) => UpdateInputState();
        _sourceLanguage.SelectedIndexChanged += (_, _) => UpdateInputState();
        _targetLanguage.SelectedIndexChanged += (_, _) => UpdateInputState();
        _sourceText.KeyDown += SourceTextKeyDown;
        _historyList.DrawItem += DrawHistoryItem;
        _historyList.SelectedIndexChanged += HistorySelectionChanged;
        _history.ListChanged += (_, _) =>
        {
            _historyEmpty.Visible = _history.Count == 0;
            _clearHistoryButton.Enabled = _history.Count > 0;
        };
        _translateButton.Click += async (_, _) => await StartTranslationAsync();
        _cancelButton.Click += (_, _) => _activeRequest?.Cancel();
        _swapButton.Click += (_, _) => SwapLanguages();
        _copyButton.Click += (_, _) => CopyTranslation();
        _clearButton.Click += (_, _) => ClearText();
        _clearHistoryButton.Click += (_, _) => _history.Clear();
        FormClosing += HandleFormClosing;

        UpdateInputState();
        SetStatus("Hazır  ·  Çeviri için internet bağlantısı gerekir.");
    }

    private void BuildButtons()
    {
        ConfigureButton(_translateButton, "Çevir", Teal, Color.White, 150);
        ConfigureButton(_cancelButton, "İsteği durdur", Color.FromArgb(248, 250, 251), Ink, 124);
        ConfigureButton(_copyButton, "Sonucu kopyala", Color.FromArgb(238, 247, 246), Teal, 162);
        ConfigureButton(_clearButton, "Temizle", Color.FromArgb(248, 250, 251), Ink, 90);
        ConfigureButton(_clearHistoryButton, "Geçmişi sil", Color.FromArgb(248, 250, 251), Ink, 116);
        ConfigureButton(_swapButton, "⇄", Color.White, Teal, 48);
        _translateButton.Enabled = false;
        _cancelButton.Enabled = false;
        _copyButton.Enabled = false;
        _clearHistoryButton.Enabled = false;
        _swapButton.AccessibleName = "Kaynak ve hedef dillerini değiştir";
    }

    private Control BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Padding = new Padding(24, 17, 26, 14) };
        var mark = new Label
        {
            Text = "↔",
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Symbol", 24F, FontStyle.Bold),
            ForeColor = Navy,
            BackColor = TealBright,
            Bounds = new Rectangle(24, 23, 54, 54)
        };
        mark.Region = RoundedRegion(mark.Size, 14);
        header.Controls.Add(mark);
        header.Controls.Add(new Label
        {
            Text = "LINGUA DESK",
            AutoSize = true,
            Font = new Font("Segoe UI", 21F, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(94, 20)
        });
        header.Controls.Add(new Label
        {
            Text = "YMH219  /  ÇOK DİLLİ SÖZLÜK VE ÇEVİRİ",
            AutoSize = true,
            Font = new Font("Segoe UI", 10F),
            ForeColor = Color.FromArgb(183, 204, 214),
            Location = new Point(96, 55)
        });
        var apiPill = new Label
        {
            Text = "●  MYMEMORY API",
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(194, 246, 239),
            BackColor = Color.FromArgb(33, 67, 81),
            Padding = new Padding(14, 10, 14, 10),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        apiPill.Location = new Point(header.ClientSize.Width - apiPill.PreferredWidth - 26, 31);
        header.Resize += (_, _) => apiPill.Left = header.ClientSize.Width - apiPill.Width - 26;
        header.Controls.Add(apiPill);
        return header;
    }

    private Control BuildWorkspace()
    {
        var workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(22, 18, 22, 18),
            BackColor = Canvas
        };
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 73));
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27));
        workspace.Controls.Add(BuildEditorWorkspace(), 0, 0);
        workspace.Controls.Add(BuildHistoryPanel(), 1, 0);
        return workspace;
    }

    private Control BuildEditorWorkspace()
    {
        var editorWorkspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Canvas,
            Margin = new Padding(0, 0, 18, 0)
        };
        editorWorkspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        editorWorkspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        editorWorkspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        editorWorkspace.Controls.Add(BuildLanguageSelectors(), 0, 0);
        editorWorkspace.Controls.Add(BuildEditorCards(), 0, 1);
        editorWorkspace.Controls.Add(BuildActionPanel(), 0, 2);
        return editorWorkspace;
    }

    private Control BuildLanguageSelectors()
    {
        var selectors = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Canvas,
            Padding = new Padding(0, 0, 0, 9)
        };
        selectors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        selectors.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62));
        selectors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        selectors.Controls.Add(CreatePicker("KAYNAK DİL", _sourceLanguage), 0, 0);
        selectors.Controls.Add(_swapButton, 1, 0);
        selectors.Controls.Add(CreatePicker("HEDEF DİL", _targetLanguage), 2, 0);
        _swapButton.Anchor = AnchorStyles.Bottom;
        _swapButton.Size = new Size(44, 38);
        return selectors;
    }

    private static Control CreatePicker(string labelText, ComboBox combo)
    {
        var picker = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Canvas, Margin = new Padding(0, 0, 8, 0) };
        picker.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        picker.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        picker.Controls.Add(new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Muted
        }, 0, 0);
        combo.Dock = DockStyle.Fill;
        combo.Margin = Padding.Empty;
        picker.Controls.Add(combo, 0, 1);
        return picker;
    }

    private Control BuildEditorCards()
    {
        var cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Margin = Padding.Empty };
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cards.Controls.Add(CreateEditorCard("GİRİŞ METNİ", _sourceText, BuildSourceFooter()), 0, 0);
        cards.Controls.Add(CreateEditorCard("ÇEVİRİ SONUCU", _translatedText, BuildTranslationFooter()), 1, 0);
        cards.Controls[0].Margin = new Padding(0, 0, 8, 0);
        cards.Controls[1].Margin = new Padding(8, 0, 0, 0);
        return cards;
    }

    private static Control CreateEditorCard(string title, RichTextBox editor, Control footer)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16), BorderStyle = BorderStyle.FixedSingle };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Muted
        }, 0, 0);
        editor.Dock = DockStyle.Fill;
        editor.Margin = new Padding(0, 4, 0, 8);
        layout.Controls.Add(editor, 0, 1);
        layout.Controls.Add(footer, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildSourceFooter()
    {
        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _byteCount.Text = "0 karakter  ·  0 / 500 bayt";
        _byteCount.Dock = DockStyle.Fill;
        _byteCount.TextAlign = ContentAlignment.MiddleLeft;
        _byteCount.ForeColor = Muted;
        _byteCount.Font = new Font("Segoe UI", 8.5F);
        _clearButton.Anchor = AnchorStyles.Right;
        _clearButton.Height = 34;
        footer.Controls.Add(_byteCount, 0, 0);
        footer.Controls.Add(_clearButton, 1, 0);
        return footer;
    }

    private Control BuildTranslationFooter()
    {
        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(new Label
        {
            Text = "Sonuç, API yanıtı geldikten sonra burada görünür.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 8.5F)
        }, 0, 0);
        _copyButton.Anchor = AnchorStyles.Right;
        _copyButton.Height = 34;
        footer.Controls.Add(_copyButton, 1, 0);
        return footer;
    }

    private Control BuildActionPanel()
    {
        var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Canvas, Padding = new Padding(0, 13, 0, 0) };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actions.Controls.Add(new Label
        {
            Text = "MyMemory gönderilen metinleri uzun süre saklayabilir. Kişisel bilgi göndermeyin.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 9F)
        }, 0, 0);
        var buttonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Canvas,
            Margin = Padding.Empty
        };
        _translateButton.Height = 48;
        _cancelButton.Height = 48;
        _cancelButton.Visible = false;
        _cancelButton.Margin = new Padding(8, 0, 0, 0);
        buttonBar.Controls.Add(_translateButton);
        buttonBar.Controls.Add(_cancelButton);
        actions.Controls.Add(buttonBar, 1, 0);
        return actions;
    }

    private Control BuildHistoryPanel()
    {
        var historyPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16), BorderStyle = BorderStyle.FixedSingle };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 69));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        var heading = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        heading.Controls.Add(new Label { Text = "SON ÇEVİRİLER", AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = Ink, Location = new Point(0, 2) });
        heading.Controls.Add(new Label { Text = "Bu oturumdaki çeviriler", AutoSize = true, Font = new Font("Segoe UI", 8.5F), ForeColor = Muted, Location = new Point(0, 28) });
        _clearHistoryButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _clearHistoryButton.Location = new Point(heading.Width - _clearHistoryButton.Width, 5);
        heading.Resize += (_, _) => _clearHistoryButton.Left = heading.ClientSize.Width - _clearHistoryButton.Width;
        heading.Controls.Add(_clearHistoryButton);

        _historyList.Dock = DockStyle.Fill;
        _historyList.IntegralHeight = false;
        _historyList.BorderStyle = BorderStyle.None;
        _historyList.DrawMode = DrawMode.OwnerDrawFixed;
        _historyList.ItemHeight = 64;
        _historyList.BackColor = Color.White;
        _historyList.Font = new Font("Segoe UI", 9F);
        _historyList.AccessibleName = "Bu oturumdaki çeviri geçmişi";
        var listHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        listHost.Controls.Add(_historyList);
        _historyEmpty.Text = "Henüz çeviri yok.\nBir metin çevirdiğinizde\nburada görünecek.";
        _historyEmpty.Dock = DockStyle.Fill;
        _historyEmpty.TextAlign = ContentAlignment.MiddleCenter;
        _historyEmpty.ForeColor = Muted;
        _historyEmpty.Font = new Font("Segoe UI", 9F);
        listHost.Controls.Add(_historyEmpty);
        _historyEmpty.BringToFront();

        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(listHost, 0, 1);
        layout.Controls.Add(new Label
        {
            Text = "Geçmiş uygulama kapanınca temizlenir.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 8F)
        }, 0, 2);
        historyPanel.Controls.Add(layout);
        return historyPanel;
    }

    private Control BuildStatusBar()
    {
        var statusBar = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Padding = new Padding(23, 0, 22, 0) };
        _statusText.Dock = DockStyle.Fill;
        _statusText.TextAlign = ContentAlignment.MiddleLeft;
        _statusText.ForeColor = Color.FromArgb(220, 233, 237);
        _statusText.Font = new Font("Segoe UI", 9F);
        statusBar.Controls.Add(_statusText);
        return statusBar;
    }

    private static ComboBox CreateLanguageCombo() => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = new Font("Segoe UI", 10F),
        BackColor = Color.White,
        ForeColor = Ink,
        AccessibleName = "Dil seçimi"
    };

    private static RichTextBox CreateEditor(bool readOnly) => new()
    {
        ReadOnly = readOnly,
        Multiline = true,
        WordWrap = true,
        AcceptsTab = false,
        DetectUrls = false,
        ScrollBars = RichTextBoxScrollBars.Vertical,
        BorderStyle = BorderStyle.None,
        BackColor = Color.FromArgb(248, 250, 251),
        ForeColor = Ink,
        Font = new Font("Segoe UI", 12F),
        AccessibleName = readOnly ? "Çeviri sonucu" : "Çevrilecek metin"
    };

    private static void ConfigureButton(Button button, string text, Color background, Color foreground, int width)
    {
        button.Text = text;
        button.Width = width;
        button.Height = 40;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = background == Teal ? Teal : Line;
        button.BackColor = background;
        button.ForeColor = foreground;
        button.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
        button.Margin = Padding.Empty;
        button.UseVisualStyleBackColor = false;
    }

    private static Region RoundedRegion(Size size, int radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(0, 0, diameter, diameter, 180, 90);
        path.AddArc(size.Width - diameter, 0, diameter, diameter, 270, 90);
        path.AddArc(size.Width - diameter, size.Height - diameter, diameter, diameter, 0, 90);
        path.AddArc(0, size.Height - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return new Region(path);
    }

    private void SourceTextKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
            return;
        e.SuppressKeyPress = true;
        if (e.Control)
            _ = StartTranslationAsync();
        else if (_activeRequest is null)
            SetStatus("Tek paragraf gönderin. Çeviri için Ctrl+Enter kullanabilirsiniz.", isError: true);
    }

    private async Task StartTranslationAsync()
    {
        if (_activeRequest is not null)
            return;
        var inputError = GetInputError();
        if (inputError is not null)
        {
            SetStatus(inputError, isError: true);
            return;
        }

        var source = (LanguageOption)_sourceLanguage.SelectedItem!;
        var target = (LanguageOption)_targetLanguage.SelectedItem!;
        var text = _sourceText.Text.Trim();
        var request = new CancellationTokenSource(TimeSpan.FromSeconds(35));
        _activeRequest = request;
        SetBusy(true);
        SetStatus("MyMemory'e bağlanılıyor; metin çevriliyor…");

        try
        {
            var translated = await _translationService.TranslateAsync(text, source.Code, target.Code, request.Token);
            _translatedText.Text = translated;
            _copyButton.Enabled = translated.Length > 0;
            _history.Insert(0, new TranslationHistoryItem(DateTimeOffset.Now, source, target, text, translated));
            while (_history.Count > 8)
                _history.RemoveAt(_history.Count - 1);
            SetStatus("Çeviri tamamlandı  ·  Sonuç bu oturumun geçmişine eklendi.");
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
            SetStatus("Çeviri durduruldu veya servis yanıtı zaman aşımına uğradı.", isError: true);
        }
        catch (TranslationServiceException ex)
        {
            SetStatus(ex.Message, isError: true);
        }
        catch (Exception)
        {
            SetStatus("Beklenmeyen bir sorun oluştu. Uygulama çalışmaya devam ediyor; yeniden deneyin.", isError: true);
        }
        finally
        {
            _activeRequest = null;
            request.Dispose();
            SetBusy(false);
            UpdateInputState(updateStatus: false);
            if (_closeAfterCancel && !IsDisposed && IsHandleCreated)
                BeginInvoke(Close);
        }
    }

    private string? GetInputError()
    {
        if (string.IsNullOrWhiteSpace(_sourceText.Text))
            return "Çevirmek için önce bir metin girin.";
        if (_sourceText.Text.Contains('\n') || _sourceText.Text.Contains('\r'))
            return "Metni tek paragraf halinde girin. Satır sonlarını silip tekrar deneyin.";
        if (Encoding.UTF8.GetByteCount(_sourceText.Text.Trim()) > TranslationService.MaximumInputBytes)
            return "Metin 500 UTF-8 bayt sınırını aşıyor. Daha kısa bir cümle girin.";
        if (_sourceLanguage.SelectedItem is not LanguageOption source || _targetLanguage.SelectedItem is not LanguageOption target)
            return "Kaynak ve hedef dili seçin.";
        if (source.Code == target.Code)
            return "Kaynak ve hedef diller farklı olmalıdır.";
        return null;
    }

    private void UpdateInputState(bool updateStatus = true)
    {
        var source = _sourceLanguage.SelectedItem as LanguageOption;
        var target = _targetLanguage.SelectedItem as LanguageOption;
        var text = _sourceText.Text;
        var bytes = Encoding.UTF8.GetByteCount(text);
        _byteCount.Text = $"{text.Length:N0} karakter  ·  {bytes:N0} / 500 bayt";
        _byteCount.ForeColor = bytes > TranslationService.MaximumInputBytes ? Error : Muted;
        if (_activeRequest is not null)
            return;

        _translateButton.Enabled = GetInputError() is null;
        if (!updateStatus)
            return;
        if (bytes > TranslationService.MaximumInputBytes)
            SetStatus("İstek metni 500 UTF-8 bayt sınırını aşıyor. Metni kısaltın.", isError: true);
        else if ((text.Contains('\n') || text.Contains('\r')) && text.Length > 0)
            SetStatus("Her istekte tek paragraf gönderin.", isError: true);
        else if (source is not null && target is not null && source.Code == target.Code)
            SetStatus("Kaynak ve hedef dilleri farklı seçin.", isError: true);
        else if (!string.IsNullOrWhiteSpace(text))
            SetStatus("Çeviriye hazır  ·  Ctrl+Enter ile başlatabilirsiniz.");
        else
            SetStatus("Hazır  ·  Çeviri için internet bağlantısı gerekir.");
    }

    private void SetBusy(bool busy)
    {
        _sourceLanguage.Enabled = !busy;
        _targetLanguage.Enabled = !busy;
        _swapButton.Enabled = !busy;
        _sourceText.Enabled = !busy;
        _translateButton.Visible = !busy;
        _cancelButton.Visible = busy;
        _cancelButton.Enabled = busy;
        _clearButton.Enabled = !busy;
        _copyButton.Enabled = !busy && _translatedText.TextLength > 0;
        _clearHistoryButton.Enabled = !busy && _history.Count > 0;
    }

    private void SetStatus(string message, bool isError = false)
    {
        _statusText.Text = $"●  {message}";
        _statusText.ForeColor = isError ? Color.FromArgb(255, 194, 185) : Color.FromArgb(220, 233, 237);
    }

    private void SwapLanguages()
    {
        if (_sourceLanguage.SelectedItem is not LanguageOption source || _targetLanguage.SelectedItem is not LanguageOption target)
            return;
        _sourceLanguage.SelectedItem = target;
        _targetLanguage.SelectedItem = source;
    }

    private void CopyTranslation()
    {
        if (string.IsNullOrWhiteSpace(_translatedText.Text))
            return;
        try
        {
            Clipboard.SetText(_translatedText.Text);
            SetStatus("Çeviri panoya kopyalandı.");
        }
        catch (Exception)
        {
            SetStatus("Pano kullanılamadı. Metni seçip Ctrl+C ile kopyalayın.", isError: true);
        }
    }

    private void ClearText()
    {
        _sourceText.Clear();
        _translatedText.Clear();
        _copyButton.Enabled = false;
        _historyList.ClearSelected();
        SetStatus("Metin alanları temizlendi.");
    }

    private void DrawHistoryItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0 || e.Index >= _history.Count)
            return;
        var item = _history[e.Index];
        var bounds = e.Bounds;
        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        using var background = new SolidBrush(selected ? Color.FromArgb(230, 245, 243) : Color.White);
        e.Graphics.FillRectangle(background, bounds);
        using var languageFont = new Font("Segoe UI", 8F, FontStyle.Bold);
        using var excerptFont = new Font("Segoe UI", 8.5F);
        using var timeFont = new Font("Segoe UI", 7.5F);
        using var languageBrush = new SolidBrush(Teal);
        using var textBrush = new SolidBrush(Ink);
        using var timeBrush = new SolidBrush(Muted);
        e.Graphics.DrawString($"{item.Source.Name}  →  {item.Target.Name}", languageFont, languageBrush, bounds.Left + 8, bounds.Top + 7);
        var preview = item.SourceText.Replace('\r', ' ').Replace('\n', ' ');
        e.Graphics.DrawString(preview, excerptFont, textBrush, new RectangleF(bounds.Left + 8, bounds.Top + 27, bounds.Width - 16, 18), new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
        e.Graphics.DrawString(item.CreatedAt.ToLocalTime().ToString("HH:mm"), timeFont, timeBrush, bounds.Left + 8, bounds.Top + 46);
        using var divider = new Pen(Line);
        e.Graphics.DrawLine(divider, bounds.Left + 8, bounds.Bottom - 1, bounds.Right - 8, bounds.Bottom - 1);
        e.DrawFocusRectangle();
    }

    private void HistorySelectionChanged(object? sender, EventArgs e)
    {
        if (_loadingHistory || _historyList.SelectedItem is not TranslationHistoryItem item)
            return;
        _loadingHistory = true;
        try
        {
            _sourceLanguage.SelectedItem = item.Source;
            _targetLanguage.SelectedItem = item.Target;
            _sourceText.Text = item.SourceText;
            _translatedText.Text = item.TranslatedText;
            _copyButton.Enabled = item.TranslatedText.Length > 0;
            SetStatus("Önceki çeviri oturum geçmişinden açıldı.");
        }
        finally
        {
            _loadingHistory = false;
        }
    }

    private void HandleFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_activeRequest is null)
            return;
        e.Cancel = true;
        _closeAfterCancel = true;
        _activeRequest.Cancel();
        SetStatus("Çeviri isteği durduruluyor; pencere kapanacak…");
    }
}
