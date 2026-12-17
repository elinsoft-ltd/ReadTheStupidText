namespace DinoReader.Tests;

/// <summary>Slice 648: <c>StoreBuilder.OutputFolder</c> is one static, so the classes that point it at a temp folder run one after another.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class StoreOutputFolderCollection
{
    public const string Name = "StoreOutputFolder";
}
