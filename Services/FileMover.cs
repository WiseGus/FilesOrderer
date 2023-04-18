namespace FilesOrderer.Services;

using FilesOrderer.Interfaces;
using FilesOrderer.Model;
using MetadataExtractor;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Directory = System.IO.Directory;

public class FileMover : IFileMover
{
    public FileMoverArgs ExecutionArgs { get; set; }

    private ILogger _logger;
    private readonly ILoggerFactory _loggerFactory;

    public FileMover(ILoggerFactory loggerFactory)
    {
        this._loggerFactory = loggerFactory;
    }

    public async Task<FileMoverResults> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        _logger = _loggerFactory.CreateLogger<FileMover>();

        string errorMessage;
        if (ExecutionArgs is null)
        {
            errorMessage = "Invalid args";
            _logger.LogError(errorMessage);
            throw new ArgumentException(errorMessage);
        }

        if (!Directory.Exists(ExecutionArgs.SourceDirectory))
        {
            errorMessage = "Invalid Source directory";
            _logger.LogError(errorMessage);
            throw new ArgumentException(errorMessage, nameof(ExecutionArgs.SourceDirectory));
        }

        if (IsFolderInsideAnother(ExecutionArgs.SourceDirectory, ExecutionArgs.TargetDirectory))
        {
            errorMessage = "Target directory must not be inside Source directory";
            _logger.LogError(errorMessage);
            throw new ArgumentException(errorMessage, nameof(ExecutionArgs.TargetDirectory));
        }

        return await ExecuteInternalAsync(cancellationToken);

