using FluentAssertions;

namespace MyTemplaceX.Application.Tests.Services;

public class EmailTemplateBuilderTests
{
    [Fact]
    public void BuildBaseTemplate_WithContent_ReturnsValidHtmlDocument()
    {
        // Arrange
        string content = "<p>Test content</p>";

        // Act
        string result = EmailTemplateBuilder.BuildBaseTemplate(content);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().Contain("<!DOCTYPE html>");
        result.Should().Contain("<html lang=\"pt-BR\">");
        result.Should().Contain("<head>");
        result.Should().Contain("<body>");
        result.Should().Contain("<div class=\"container\">");
        result.Should().Contain(content);
    }

    [Fact]
    public void BuildBaseTemplate_WithTitle_IncludesTitle()
    {
        // Arrange
        string content = "<p>Test content</p>";
        string title = "My Email Title";

        // Act
        string result = EmailTemplateBuilder.BuildBaseTemplate(content, title);

        // Assert
        result.Should().Contain($"<title>{title}</title>");
    }

    [Fact]
    public void BuildBaseTemplate_WithoutTitle_UsesDefaultTitle()
    {
        // Arrange
        string content = "<p>Test content</p>";

        // Act
        string result = EmailTemplateBuilder.BuildBaseTemplate(content);

        // Assert
        result.Should().Contain("<title>Email</title>");
    }

    [Fact]
    public void BuildBaseTemplate_IncludesBaseStyles()
    {
        // Arrange
        string content = "<p>Test</p>";

        // Act
        string result = EmailTemplateBuilder.BuildBaseTemplate(content);

        // Assert
        result.Should().Contain("<style>");
        result.Should().Contain(".container");
        result.Should().Contain(".header");
        result.Should().Contain(".content");
        result.Should().Contain(".footer");
        result.Should().Contain(".button");
    }

    [Fact]
    public void BuildTaskNotificationTemplate_WithRequiredParameters_ReturnsValidHtml()
    {
        // Arrange
        string recipientName = "John Doe";
        string taskTitle = "Review Document";
        string workflowName = "Document Approval";
        string organizationSlug = "test-org";
        Guid workflowRunId = Guid.NewGuid();
        string dashboardUrl = "https://app.example.com";

        // Act
        string result = EmailTemplateBuilder.BuildTaskNotificationTemplate(
            recipientName,
            taskTitle,
            workflowName,
            organizationSlug,
            workflowRunId,
            dashboardUrl);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().Contain("<!DOCTYPE html>");
        result.Should().Contain("Nova Tarefa Atribuída");
        result.Should().Contain(recipientName);
        result.Should().Contain(taskTitle);
        result.Should().Contain(workflowName);
        result.Should().Contain("Ver Tarefa");
    }

    [Fact]
    public void BuildTaskNotificationTemplate_IncludesCorrectExecutionUrl()
    {
        // Arrange
        string organizationSlug = "test-org";
        Guid workflowRunId = Guid.NewGuid();
        string dashboardUrl = "https://app.example.com";

        // Act
        string result = EmailTemplateBuilder.BuildTaskNotificationTemplate(
            "User",
            "Task",
            "Workflow",
            organizationSlug,
            workflowRunId,
            dashboardUrl);

        // Assert
        string expectedUrl = $"{dashboardUrl}/organizations/{organizationSlug}/executions/{workflowRunId}";
        result.Should().Contain($"href=\"{expectedUrl}\"");
    }

    [Fact]
    public void BuildTaskNotificationTemplate_WithInstructions_IncludesInstructionsSection()
    {
        // Arrange
        string instructions = "Please review carefully and approve if correct.";

        // Act
        string result = EmailTemplateBuilder.BuildTaskNotificationTemplate(
            "User",
            "Task",
            "Workflow",
            "org",
            Guid.NewGuid(),
            "https://app.example.com",
            instructions);

        // Assert
        result.Should().Contain("Instruções:");
        result.Should().Contain(instructions);
        result.Should().Contain("class=\"instructions\"");
    }

    [Fact]
    public void BuildTaskNotificationTemplate_WithoutInstructions_DoesNotIncludeInstructionsSection()
    {
        // Arrange & Act
        string result = EmailTemplateBuilder.BuildTaskNotificationTemplate(
            "User",
            "Task",
            "Workflow",
            "org",
            Guid.NewGuid(),
            "https://app.example.com",
            null);

        // Assert
        result.Should().NotContain("Instruções:");
        result.Should().NotContain("class=\"instructions\"");
    }

    [Fact]
    public void BuildTaskNotificationTemplate_EscapesHtmlInRecipientName()
    {
        // Arrange
        string recipientName = "<script>alert('xss')</script>";

        // Act
        string result = EmailTemplateBuilder.BuildTaskNotificationTemplate(
            recipientName,
            "Task",
            "Workflow",
            "org",
            Guid.NewGuid(),
            "https://app.example.com");

        // Assert
        result.Should().NotContain("<script>");
        result.Should().Contain("&lt;script&gt;");
    }

    [Fact]
    public void BuildTaskNotificationTemplate_EscapesHtmlInTaskTitle()
    {
        // Arrange
        string taskTitle = "Task with \"quotes\" & ampersand";

        // Act
        string result = EmailTemplateBuilder.BuildTaskNotificationTemplate(
            "User",
            taskTitle,
            "Workflow",
            "org",
            Guid.NewGuid(),
            "https://app.example.com");

        // Assert
        result.Should().Contain("&amp;");
        result.Should().Contain("&quot;");
    }

    [Fact]
    public void BuildTaskNotificationTemplate_IncludesFooterWithAutoEmailDisclaimer()
    {
        // Act
        string result = EmailTemplateBuilder.BuildTaskNotificationTemplate(
            "User",
            "Task",
            "Workflow",
            "org",
            Guid.NewGuid(),
            "https://app.example.com");

        // Assert
        result.Should().Contain("class=\"footer\"");
        result.Should().Contain("e-mail automático");
        result.Should().Contain("não responda a este e-mail");
    }
}
