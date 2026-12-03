using System.Drawing.Drawing2D;
using System.ComponentModel;
using YMH219.ImageClassifier.Models;
using YMH219.ImageClassifier.Services;

namespace YMH219.ImageClassifier;

public sealed class MainForm : Form
{
    private static readonly Color Canvas = Color.FromArgb(9, 17, 30);
    private static readonly Color Surface = Color.FromArgb(18, 30, 48);
    private static readonly Color SurfaceRaised = Color.FromArgb(26, 42, 64);
    private static readonly Color Border = Color.FromArgb(43, 63, 89);
    private static readonly Color TextPrimary = Color.FromArgb(236, 243, 250);
    private static readonly Color TextMuted = Color.FromArgb(156, 174, 195);
    private static readonly Color Teal = Color.FromArgb(27, 212, 194);
    private static readonly Color Coral = Color.FromArgb(255, 122, 89);
    private static readonly Color Blue = Color.FromArgb(95, 164, 255);

    private readonly DatasetCatalog _datasetCatalog = new();
    private readonly ImageModelService _modelService = new();
    private readonly string _datasetRoot = Path.Combine(AppContext.BaseDirectory, "Data");
    private readonly string _modelPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YMH219",
        "ImageClassifier",
        "model.zip");

    private PictureBox _preview = null!;
    private Label _fileNameLabel = null!;
    private Label _modelStateLabel = null!;
    private Label _activityLabel = null!;
    private Label _predictionLabel = null!;
    private Label _confidenceLabel = null!;
    private Label _holdoutResultLabel = null!;
    private Label _accuracyLabel = null!;
    private Label _testCountLabel = null!;
    private ScoreBar _crackedBar = null!;
    private ScoreBar _uncrackedBar = null!;
    private Label _crackedPercentLabel = null!;
    private Label _uncrackedPercentLabel = null!;
    private Button _trainButton = null!;
    private Button _predictButton = null!;
    private ProgressBar _trainingProgress = null!;
    private Image? _previewImage;
    private string? _selectedImagePath;
    private bool _selectedImageIsHoldout;
    private string? _selectedExpectedClass;

    public MainForm()
    {
        Text = "Surface Lab | YMH219";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1040, 720);
        Size = new Size(1360, 880);
        BackColor = Canvas;
        ForeColor = TextPrimary;
        Font = new Font("Segoe UI", 10f, FontStyle.Regular);
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        BuildInterface();
        Shown += OnShown;
        FormClosed += (_, _) => _previewImage?.Dispose();
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Canvas,
            Padding = new Padding(24, 20, 24, 16),
            ColumnCount = 1,
            RowCount = 4
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildStatusRow(), 0, 1);
        root.Controls.Add(BuildDashboard(), 0, 2);
        root.Controls.Add(BuildFooter(), 0, 3);
        Controls.Add(root);
    }

    private Control BuildHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Canvas,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));

        var brand = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Canvas,
            Margin = new Padding(0),
            Padding = new Padding(0, 4, 0, 0)
        };

        var mark = new Label
        {
            Text = "◈",
            ForeColor = Teal,
            Font = new Font("Segoe UI Symbol", 27f, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 3, 12, 0)
        };
        var titles = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Canvas,
            Margin = new Padding(0)
        };
        titles.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        titles.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        titles.Controls.Add(new Label
        {
            Text = "SURFACE LAB",
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI Semibold", 19f, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0)
        }, 0, 0);
        titles.Controls.Add(new Label
        {
            Text = "YMH219  /  ML.NET GÖRÜNTÜ SINIFLANDIRMA",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(1, 0, 0, 0)
        }, 0, 1);
        brand.Controls.Add(mark);
        brand.Controls.Add(titles);

        var badge = new Label
        {
            Text = "●  EĞİTİM BEKLİYOR",
            ForeColor = TextMuted,
            BackColor = Surface,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Right,
            Width = 194,
            Height = 38,
            Margin = new Padding(0, 13, 0, 0),
            Padding = new Padding(8)
        };
        _modelStateLabel = badge;

        header.Controls.Add(brand, 0, 0);
        header.Controls.Add(badge, 1, 0);
        return header;
    }

    private Control BuildStatusRow()
    {
        var row = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Canvas,
            Margin = new Padding(0)
        };
        row.Controls.Add(new Label
        {
            Text = "İki sınıf  ·  SDNET2018 örnekleri  ·  Yerel eğitim ve tahmin",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 9.5f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        });
        var divider = new Panel
        {
            BackColor = Border,
            Height = 1,
            Dock = DockStyle.Bottom
        };
        row.Controls.Add(divider);
        return row;
    }

    private Control BuildDashboard()
    {
        var columns = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Canvas,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 8, 0, 8)
        };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        columns.Controls.Add(BuildImageColumn(), 0, 0);
        columns.Controls.Add(BuildResultsColumn(), 1, 0);
        return columns;
    }

    private Control BuildImageColumn()
    {
        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Canvas,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(0, 0, 12, 0)
        };
        stack.RowStyles.Add(new RowStyle(SizeType.Percent, 63));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        stack.RowStyles.Add(new RowStyle(SizeType.Percent, 37));
        stack.Controls.Add(BuildPreviewCard(), 0, 0);
        stack.Controls.Add(BuildImageActions(), 0, 1);
        stack.Controls.Add(BuildDatasetCard(), 0, 2);
        return stack;
    }

    private Control BuildPreviewCard()
    {
        var card = CreateCard();
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Surface,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.Controls.Add(CreateSectionLabel("GÖRSEL ÖNİZLEME", "Dosyayı seçin veya eğitim dışı örnekleri açın."), 0, 0);

        _preview = new PictureBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(7, 13, 23),
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.None,
            Margin = new Padding(0, 4, 0, 8)
        };
        layout.Controls.Add(_preview, 0, 1);
        _fileNameLabel = new Label
        {
            Text = "Henüz görsel seçilmedi",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 9f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        layout.Controls.Add(_fileNameLabel, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildImageActions()
    {
        var actions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Canvas,
            Padding = new Padding(0, 7, 0, 5)
        };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var chooseButton = CreateButton("Görsel seç", SurfaceRaised, TextPrimary);
        chooseButton.Margin = new Padding(0, 0, 7, 0);
        chooseButton.Click += (_, _) => ChooseImage();
        var holdoutButton = CreateButton("Test örneği aç", SurfaceRaised, Teal);
        holdoutButton.Margin = new Padding(7, 0, 0, 0);
        holdoutButton.Click += (_, _) => ChooseHoldoutImage();
        actions.Controls.Add(chooseButton, 0, 0);
        actions.Controls.Add(holdoutButton, 1, 0);
        return actions;
    }

    private Control BuildDatasetCard()
    {
        var card = CreateCard();
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Surface,
            ColumnCount = 1,
            RowCount = 4,
            Margin = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(CreateSectionLabel("VERİ KÜMESİ", "Sınıf başına etiketli görseller"), 0, 0);

        var inventory = _datasetCatalog.GetInventory(_datasetRoot);
        layout.Controls.Add(CreateDatasetRow("Çatlak", inventory.Classes[0]), 0, 1);
        layout.Controls.Add(CreateDatasetRow("Sağlam", inventory.Classes[1]), 0, 2);
        layout.Controls.Add(new Label
        {
            Text = $"Toplam {inventory.TrainingTotal} eğitim · {inventory.TestTotal} bağımsız test görseli",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 8.5f),
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 4, 0, 0)
        }, 0, 3);
        card.Controls.Add(layout);
        return card;
    }

    private Control CreateDatasetRow(string className, DatasetClassCount count)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Surface,
            Margin = new Padding(0)
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        row.Controls.Add(new Label
        {
            Text = className,
            ForeColor = className == "Çatlak" ? Coral : Teal,
            Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        }, 0, 0);
        row.Controls.Add(new Label
        {
            Text = $"{count.TrainingCount} eğitim  /  {count.TestCount} test",
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI", 9.5f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Margin = new Padding(0)
        }, 1, 0);
        return row;
    }

    private Control BuildResultsColumn()
    {
        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Canvas,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12, 0, 0, 0)
        };
        stack.RowStyles.Add(new RowStyle(SizeType.Percent, 43));
        stack.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        stack.RowStyles.Add(new RowStyle(SizeType.Percent, 27));
        stack.Controls.Add(BuildPredictionCard(), 0, 0);
        stack.Controls.Add(BuildTrainingCard(), 0, 1);
        stack.Controls.Add(BuildEvaluationCard(), 0, 2);
        return stack;
    }

    private Control BuildPredictionCard()
    {
        var card = CreateCard();
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Surface,
            Margin = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        layout.Controls.Add(CreateSectionLabel("SINIFLANDIRMA", "En yüksek sınıf puanı ve iki sınıfın skorları"), 0, 0);
        _predictionLabel = new Label
        {
            Text = "Tahmin bekleniyor",
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI Semibold", 23f, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        layout.Controls.Add(_predictionLabel, 0, 1);
        _confidenceLabel = new Label
        {
            Text = "Güven: —",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 9.5f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        };
        layout.Controls.Add(_confidenceLabel, 0, 2);
        (_crackedBar, _crackedPercentLabel) = CreateScoreRow("Çatlak", Coral);
        (_uncrackedBar, _uncrackedPercentLabel) = CreateScoreRow("Sağlam", Teal);
        layout.Controls.Add(CreateScoreRowContainer("Çatlak", _crackedBar, _crackedPercentLabel), 0, 3);
        layout.Controls.Add(CreateScoreRowContainer("Sağlam", _uncrackedBar, _uncrackedPercentLabel), 0, 4);
        card.Controls.Add(layout);
        return card;
    }

    private (ScoreBar Bar, Label PercentLabel) CreateScoreRow(string name, Color color)
    {
        var bar = new ScoreBar
        {
            Accent = color,
            Dock = DockStyle.Fill,
            Value = 0,
            Margin = new Padding(4, 1, 8, 1)
        };
        var percent = new Label
        {
            Text = "—",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Margin = new Padding(0)
        };
        return (bar, percent);
    }

    private Control CreateScoreRowContainer(string name, ScoreBar bar, Label percent)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Surface,
            Margin = new Padding(0)
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        row.Controls.Add(new Label
        {
            Text = name,
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 8.5f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        }, 0, 0);
        row.Controls.Add(bar, 1, 0);
        row.Controls.Add(percent, 2, 0);
        return row;
    }

    private Control BuildTrainingCard()
    {
        var card = CreateCard();
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Surface,
            Margin = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
        layout.Controls.Add(CreateSectionLabel("MODEL AKIŞI", "Eğitim ve tahmin cihazda çalışır."), 0, 0);

        var actions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Surface,
            Margin = new Padding(0, 7, 0, 5)
        };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _trainButton = CreateButton("Modeli eğit", Teal, Canvas);
        _trainButton.Margin = new Padding(0, 0, 6, 0);
        _trainButton.Click += async (_, _) => await TrainModelAsync();
        _predictButton = CreateButton("Görseli sınıflandır", Blue, Canvas);
        _predictButton.Margin = new Padding(6, 0, 0, 0);
        _predictButton.Enabled = false;
        _predictButton.Click += async (_, _) => await PredictSelectedImageAsync();
        actions.Controls.Add(_trainButton, 0, 0);
        actions.Controls.Add(_predictButton, 1, 0);
        layout.Controls.Add(actions, 0, 1);
        layout.Controls.Add(new Label
        {
            Text = "İlk eğitimde önceden eğitilmiş ağ indirmek için internet gerekir.",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 8.25f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        }, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildEvaluationCard()
    {
        var card = CreateCard();
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Surface,
            Margin = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(CreateSectionLabel("BAĞIMSIZ TEST", "Modelin görmediği örnekler"), 0, 0);
        _accuracyLabel = new Label
        {
            Text = "Doğruluk: eğitimden sonra ölçülecek",
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        };
        layout.Controls.Add(_accuracyLabel, 0, 1);
        _testCountLabel = new Label
        {
            Text = "Test kümesi: 80 görsel · her sınıftan 40",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 8.5f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        };
        layout.Controls.Add(_testCountLabel, 0, 2);
        _holdoutResultLabel = new Label
        {
            Text = "Test görseli tahmini, eğitim sonrasında seçilen görselin gerçek etiketiyle karşılaştırılır.",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 8.25f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        layout.Controls.Add(_holdoutResultLabel, 0, 3);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildFooter()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Canvas,
            Margin = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        _activityLabel = new Label
        {
            Text = "Hazır · Örnek görseli seçip modeli eğitebilirsiniz.",
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 8.75f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        _trainingProgress = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Visible = false,
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 28,
            Margin = new Padding(8, 9, 0, 9)
        };
        layout.Controls.Add(_activityLabel, 0, 0);
        layout.Controls.Add(_trainingProgress, 1, 0);
        return layout;
    }

    private static Panel CreateCard() =>
        new()
        {
            Dock = DockStyle.Fill,
            BackColor = Surface,
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 0, 10)
        };

    private static Control CreateSectionLabel(string title, string subtitle)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Surface,
            Margin = new Padding(0)
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(new Label
        {
            Text = title,
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        }, 0, 0);
        panel.Controls.Add(new Label
        {
            Text = subtitle,
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 8.25f),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        }, 0, 1);
        return panel;
    }

    private static Button CreateButton(string text, Color background, Color foreground)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            BackColor = background,
            ForeColor = foreground,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            Margin = new Padding(0),
            Padding = new Padding(8, 2, 8, 2)
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = ControlPaint.Light(background, 0.1f);
        button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(background, 0.12f);
        return button;
    }

    private async void OnShown(object? sender, EventArgs eventArgs)
    {
        var inventory = _datasetCatalog.GetInventory(_datasetRoot);
        if (inventory.TrainingTotal < 20 || inventory.TestTotal < 2)
        {
            _activityLabel.Text = "Veri kümesi eksik. Data/Training ve Data/Test klasörlerini kontrol edin.";
            _trainButton.Enabled = false;
        }

        if (_modelService.TryLoad(_modelPath, out var modelLoadError))
        {
            SetModelReady(true);
            _activityLabel.Text = "Eğitilmiş model yerel klasörden yüklendi.";
        }
        else if (!string.IsNullOrWhiteSpace(modelLoadError))
        {
            _activityLabel.Text = "Yerel model açılamadı. Yeniden eğitim başlatabilirsiniz.";
        }

        ChooseHoldoutImage(showMessage: false);
        if (_selectedImagePath is not null && _modelService.IsReady)
        {
            await PredictSelectedImageAsync();
        }
    }

    private void ChooseImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Sınıflandırılacak görseli seçin",
            Filter = "Görsel dosyaları|*.jpg;*.jpeg;*.png;*.bmp|Tüm dosyalar|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            SetSelectedImage(dialog.FileName, isHoldout: false, expectedClass: null);
        }
    }

    private void ChooseHoldoutImage(bool showMessage = true)
    {
        var paths = _datasetCatalog.GetImagePaths(_datasetRoot, "Test");
        if (paths.Count == 0)
        {
            if (showMessage)
            {
                MessageBox.Show(
                    this,
                    "Test kümesinde görsel bulunamadı. Data/Test klasörlerini kontrol edin.",
                    "Test görseli yok",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            return;
        }

        var path = paths[Random.Shared.Next(paths.Count)];
        var folderName = Path.GetFileName(Path.GetDirectoryName(path));
        var expectedClass = folderName == "Cracked" ? "Çatlak" : "Sağlam";
        SetSelectedImage(path, isHoldout: true, expectedClass);
    }

    private void SetSelectedImage(string path, bool isHoldout, string? expectedClass)
    {
        try
        {
            var validatedBytes = ImageFileHelper.ReadValidated(path);
            using var memory = new MemoryStream(validatedBytes);
            using var source = Image.FromStream(memory, useEmbeddedColorManagement: false, validateImageData: true);
            var replacement = new Bitmap(source);
            var oldImage = _previewImage;
            _previewImage = replacement;
            _preview.Image = replacement;
            oldImage?.Dispose();
            _selectedImagePath = path;
            _selectedImageIsHoldout = isHoldout;
            _selectedExpectedClass = expectedClass;
            _fileNameLabel.Text = isHoldout
                ? $"{Path.GetFileName(path)}  ·  eğitim dışında tutulan örnek"
                : Path.GetFileName(path);
            _predictionLabel.Text = "Tahmin için hazır";
            _confidenceLabel.Text = "Güven: —";
            _holdoutResultLabel.Text = isHoldout
                ? $"Beklenen etiket: {expectedClass}. Tahmin, bağımsız test görseliyle karşılaştırılacak."
                : "Özel görsel seçildi; bağımsız test kümesine dahil değil.";
            _crackedBar.Value = 0;
            _uncrackedBar.Value = 0;
            _crackedPercentLabel.Text = "—";
            _uncrackedPercentLabel.Text = "—";
            _predictButton.Enabled = _modelService.IsReady;
            _activityLabel.Text = "Görsel yüklendi. Sınıflandırmak için düğmeye basın.";
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                this,
                $"Görsel açılamadı.\n\n{exception.Message}\n\nJPG, PNG veya BMP biçiminde başka bir dosya seçin.",
                "Geçersiz görsel",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            _activityLabel.Text = "Görsel seçimi başarısız.";
        }
    }

    private async Task TrainModelAsync()
    {
        SetBusy(true, "ML.NET modeli eğitiliyor. Bilgisayarın hızına göre birkaç dakika sürebilir.");
        var progress = new Progress<string>(message =>
        {
            _activityLabel.Text = message;
        });

        try
        {
            var report = await _modelService.TrainAsync(_datasetRoot, _modelPath, progress);
            SetModelReady(true);
            _accuracyLabel.Text = $"Doğruluk: %{report.Accuracy * 100:0.0}  ·  Macro %{report.MacroAccuracy * 100:0.0}";
            _testCountLabel.Text = $"Ayrı test kümesi: {report.TestImageCount} görsel · Kayıp {report.LogLoss:0.000}";
            _activityLabel.Text =
                $"Model eğitildi · {report.TrainingImageCount} eğitim görseli · {report.TestImageCount} görülmemiş test görseli" +
                (report.SkippedImageCount > 0 ? $" · {report.SkippedImageCount} bozuk görsel atlandı" : string.Empty);

            if (_selectedImagePath is not null)
            {
                await PredictSelectedImageAsync();
            }
        }
        catch (Exception exception)
        {
            var reason = exception.GetBaseException().Message;
            var internetHint = File.Exists(_modelPath)
                ? string.Empty
                : "\n\nİlk eğitimde ResNet ağı indirilir; internet bağlantısını kontrol edin.";
            _activityLabel.Text = "Model eğitimi tamamlanamadı.";
            MessageBox.Show(
                this,
                $"Model eğitilemedi.\n\n{reason}{internetHint}",
                "Eğitim hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false, _activityLabel.Text);
        }
    }

    private async Task PredictSelectedImageAsync()
    {
        if (_selectedImagePath is null)
        {
            _activityLabel.Text = "Önce bir görsel seçin.";
            return;
        }

        if (!_modelService.IsReady)
        {
            _activityLabel.Text = "Sınıflandırma için önce modeli eğitin.";
            return;
        }

        _predictButton.Enabled = false;
        try
        {
            var result = await Task.Run(() => _modelService.Predict(_selectedImagePath));
            ShowPrediction(result);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                this,
                $"Tahmin yapılamadı.\n\n{exception.GetBaseException().Message}",
                "Sınıflandırma hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            _activityLabel.Text = "Tahmin başarısız. Modeli ve görseli kontrol edin.";
        }
        finally
        {
            _predictButton.Enabled = _modelService.IsReady;
        }
    }

    private void ShowPrediction(ImagePredictionResult result)
    {
        _predictionLabel.Text = result.PredictedClass;
        _predictionLabel.ForeColor = result.PredictedClass == "Çatlak" ? Coral : Teal;
        _confidenceLabel.Text = $"En yüksek skor: %{result.Confidence * 100:0.0}";

        var crackedScore = result.Scores.FirstOrDefault(score => score.Name == "Çatlak")?.Probability ?? 0f;
        var uncrackedScore = result.Scores.FirstOrDefault(score => score.Name == "Sağlam")?.Probability ?? 0f;
        _crackedBar.Value = crackedScore;
        _uncrackedBar.Value = uncrackedScore;
        _crackedPercentLabel.Text = $"{crackedScore * 100:0}%";
        _uncrackedPercentLabel.Text = $"{uncrackedScore * 100:0}%";

        if (_selectedImageIsHoldout && _selectedExpectedClass is not null)
        {
            var correct = string.Equals(result.PredictedClass, _selectedExpectedClass, StringComparison.Ordinal);
            _holdoutResultLabel.ForeColor = correct ? Teal : Coral;
            _holdoutResultLabel.Text = correct
                ? $"Eğitim dışı test: doğru tahmin · Gerçek etiket: {_selectedExpectedClass}"
                : $"Eğitim dışı test: farklı tahmin · Gerçek etiket: {_selectedExpectedClass}";
            _activityLabel.Text = $"Bağımsız test örneği sınıflandırıldı · {Path.GetFileName(_selectedImagePath)}";
        }
        else
        {
            _holdoutResultLabel.ForeColor = TextMuted;
            _holdoutResultLabel.Text = "Özel görsel seçildi; bu sonuç bağımsız test kümesi metriğine dahil değil.";
            _activityLabel.Text = $"Tahmin tamamlandı · {Path.GetFileName(_selectedImagePath)}";
        }
    }

    private void SetModelReady(bool ready)
    {
        _modelStateLabel.Text = ready ? "●  MODEL HAZIR" : "●  EĞİTİM BEKLİYOR";
        _modelStateLabel.ForeColor = ready ? Teal : TextMuted;
        _predictButton.Enabled = ready && _selectedImagePath is not null;
        _trainButton.Text = ready ? "Yeniden eğit" : "Modeli eğit";
    }

    private void SetBusy(bool isBusy, string status)
    {
        _trainButton.Enabled = !isBusy;
        _predictButton.Enabled = !isBusy && _modelService.IsReady && _selectedImagePath is not null;
        _trainingProgress.Visible = isBusy;
        _trainingProgress.Style = isBusy ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
        _activityLabel.Text = status;
        UseWaitCursor = isBusy;
    }

    private sealed class ScoreBar : Control
    {
        private float _value;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Accent { get; set; } = Teal;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float Value
        {
            get => _value;
            set
            {
                _value = Math.Clamp(value, 0f, 1f);
                Invalidate();
            }
        }

        public ScoreBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Height = 14;
            BackColor = SurfaceRaised;
        }

        protected override void OnPaint(PaintEventArgs eventArgs)
        {
            base.OnPaint(eventArgs);
            var bounds = ClientRectangle;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            eventArgs.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var track = new RectangleF(0, 2, bounds.Width, Math.Max(6, bounds.Height - 4));
            using var trackBrush = new SolidBrush(SurfaceRaised);
            eventArgs.Graphics.FillRoundedRectangle(trackBrush, track, 6f);
            if (_value <= 0f)
            {
                return;
            }

            var fill = new RectangleF(track.X, track.Y, Math.Max(4, track.Width * _value), track.Height);
            using var fillBrush = new SolidBrush(Accent);
            eventArgs.Graphics.FillRoundedRectangle(fillBrush, fill, 6f);
        }
    }
}

internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Graphics graphics, Brush brush, RectangleF rectangle, float radius)
    {
        var diameter = Math.Min(radius * 2f, Math.Min(rectangle.Width, rectangle.Height));
        using var path = new GraphicsPath();
        path.AddArc(rectangle.X, rectangle.Y, diameter, diameter, 180, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Y, diameter, diameter, 270, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rectangle.X, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        graphics.FillPath(brush, path);
    }
}
