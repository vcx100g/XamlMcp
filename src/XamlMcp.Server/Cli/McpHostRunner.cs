using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using XamlMcp.Driver.Contracts;
using XamlMcp.Server.Android;
using XamlMcp.Server.Catalog;
using XamlMcp.Server.Tools;

namespace XamlMcp.Server.Cli;

internal sealed class McpHostRunner(string version) : ICommandHandler
{
    public async Task<int> RunAsync(
        string[] args,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken)
    {
        var driverHost = DriverHostFactory.Create(
            DriverHostFactory.ParseEnableDriver(args),
            DriverHostFactory.ParseFileRoots(args));
        var androidOptions = AndroidServerOptions.Parse(args);

        var builder = CreateBuilder(args);
        builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        builder.Services.AddSingleton<IDriverHost>(driverHost);
        builder.Services.AddSingleton<AgentSession>(_ =>
        {
            var sources = new List<IAgentCatalogSource>
            {
                new DesktopDiscoveryCatalogSource(directoryOverride: null),
            };
            if (androidOptions.Enabled)
            {
                sources.Add(new AndroidAdbCatalogSource(new AdbClient(), androidOptions));
            }
            return new AgentSession(new CompositeAgentCatalog(sources), driverHost);
        });
        var mcp = builder.Services
            .AddMcpServer(options => options.ServerInfo = new Implementation
            {
                Name = "XamlMcp",
                Version = version,
            })
            .WithStdioServerTransport()
            .WithTools<AppTools>()
            .WithTools<InspectionTools>()
            .WithTools<InteractionTools>();

        if (driverHost.Enabled)
        {
            mcp.WithTools<DriverTools>();
        }

        await builder.Build().RunAsync(cancellationToken).ConfigureAwait(false);
        return ExitCodes.Success;
    }

    /// <summary>
    /// The default host with configuration reload off. Reload watches the whole tree under the working directory,
    /// which an MCP client sets to the user's workspace: every build there then costs CPU in every idle server.
    /// </summary>
    internal static HostApplicationBuilder CreateBuilder(string[] args)
    {
        var configuration = new ConfigurationManager();
        configuration.AddInMemoryCollection([new("hostBuilder:reloadConfigOnChange", "false")]);
        return Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            Configuration = configuration,
        });
    }
}
