#if DEBUG || DINO_BOOK_DATABASE_PROBE
using System.Diagnostics;
using DinoReader.BookStorage;
using DinoReader.Core;
using BackgroundWork = Sirous.Reading.Application.BackgroundWork;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader.Testing;

/// <summary>
/// Slice 789 A1: the book-database probe. It makes the database in its own probe file (never the real path), writes <see cref="ProbeBookCount"/> invented books in one transaction, reads the shelf's columns,
/// deletes the file and gives one line: <c>HOOK book-database ok books=200 create=&lt;ms&gt; write=&lt;ms&gt; read=&lt;ms&gt; bytes=&lt;file size&gt;</c> or <c>HOOK book-database failed &lt;reason&gt;</c>.
/// Debug runs it through the shared dispatcher (<c>book-database</c>); a Release build made with <c>-p:DinoBookDatabaseProbe=true</c> (symbol <c>DINO_BOOK_DATABASE_PROBE</c>) runs it once, off the main thread,
/// shortly after start, and writes the line to logcat (tag <see cref="LogTag"/>), the system log (iOS) or <c>window-trace.log</c> (Windows). A normal Release build holds none of it.
/// </summary>
internal static class BookDatabaseProbe
{
	internal const string HookName = "book-database";
	internal const int ProbeBookCount = 200;
	internal const string LogTag = "DinoProbe";

	private const string FileName = "book-database-probe.db";
	private const int StartDelayMilliseconds = 5000;
	private const string Fa = "fa";
	private const string En = "en";
	private static readonly DateTimeOffset Epoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	/// <summary>Runs the probe on <paramref name="path"/> and returns its one outcome line (the file is deleted before it returns).</summary>
	internal static string Run(string path)
	{
		try
		{
			var clock = Stopwatch.StartNew();
			var database = new BookDatabase(path);
			database.Reset();
			database.Count(); // opens the file and makes the tables
			long create = clock.ElapsedMilliseconds;

			clock.Restart();
			database.Write(new BookListWrite(MakeBooks(), [], new BookListState(Epoch, [En, Fa]), ReplaceAll: true));
			long write = clock.ElapsedMilliseconds;

			clock.Restart();
			int read = database.ReadShelf(En).Count;
			long readMs = clock.ElapsedMilliseconds;
			long bytes = new FileInfo(path).Length;
			database.Reset();
			return read == ProbeBookCount
				? $"HOOK {HookName} ok books={read} create={create} write={write} read={readMs} bytes={bytes}"
				: $"HOOK {HookName} failed read {read} of {ProbeBookCount} books";
		}
		catch (Exception ex)
		{
			// no-fallback: a probe outcome; the fault becomes the line the PC reads
			return $"HOOK {HookName} failed {ex.GetType().Name}: {ex.Message.ReplaceLineEndings(" ")}";
		}
	}

	private static List<BookRow> MakeBooks() =>
		[.. Enumerable.Range(0, ProbeBookCount).Select(MakeBook)];

	private static BookRow MakeBook(int n) => new(
		$"probe-{n:D4}", En, Epoch.AddHours(n), n % 3, null, null, null, 1, 5, 12, 6,
		[new BookTextRow(En, $"Probe book {n}", "An invented description.", "Invented credits"), new BookTextRow(Fa, $"Probe {n}", null, null)],
		[new BookLinkRow(BookLinkKind.Author, $"author-{n % 20}"), new BookLinkRow(BookLinkKind.Theme, $"theme-{n % 7}")],
		[new BookFileRow(BookFileKind.Cover, string.Empty, Epoch.AddHours(n), 40_000, null), new BookFileRow(BookFileKind.Sound, En, Epoch.AddHours(n), 900_000, 4)]);

#if DINO_BOOK_DATABASE_PROBE && !DEBUG
	private static int _started;

	/// <summary>Release probe: once per process, off the main thread, a few seconds after start.</summary>
	internal static void StartOnce()
	{
		if (Interlocked.Exchange(ref _started, 1) == 0)
		{
			_ = BackgroundWork.Run(FallbackArea.Ui, RunAfterDelayAsync);
		}
	}

	private static async Task RunAfterDelayAsync()
	{
		await Task.Delay(StartDelayMilliseconds);
		string line = await Task.Run(() => Run(Path.Combine(FileSystem.AppDataDirectory, FileName))); // off the main thread whatever context the delay returned to
		WriteLine(line);
	}

	private static void WriteLine(string line)
	{
#if ANDROID
		Android.Util.Log.Info(LogTag, line);
#elif WINDOWS
		WindowTrace.Write(line);
#else
		Console.WriteLine(line); // iOS: the process's output is the system log, as TestHookLog.iOS does
#endif
	}
#endif

#if DEBUG
	/// <summary>The Debug hook's path: its own file in the app data folder.</summary>
	internal static string DebugPath => Path.Combine(FileSystem.AppDataDirectory, FileName);
#endif
}

#if DEBUG
internal static partial class DinoTestCommands
{
	/// <summary>Slice 789 A1: <c>book-database</c> runs the probe off the main thread and logs its line.</summary>
	internal static string StartBookDatabaseProbe()
	{
		_ = BackgroundWork.Run(FallbackArea.Ui, async () => Log((await Task.Run(() => BookDatabaseProbe.Run(BookDatabaseProbe.DebugPath))).Substring("HOOK ".Length)));
		return StartedOutcome;
	}
}
#endif
#endif
