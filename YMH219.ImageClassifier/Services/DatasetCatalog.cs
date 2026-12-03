using YMH219.ImageClassifier.Models;

namespace YMH219.ImageClassifier.Services;

public sealed class DatasetCatalog
{
    public const string CrackedLabel = "00_Cracked";
    public const string UncrackedLabel = "01_Uncracked";

    private static readonly (string Folder, string Label, string DisplayName)[] ClassDefinitions =
    [
        ("Cracked", CrackedLabel, "Çatlak"),
        ("Uncracked", UncrackedLabel, "Sağlam")
    ];

    public DatasetInventory GetInventory(string datasetRoot)
    {
        var counts = ClassDefinitions
            .Select(definition => new DatasetClassCount(
                definition.DisplayName,
                CountImages(Path.Combine(datasetRoot, "Training", definition.Folder)),
                CountImages(Path.Combine(datasetRoot, "Test", definition.Folder))))
            .ToArray();

        return new DatasetInventory(
            counts,
            counts.Sum(count => count.TrainingCount),
            counts.Sum(count => count.TestCount));
    }

    public IReadOnlyList<DatasetImage> LoadSplit(string datasetRoot, string splitName, Action<string>? invalidImageNotice = null)
    {
        var result = new List<DatasetImage>();
        foreach (var definition in ClassDefinitions)
        {
            var folder = Path.Combine(datasetRoot, splitName, definition.Folder);
            if (!Directory.Exists(folder))
            {
                continue;
            }

            foreach (var path in Directory.EnumerateFiles(folder)
                         .Where(ImageFileHelper.IsSupported)
                         .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                if (ImageFileHelper.TryReadValidated(path, out var imageBytes))
                {
                    result.Add(new DatasetImage(imageBytes, definition.Label, definition.DisplayName));
                }
                else
                {
                    invalidImageNotice?.Invoke(Path.GetFileName(path));
                }
            }
        }

        return result;
    }

    public IReadOnlyList<string> GetImagePaths(string datasetRoot, string splitName)
    {
        var paths = new List<string>();
        foreach (var definition in ClassDefinitions)
        {
            var folder = Path.Combine(datasetRoot, splitName, definition.Folder);
            if (Directory.Exists(folder))
            {
                paths.AddRange(Directory.EnumerateFiles(folder)
                    .Where(ImageFileHelper.IsSupported)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase));
            }
        }

        return paths;
    }

    public static string ToDisplayName(string modelLabel) =>
        modelLabel switch
        {
            CrackedLabel => "Çatlak",
            UncrackedLabel => "Sağlam",
            _ => "Bilinmeyen sınıf"
        };

    private static int CountImages(string folder) =>
        Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder).Count(ImageFileHelper.IsSupported)
            : 0;
}

public sealed record DatasetImage(byte[] Image, string Label, string DisplayName);
