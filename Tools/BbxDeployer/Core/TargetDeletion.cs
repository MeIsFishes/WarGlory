namespace BbxDeployer.Core;

public sealed class TargetDeletion
{
    public required string SyncItemName { get; init; }

    public required PathBaseKind TargetBase { get; init; }

    public required string TargetRelativePath { get; init; }

    public bool IsDirectory { get; init; }

    public long Length { get; init; }
}
