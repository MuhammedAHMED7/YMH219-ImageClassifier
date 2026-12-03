namespace YMH219.ImageClassifier.Models;

public sealed record ClassScore(string Name, float Probability);

public sealed record ImagePredictionResult(
    string PredictedClass,
    float Confidence,
    IReadOnlyList<ClassScore> Scores);

public sealed record TrainingReport(
    double Accuracy,
    double MacroAccuracy,
    double LogLoss,
    int TrainingImageCount,
    int TestImageCount,
    int SkippedImageCount);

public sealed record DatasetClassCount(
    string Name,
    int TrainingCount,
    int TestCount);

public sealed record DatasetInventory(
    IReadOnlyList<DatasetClassCount> Classes,
    int TrainingTotal,
    int TestTotal);
