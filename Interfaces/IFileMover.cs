namespace FilesOrderer.Interfaces;

using System.Threading;
using System.Threading.Tasks;
using FilesOrderer.Model;

public interface IFileMover
{
    FileMoverArgs ExecutionArgs { get; set; }
    Task<FileMoverResults> ExecuteAsync(CancellationToken token = default);
}