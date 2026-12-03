using System.Drawing;

namespace YMH219.ImageClassifier.Services;

internal static class ImageFileHelper
{
    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".bmp"
        };

    public static bool IsSupported(string path) =>
        SupportedExtensions.Contains(Path.GetExtension(path));

    public static byte[] ReadValidated(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Seçilen görsel bulunamadı.", path);
        }

        if (!IsSupported(path))
        {
            throw new InvalidDataException("Yalnızca JPG, PNG ve BMP görselleri kullanılabilir.");
        }

        try
        {
            using var stream = File.OpenRead(path);
            using var image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            if (image.Width < 1 || image.Height < 1)
            {
                throw new InvalidDataException("Görselin boyutları geçerli değil.");
            }

            return File.ReadAllBytes(path);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException("Dosya geçerli bir görsel değil veya dosya bozulmuş.", exception);
        }
        catch (OutOfMemoryException exception)
        {
            throw new InvalidDataException("Görsel açılamadı. Dosya bozuk ya da desteklenmeyen bir biçimde olabilir.", exception);
        }
        catch (System.Runtime.InteropServices.ExternalException exception)
        {
            throw new InvalidDataException("Görsel okunamadı. Dosya bozuk olabilir.", exception);
        }
    }

    public static bool TryReadValidated(string path, out byte[] bytes)
    {
        try
        {
            bytes = ReadValidated(path);
            return true;
        }
        catch (IOException)
        {
            bytes = [];
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            bytes = [];
            return false;
        }
        catch (InvalidDataException)
        {
            bytes = [];
            return false;
        }
    }
}
