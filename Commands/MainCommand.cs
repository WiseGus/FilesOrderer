namespace FilesOrderer.Commands;

using System.ComponentModel.DataAnnotations;
using FilesOrderer.Interfaces;
using FilesOrderer.Model;
using McMaster.Extensions.CommandLineUtils;
using Microsoft.Extensions.Logging;

[HelpOption]
class MainCommand
{
    protected readonly ILogger<MainCommand> Logger;
    protected readonly IConsole Console;
    protected readonly IFileMover FileMover;

    [Argument(0, "SourceFolderPath", "The path to the source directory you want to scan")]
    [Required]
    public string SourceFolderPath { get; set; }

    [Argument(1, "TargetFolderPath", "The path to the target directory you want to move/copy files to")]
    public string? TargetFolderPath { get; set; }

    [Option(CommandOptionType.SingleValue, ShortName = "t", LongName = "template", Description = "The template folder output. Supports date formats. Defaults to: {yyyy}/{yyyy}_{MM}", ShowInHelpText = true)]
    public string? TargetFolderTemplate { get; set; }

    [Option(CommandOptionType.MultipleValue, ShortName = "f", LongName = "filetype", Description = "The file type to include in scan ex: jpg. Can be used multiple times", ShowInHelpText = true)]
    public string[] FileTypes { get; set; }

    [Option(CommandOptionType.NoValue, ShortName = "c", LongName = "copy", Description = "Copy files instead of moving them", ShowInHelpText = true)]
    public bool CopyFiles { get; set; }

    [Option(CommandOptionType.SingleValue, ShortName = "l", LongName = "filelog", Description = "Log to file path", ShowInHelpText = true)]
    public string? LogToFile { get; set; }

    public MainCommand(ILogger<MainCommand> logger, IConsole console, IFileMover fileMover)
    {
        Logger = logger;
        Console = console;
        FileMover = fileMover;
    }

    protected async Task<int> OnExecute(CommandLineApplication app, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(TargetFolderPath))
        {
            TargetFolderPath = SourceFolderPath;
        }
        if (FileTypes is null)
        {
            FileTypes = new string[0];
        }
        else
        {
            for (int i = 0; i < FileTypes.Length; i++)
            {
                if (FileTypes[i][0] != '.')
                {
                    FileTypes[i] = $".{FileTypes[i]}";
                }
            }
        }
        if (string.IsNullOrEmpty(TargetFolderTemplate))
        {
            TargetFolderTemplate = "{yyyy}/{yyyy}_{MM}";
        }
        if (TargetFolderTemplate.Any(c => Path.GetInvalidPathChars().Contains(c)))
        {
            Logger.LogError("Invalid characters in template");
            return 1;
        }

        FileMover.ExecutionArgs = new FileMoverArgs
        {
            SourceDirectory = SourceFolderPath,
            TargetDirectory = TargetFolderPath,
            TargetFolderTemplate = TargetFolderTemplate,
            FileTypes = FileTypes,
            CopyFiles = CopyFiles,
            LogToFile = LogToFile
        };

        var res = await FileMover.ExecuteAsync(cancellationToken);

        return 0;
    }
}