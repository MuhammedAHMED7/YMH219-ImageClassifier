using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;
using Microsoft.ML.Vision;
using YMH219.ImageClassifier.Models;

namespace YMH219.ImageClassifier.Services;

public sealed class ImageModelService
{
    private readonly MLContext _mlContext = new(seed: 219);
    private readonly object _predictionLock = new();
    private PredictionEngine<ModelInput, ModelOutput>? _predictionEngine;

    public bool IsReady
    {
        get
        {
            lock (_predictionLock)
            {
                return _predictionEngine is not null;
            }
        }
    }

    public Task<TrainingReport> TrainAsync(
        string datasetRoot,
        string modelPath,
        IProgress<string>? progress = null)
    {
        return Task.Run(() => Train(datasetRoot, modelPath, progress));
    }

    public bool TryLoad(string modelPath, out string? errorMessage)
    {
        errorMessage = null;
        if (!File.Exists(modelPath))
        {
            return false;
        }

        try
        {
            var model = _mlContext.Model.Load(modelPath, out _);
            var engine = _mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);
            lock (_predictionLock)
            {
                _predictionEngine = engine;
            }

            return true;
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or ArgumentException)
        {
            errorMessage = exception.Message;
            return false;
        }
    }

    public ImagePredictionResult Predict(string imagePath)
    {
        var imageBytes = ImageFileHelper.ReadValidated(imagePath);
        ModelOutput prediction;
        lock (_predictionLock)
        {
            if (_predictionEngine is null)
            {
                throw new InvalidOperationException("Henüz eğitilmiş bir model yok. Önce “Modeli eğit” düğmesine basın.");
            }

            prediction = _predictionEngine.Predict(new ModelInput
            {
                Image = imageBytes,
                // Tahminde etiket kullanılmaz; giriş şeması için bilinen bir sınıf değeri verilir.
                Label = DatasetCatalog.CrackedLabel
            });
        }

        var classLabels = new[] { DatasetCatalog.CrackedLabel, DatasetCatalog.UncrackedLabel };
        var rawScores = prediction.Score ?? [];
        var nonNegativeScores = rawScores.Select(score => Math.Max(0f, score)).ToArray();
        var scoreTotal = nonNegativeScores.Sum();
        var scores = classLabels
            .Select((label, index) => new ClassScore(
                DatasetCatalog.ToDisplayName(label),
                scoreTotal > 0 && index < nonNegativeScores.Length
                    ? nonNegativeScores[index] / scoreTotal
                    : 0f))
            .OrderByDescending(score => score.Probability)
            .ToArray();

        return new ImagePredictionResult(
            DatasetCatalog.ToDisplayName(prediction.PredictedLabel),
            scores.FirstOrDefault()?.Probability ?? 0f,
            scores);
    }

    private TrainingReport Train(string datasetRoot, string modelPath, IProgress<string>? progress)
    {
        var catalog = new DatasetCatalog();
        var skippedImages = 0;
        IReadOnlyList<DatasetImage> ReadSplit(string split) =>
            catalog.LoadSplit(datasetRoot, split, _ => skippedImages++);

        var sourceTrainingSet = ReadSplit("Training");
        var heldOutTestSet = ReadSplit("Test");
        ValidateClassCounts(sourceTrainingSet, heldOutTestSet);

        var trainingRows = new List<DatasetImage>();
        var validationRows = new List<DatasetImage>();
        var random = new Random(219);
        foreach (var label in new[] { DatasetCatalog.CrackedLabel, DatasetCatalog.UncrackedLabel })
        {
            var classRows = sourceTrainingSet.Where(row => row.Label == label).ToList();
            Shuffle(classRows, random);
            var validationCount = Math.Clamp((int)Math.Round(classRows.Count * 0.2), 1, classRows.Count - 2);
            validationRows.AddRange(classRows.Take(validationCount));
            trainingRows.AddRange(classRows.Skip(validationCount));
        }

        progress?.Report($"Veri hazırlandı: {trainingRows.Count} eğitim, {validationRows.Count} doğrulama, {heldOutTestSet.Count} bağımsız test görseli.");
        progress?.Report("ResNet aktarım öğrenmesi başlatılıyor. İlk eğitimde model ağı indirilebilir.");

        var trainingView = _mlContext.Data.LoadFromEnumerable(trainingRows.Select(ToModelInput));
        var validationView = _mlContext.Data.LoadFromEnumerable(validationRows.Select(ToModelInput));
        var testView = _mlContext.Data.LoadFromEnumerable(heldOutTestSet.Select(ToModelInput));

        var labelMap = _mlContext.Transforms.Conversion.MapValueToKey(
            outputColumnName: "LabelAsKey",
            inputColumnName: nameof(ModelInput.Label),
            keyOrdinality: ValueToKeyMappingEstimator.KeyOrdinality.ByValue);
        var labelMapper = labelMap.Fit(trainingView);
        var validationKeyed = labelMapper.Transform(validationView);

        var localDataRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YMH219",
            "ImageClassifier");
        var workspacePath = Path.Combine(localDataRoot, "training-workspace");
        Directory.CreateDirectory(workspacePath);

        var options = new ImageClassificationTrainer.Options
        {
            FeatureColumnName = nameof(ModelInput.Image),
            LabelColumnName = "LabelAsKey",
            Arch = ImageClassificationTrainer.Architecture.ResnetV2101,
            Epoch = 15,
            BatchSize = 10,
            LearningRate = 0.01f,
            ValidationSet = validationKeyed,
            TestOnTrainSet = false,
            WorkspacePath = workspacePath,
            MetricsCallback = metrics =>
            {
                if (metrics.Train is { } trainMetrics)
                {
                    progress?.Report(
                        $"Eğitim turu {trainMetrics.Epoch + 1}: %{trainMetrics.Accuracy * 100:0.0} doğruluk.");
                }
                else if (metrics.Bottleneck is not null)
                {
                    progress?.Report("Görseller önceden eğitilmiş ResNet ağıyla işleniyor...");
                }
            }
        };

        var pipeline = labelMap
            .Append(_mlContext.MulticlassClassification.Trainers.ImageClassification(options))
            .Append(_mlContext.Transforms.CopyColumns(
                outputColumnName: "PredictedLabelKey",
                inputColumnName: "PredictedLabel"))
            .Append(_mlContext.Transforms.Conversion.MapKeyToValue(
                outputColumnName: "PredictedLabel",
                inputColumnName: "PredictedLabelKey"));

        var model = pipeline.Fit(trainingView);
        progress?.Report("Ayrı test kümesinde ölçüm yapılıyor...");
        var testPredictions = model.Transform(testView);
        var metricsResult = _mlContext.MulticlassClassification.Evaluate(
            testPredictions,
            labelColumnName: "LabelAsKey",
            predictedLabelColumnName: "PredictedLabelKey");

        Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
        _mlContext.Model.Save(model, trainingView.Schema, modelPath);
        var engine = _mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);
        lock (_predictionLock)
        {
            _predictionEngine = engine;
        }

        progress?.Report("Model yerel kullanıcı klasörüne kaydedildi.");
        return new TrainingReport(
            metricsResult.MicroAccuracy,
            metricsResult.MacroAccuracy,
            metricsResult.LogLoss,
            trainingRows.Count,
            heldOutTestSet.Count,
            skippedImages);
    }

    private static ModelInput ToModelInput(DatasetImage row) =>
        new()
        {
            Image = row.Image,
            Label = row.Label
        };

    private static void ValidateClassCounts(
        IReadOnlyList<DatasetImage> trainingRows,
        IReadOnlyList<DatasetImage> testRows)
    {
        var missing = new List<string>();
        foreach (var (label, name) in new[]
                 {
                     (DatasetCatalog.CrackedLabel, "Çatlak"),
                     (DatasetCatalog.UncrackedLabel, "Sağlam")
                 })
        {
            if (trainingRows.Count(row => row.Label == label) < 10)
            {
                missing.Add($"eğitim kümesinde en az 10 “{name}” görseli");
            }

            if (testRows.Count(row => row.Label == label) < 1)
            {
                missing.Add($"test kümesinde en az 1 “{name}” görseli");
            }
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                "Model eğitilemedi. Eksik gereksinimler: " + string.Join(", ", missing) +
                ". Data/Training ve Data/Test klasörlerini kontrol edin.");
        }
    }

    private static void Shuffle<T>(IList<T> items, Random random)
    {
        for (var index = items.Count - 1; index > 0; index--)
        {
            var swapIndex = random.Next(index + 1);
            (items[index], items[swapIndex]) = (items[swapIndex], items[index]);
        }
    }

    private sealed class ModelInput
    {
        public byte[] Image { get; set; } = [];
        public string Label { get; set; } = DatasetCatalog.CrackedLabel;
    }

    private sealed class ModelOutput
    {
        [ColumnName("PredictedLabel")]
        public string PredictedLabel { get; set; } = string.Empty;

        [ColumnName("Score")]
        public float[] Score { get; set; } = [];
    }
}
