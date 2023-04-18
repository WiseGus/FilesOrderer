namespace FilesOrderer.Model;

public class FileMoveLog : FileMoveInfo
{
    public bool Success { get; set; }
    public string OutputPath { get; set; }
    public string ResultMessage { get; set; }
}