using Markdig;
using Markdig.Parsers.Inlines;
using Microsoft.AspNetCore.Html;

namespace eLearning.Services;

public static class LessonText
{
    private static readonly MarkdownPipeline Pipeline = Build();

    private static MarkdownPipeline Build()
    {
        var builder = new MarkdownPipelineBuilder().DisableHtml();
        // Resources use separate validated fields. Content has no embedded links or images.
        builder.InlineParsers.TryRemove<LinkInlineParser>();
        builder.InlineParsers.TryRemove<AutolinkInlineParser>();
        return builder.Build();
    }

    public static HtmlString Render(string? source) => new(Markdown.ToHtml(source ?? "", Pipeline));
}
