using eLearning.Models;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace eLearning.Services;

public sealed class CertificateFont(string root) : IFontResolver
{
    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) =>
        new(italic ? "italic" : "regular");
    public byte[] GetFont(string faceName) =>
        File.ReadAllBytes(Path.Combine(root, "fonts", $"fraunces-{faceName}.ttf"));
}

public static class CertificatePdf
{
    public static byte[] Create(Certificate certificate)
    {
        using var document = new PdfDocument();
        var page = document.AddPage();
        page.Width = XUnit.FromPoint(842);
        page.Height = XUnit.FromPoint(595);
        using (var canvas = XGraphics.FromPdfPage(page))
        {
            var pine = new XSolidBrush(XColor.FromArgb(16, 63, 54));
            var orange = new XSolidBrush(XColor.FromArgb(182, 64, 28));
            canvas.DrawRectangle(new XSolidBrush(XColor.FromArgb(255, 251, 241)), 0, 0, 842, 595);
            canvas.DrawRectangle(new XPen(pine.Color, 2), 22, 22, 798, 551);
            canvas.DrawEllipse(orange, 406, 60, 30, 30);

            void Line(string text, double y, int size, bool italic = false)
            {
                XFont font;
                do
                {
                    font = new XFont("Fraunces", size--, italic ? XFontStyleEx.Italic : XFontStyleEx.Regular);
                } while (size >= 5 && canvas.MeasureString(text, font).Width > 730);
                canvas.DrawString(text, font, italic ? orange : pine, new XRect(40, y, 762, 64), XStringFormats.Center);
            }

            Line("eLearning", 76, 18);
            Line("Certificate of completion", 141, 36);
            Line($"{certificate.User.FirstName} {certificate.User.LastName}", 218, 52, true);
            Line("completed all required activities in", 280, 17);
            Line(certificate.Course.Title, 334, 32);
            Line(certificate.IssuedAt.ToString("dd MMMM yyyy"), 423, 15);
            Line(certificate.CertificateCode.ToString(), 464, 12);
        }
        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }
}
