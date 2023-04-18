namespace FilesOrderer.Model;

using System.ComponentModel.DataAnnotations;

public class FileMoverArgs
{
    [Required]
    public string SourceDirectory { get; set; } = null!;
    [Required]
    public string TargetDirectory { get; set; } = null!;
    public string TargetFolderTemplate { get; set; } = null!;
    public string[] FileTypes { get; set; } = null!;
    public bool CopyFiles { get; set; }
    public string? LogToFile { get; set; }
}
