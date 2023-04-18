namespace FilesOrderer.Interfaces;

using FilesOrderer.Model;

public interface IExecutionArgs
{
    FileMoverArgs ExecutionArgs { get; set; }
}