namespace FilesOrderer;

using System;
using FilesOrderer.Commands;
using FilesOrderer.Interfaces;
using FilesOrderer.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Extensions.Logging;

internal class Program
{
    private static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File(Path.Combine(Directory.GetCurrentDirectory(), "FilesOrderer.log"))
            .CreateLogger();

        var builder = new HostBuilder()
            .ConfigureServices((hostContext, services) =>
            {
                services.AddLogging(config =>
                {
                    config.ClearProviders();
                    config.AddProvider(new SerilogLoggerProvider(Log.Logger));
                });

                services.AddScoped<IFileMover, FileMover>();
            });

        try
        {
            return await builder.RunCommandLineApplicationAsync<MainCommand>(args);
            //     new[] {
            //     """C:\Users\k.sofos\_Demo\Screenshots""",
            //     """C:\Users\k.sofos\_Demo\_Target""",
            //     "-c",
            //     "-f",
            //     ".png",
            //     "-t",
            //     "_PICS_/year{yy}/{MM}/{dd}",
            //     "-l",
            //     """C:\Users\k.sofos\_Demo\_Target""",
            // });
        }
        catch (Exception ex)
        {
            Log.Logger.Fatal(ex.Message);
            return 1;
        }
    }
}