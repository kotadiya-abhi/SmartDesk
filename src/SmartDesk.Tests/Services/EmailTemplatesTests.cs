using FluentAssertions;
using SmartDesk.Infrastructure.Services;

namespace SmartDesk.Tests.Services;

public class EmailTemplatesTests
{
    [Fact]
    public void NewComment_EscapesTextTypedByUsers()
    {
        var html = EmailTemplates.NewComment(
            "Ann", "Bob", "<b>title</b>", "<a href=\"http://bad.example\">click</a>", Guid.NewGuid());

        html.Should().NotContain("<b>title</b>").And.NotContain("<a href=\"http://bad.example\"");
        html.Should().Contain("&lt;b&gt;title&lt;/b&gt;");
    }
}
