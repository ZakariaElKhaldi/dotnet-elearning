using eLearning.Data;
using eLearning.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace eLearning.Services;

public enum MediaKind { Cover, Video, Document }

public class CourseMedia(ApplicationDbContext db)
{
    public async Task<string?> StoreAsync(IFormFile? file, MediaKind kind, ModelStateDictionary errors)
    {
        if (file == null) return null;
        var limit = kind == MediaKind.Video ? 20 : 4;
        if (file.Length == 0 || file.Length > limit * 1024 * 1024)
        {
            errors.AddModelError("", $"{kind} must be between 1 byte and {limit} MB.");
            return null;
        }
        using var stream = new MemoryStream((int)file.Length);
        await file.CopyToAsync(stream);
        var bytes = stream.ToArray();
        var type = Detect(bytes, kind);
        if (type == null)
        {
            errors.AddModelError("", $"Unsupported {kind.ToString().ToLowerInvariant()} file.");
            return null;
        }
        var upload = new Upload { ContentType = type, Bytes = bytes };
        db.Uploads.Add(upload);
        return "/Media/Read/" + upload.Id;
    }

    private static string? Detect(ReadOnlySpan<byte> bytes, MediaKind kind) => kind switch
    {
        MediaKind.Cover when bytes.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) => "image/png",
        MediaKind.Cover when bytes.StartsWith(new byte[] { 255, 216, 255 }) => "image/jpeg",
        MediaKind.Document when bytes.StartsWith("%PDF-"u8) => "application/pdf",
        MediaKind.Video when bytes.Length >= 12 && bytes.Slice(4, 4).SequenceEqual("ftyp"u8) => "video/mp4",
        _ => null
    };
}