        bool IsFolderInsideAnother(string parentFolderPath, string childFolderPath)
        {
            DirectoryInfo parentDirectory = new DirectoryInfo(parentFolderPath);
            DirectoryInfo childDirectory = new DirectoryInfo(childFolderPath);

            while (childDirectory.Parent != null)
            {
                if (childDirectory.Parent.FullName == parentDirectory.FullName)
                {
                    return true;
                }

                childDirectory = childDirectory.Parent;
            }

            return false;
        }
    }

    private async Task<FileMoverResults> ExecuteInternalAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var duplicateFilesPath = Path.Combine(new DirectoryInfo(ExecutionArgs.TargetDirectory).FullName, "__DUPLICATE_FILES__");
            Directory.CreateDirectory(duplicateFilesPath);

            _logger.LogInformation($"==================== New operation =====================");
            _logger.LogInformation($"==================== {DateTime.Now} ====================");
            _logger.LogInformation($"[Source directory]: {ExecutionArgs.SourceDirectory}");
            _logger.LogInformation($"[Target directory]: {ExecutionArgs.TargetDirectory}");
            _logger.LogInformation($"[Duplicate files directory]: {duplicateFilesPath}");
            _logger.LogInformation($"[CopyFiles]: {ExecutionArgs.CopyFiles}");
            _logger.LogInformation($"[FileTypes]: {(string.Join(",", ExecutionArgs.FileTypes))}");
            _logger.LogInformation("Starting operation in 10''");
            await Task.Delay(10000);

            var results = new FileMoverResults();

            foreach (var fileInfo in GetFiles())
            {
                var fileLog = ProcessFile(fileInfo, duplicateFilesPath);
                results.Results.Add(fileLog);
            }

            return results;
        }
        finally
        {
            _logger.LogInformation($"================= Completed operation ===================");
        }
    }

    private IEnumerable<FileMoveInfo> GetFiles()
    {
        var query = Directory.EnumerateFiles(ExecutionArgs.SourceDirectory, "*.*", SearchOption.AllDirectories).AsQueryable();

        if (ExecutionArgs.FileTypes.Any())
        {
            query = query.Where(s => ExecutionArgs.FileTypes.Any(ext => ext.ToLower() == Path.GetExtension(s).ToLower()));
        }

        return query
            .AsEnumerable()
            .Select(file =>
            {
                var result = new FileMoveInfo { File = file };

                IEnumerable<MetadataExtractor.Directory> directories;
                DateTime date = DateTime.MinValue;

                try
                {
                    directories = ImageMetadataReader.ReadMetadata(file);

                    var exifSubDirectory = directories.OfType<MetadataExtractor.Formats.Exif.ExifSubIfdDirectory>().FirstOrDefault();
                    exifSubDirectory?.TryGetDateTime(MetadataExtractor.Formats.Exif.ExifDirectoryBase.TagDateTimeOriginal, out date);

                    if (date == DateTime.MinValue)
                    {
                        var fileTypeDirectory = directories.OfType<MetadataExtractor.Formats.FileSystem.FileMetadataDirectory>().FirstOrDefault();
                        date = fileTypeDirectory?.GetDateTime(MetadataExtractor.Formats.FileSystem.FileMetadataDirectory.TagFileModifiedDate) ?? DateTime.MinValue;
                    }

                    result.Date = date;
                }
                catch (Exception ex)
                {
                    result.Error = ex.Message;
                    _logger.LogError($"Cannot extract date for file '{file}': {result.Error}");
                }

                return result;
            });
    }

    private FileMoveLog ProcessFile(FileMoveInfo fileMoveInfo, string duplicateFilesPath)
    {
        var dirPath = ProcessDirectoryPath(fileMoveInfo);

        var fileName = new FileInfo(fileMoveInfo.File).Name;

        var res = new FileMoveLog
        {
            File = fileMoveInfo.File,
            Date = fileMoveInfo.Date,
            OutputPath = Path.Combine(dirPath, fileName),
            Success = string.IsNullOrWhiteSpace(fileMoveInfo.Error),
            Error = fileMoveInfo.Error
        };

        dirPath = Path.Combine(ExecutionArgs.TargetDirectory, dirPath);
        var dirInfo = Directory.CreateDirectory(dirPath);
        string destinationPath = Path.Combine(dirInfo.FullName, fileName);

        try
        {
            if (File.Exists(destinationPath) &&
                new FileInfo(destinationPath).Length == new FileInfo(fileMoveInfo.File).Length) // File already exists
            {
                _logger.LogInformation($"[SKIP] '{fileMoveInfo.File}'");
                return res;
            }

            if (ExecutionArgs.CopyFiles)
            {
                File.Copy(fileMoveInfo.File, destinationPath);
                _logger.LogInformation($"[COPY] '{fileMoveInfo.File}' => {destinationPath}");
            }
            else
            {
                File.Move(fileMoveInfo.File, destinationPath);
                _logger.LogInformation($"[MOVE] '{fileMoveInfo.File}' => {destinationPath}");
            }
        }
        catch
        {
            destinationPath = Path.Combine(duplicateFilesPath, fileName);

            if (File.Exists(destinationPath))
            {
                return res;
            }

            res.OutputPath = destinationPath;

            try
            {
                if (ExecutionArgs.CopyFiles)
                {
                    File.Copy(fileMoveInfo.File, destinationPath);
                    _logger.LogInformation($"[COPY] '{fileMoveInfo.File}' => {destinationPath}");
                }
                else
                {
                    File.Move(fileMoveInfo.File, destinationPath);
                    _logger.LogInformation($"[MOVE] '{fileMoveInfo.File}' => {destinationPath}");
                }
            }
            catch (Exception ex)
            {
                res.Error = ex.Message;
                res.Success = false;
                _logger.LogError($"Error for file '{res.File}': {res.Error}");
            }
        }

        return res;
    }

    private string ProcessDirectoryPath(FileMoveInfo fileMoveInfo)
    {
        var directories = ExecutionArgs.TargetFolderTemplate.Split("/");

        for (int i = 0; i < directories.Length; i++)
        {
            var finalDirectory = string.Empty;
            var charIndex = 0;
            while (charIndex < directories[i].Length)
            {
                if (directories[i][charIndex] == '{')
                {
                    var end = directories[i].IndexOf('}', charIndex);
                    var format = directories[i].Substring(charIndex + 1, end - charIndex - 1);
                    finalDirectory += fileMoveInfo.Date.ToString(format);
                    charIndex = end;
                }
                else
                {
                    finalDirectory += directories[i][charIndex];
                }
                charIndex++;
            }

            directories[i] = finalDirectory;
        }

        return Path.Combine(directories);
    }
}