using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 840 C: <c>check-schema --exact</c> fails a pack record that is not what <c>build-audio</c> would write.</summary>
public sealed class CheckSchemaExactTests
{
    private const string Hash = "abc";
    private const long Bytes = 1234;

    private static AudioPackRecord Record(params int[] older) => new(3, Hash, Bytes, Schema: new BookSchema(4, older));

    [Fact]
    public void ARecordListing_2_3_WhereTheProbeFinds_1_2_3_IsNotExact()
    {
        Assert.False(CheckSchema.ListedAsWritten(Record(2, 3), new BookSchema(4, [1, 2, 3])));
    }

    [Fact]
    public void ARecordListingWhatTheProbeFindsIsExact()
    {
        Assert.True(CheckSchema.ListedAsWritten(Record(1, 2, 3), new BookSchema(4, [1, 2, 3])));
    }

    [Fact]
    public void ARecordWithNoFieldsIsNotExactWhenTheProbeFindsSome()
    {
        Assert.False(CheckSchema.ListedAsWritten(new AudioPackRecord(3, Hash, Bytes), new BookSchema(4, [1])));
    }

    [Fact]
    public void ListingTwiceGivesTheSameRecord()
    {
        AudioPackRecord once = new AudioPackRecord(3, Hash, Bytes).Listed(new BookSchema(4, [1, 2, 3]));
        Assert.True(CheckSchema.ListedAsWritten(once, new BookSchema(4, [1, 2, 3])));
    }
}
