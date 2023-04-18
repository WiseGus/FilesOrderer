namespace FilesOrderer.Interfaces;

using System.Collections.Generic;
using FilesOrderer.Model;

public interface IFileMoveResult
{
    public IEnumerable<FileMoveInfo> Results { get; set; }
}