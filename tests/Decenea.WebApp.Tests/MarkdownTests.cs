using Decenea.WebApp.Components.Markdown;

namespace Decenea.WebApp.Tests;

public sealed class MarkdownTests
{
    private const string ApiOrigin = "http://api.test";

    [Fact]
    public void Markdown_is_rendered()
    {
        var html = MarkdownView.ToHtml("**Bold** and *italic*\n\n- one\n- two", ApiOrigin);

        html.ShouldContain("<strong>Bold</strong>");
        html.ShouldContain("<em>italic</em>");
        html.ShouldContain("<li>one</li>");
    }

    [Fact]
    public void Raw_html_and_scripts_are_not_rendered()
    {
        var html = MarkdownView.ToHtml("<script>alert(1)</script><img src=x onerror=alert(1)>", ApiOrigin);

        html.ShouldNotContain("<script>");
        html.ShouldNotContain("<img");
        html.ShouldContain("&lt;script&gt;");
    }

    [Fact]
    public void Uploaded_images_point_at_the_api()
    {
        var html = MarkdownView.ToHtml("![map](/api/media/01abc)", ApiOrigin);

        html.ShouldContain("src=\"http://api.test/api/media/01abc\"");
        html.ShouldContain("alt=\"map\"");
    }
}
