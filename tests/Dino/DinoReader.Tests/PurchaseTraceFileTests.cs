using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 567: the Windows sink that <c>PurchaseTrace.Line</c> calls keeps the purchase lines in a small file.</summary>
public class PurchaseTraceFileTests : IDisposable
{
	private readonly string dir = Path.Combine(Path.GetTempPath(), "purchase-trace-" + Guid.NewGuid().ToString("N"));

	public PurchaseTraceFileTests() => Directory.CreateDirectory(dir);

	public void Dispose() => Directory.Delete(dir, true);

	[Fact]
	public void Write_AppendsTheLineToThePurchaseTraceFile()
	{
		PurchaseTraceFile.Write(() => dir, "[Purchases] product details: hresult=0 got=2 priced=2");

		string text = File.ReadAllText(Path.Combine(dir, PurchaseTraceFile.FileName));
		Assert.Contains("[Purchases] product details: hresult=0 got=2 priced=2", text);
	}

	[Fact]
	public void Line_TheCallPurchaseTraceLineMakesLandsInTheFileWithItsTag()
	{
		PurchaseTraceFile.Line(() => dir, "[Purchases]", "restore: hresult=0");

		string text = File.ReadAllText(Path.Combine(dir, PurchaseTraceFile.FileName));
		Assert.Contains("[Purchases] restore: hresult=0", text);
	}

	[Fact]
	public void Line_NeverThrowsWhenTheFolderLookupThrows()
	{
		PurchaseTraceFile.Line(() => throw new InvalidOperationException("no app data"), "[Purchases]", "x");
	}

	[Fact]
	public void Write_KeepsOnlyTheLastLinesOfAnOldFile()
	{
		string path = Path.Combine(dir, PurchaseTraceFile.FileName);
		File.WriteAllLines(path, Enumerable.Range(0, PurchaseTraceFile.MaxLines + 50).Select(i => $"old {i}"));

		PurchaseTraceFile.Write(() => dir, "new");

		string[] lines = File.ReadAllLines(path);
		Assert.Equal(PurchaseTraceFile.MaxLines + 1, lines.Length);
		Assert.Equal("old 50", lines[0]);
		Assert.EndsWith("new", lines[^1]);
	}

	[Fact]
	public void Write_NeverThrowsWhenTheFolderIsMissing()
	{
		PurchaseTraceFile.Write(() => Path.Combine(dir, "missing", "deeper"), "x");
	}
}
