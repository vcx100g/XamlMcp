using Microsoft.Extensions.Configuration;
using XamlMcp.Server.Cli;
using Xunit;

namespace XamlMcp.Tests.Cli;

public sealed class McpHostRunnerTests
{
    [Fact]
    public void Host_DoesNotWatchTheWorkingDirectory()
    {
        var builder = McpHostRunner.CreateBuilder([]);

        var files = ((IConfigurationBuilder)builder.Configuration).Sources
            .OfType<FileConfigurationSource>()
            .ToArray();
        Assert.NotEmpty(files);
        Assert.All(files, source => Assert.False(source.ReloadOnChange, source.Path));
    }
}
