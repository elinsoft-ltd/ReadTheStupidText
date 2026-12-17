using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 656a: the per-track list that replaces the whole-pack zip for new apps.</summary>
public class MusicTrackListTests
{
	private const string ListUrl = "https://github.com/o/r/releases/download/packs-14/dino-music-tracks-2.json";

	private const string Json = """
		{"id":"dino-music-tracks","kind":"music","version":"2","defaultLoudness":0.45,"credits":["c1"],
		 "tracks":[
		  {"id":"dunes","title":"Dunes","author":"A","file":"dino-music-dunes-abcdef01.m4a","seconds":200,"sha256":"aa","sizeBytes":3000000,"order":1},
		  {"id":"moon","title":"Moon","author":"B","file":"dino-music-moon-12345678.m4a","seconds":180,"sha256":"bb","sizeBytes":2000000,"order":2}],
		 "licences":[]}
		""";

	[Fact]
	public void Each_track_gets_a_url_from_the_release_base_and_its_file_and_keeps_its_size()
	{
		MusicTrackList? list = MusicTrackList.Parse(Json, ListUrl);

		Assert.NotNull(list);
		Assert.Equal("2", list.Version);
		Assert.Equal(0.45, list.DefaultLoudness);
		Assert.Equal(["c1"], list.Credits);
		Assert.Equal(["dunes", "moon"], list.DefaultOrder);
		MusicListedTrack dunes = list.Tracks[0];
		Assert.Equal("https://github.com/o/r/releases/download/packs-14/dino-music-dunes-abcdef01.m4a", dunes.Url);
		Assert.Equal(3_000_000, dunes.SizeBytes);
		Assert.Equal("aa", dunes.Sha256);
		Assert.Equal(new MusicTrack("dunes", "Dunes", "A", "dino-music-dunes-abcdef01.m4a", 200, "aa", 1), dunes.ToTrack());
	}

	[Theory]
	[InlineData("../x.m4a")]
	[InlineData("a/b.m4a")]
	[InlineData("a\\b.m4a")]
	[InlineData(".hidden.m4a")]
	[InlineData("")]
	public void A_track_whose_file_is_not_a_plain_name_is_left_out(string file)
	{
		string json = $$"""{"tracks":[{"id":"x","file":"{{file.Replace("\\", "\\\\")}}","sha256":"aa","sizeBytes":5},{"id":"ok","file":"ok.m4a","sha256":"bb","sizeBytes":5}]}""";

		MusicTrackList? list = MusicTrackList.Parse(json, ListUrl);

		Assert.Equal(["ok"], list!.Tracks.Select(t => t.Id));
	}

	[Theory]
	[InlineData("""{"tracks":[{"id":"x","file":"x.m4a","sizeBytes":5}]}""")]
	[InlineData("""{"tracks":[{"id":"x","file":"x.m4a","sha256":"aa"}]}""")]
	[InlineData("""{"tracks":[]}""")]
	[InlineData("""{"id":"dino-music"}""")]
	[InlineData("[1]")]
	[InlineData("garbage")]
	public void A_list_with_no_usable_track_reads_as_none(string json) => Assert.Null(MusicTrackList.Parse(json, ListUrl));

	[Theory]
	[InlineData("http://github.com/o/r/releases/download/packs-14/l.json")]
	[InlineData("not a url")]
	public void A_list_url_that_is_not_https_reads_as_none(string url) => Assert.Null(MusicTrackList.Parse(Json, url));

	[Fact]
	public void The_catalog_finds_the_track_list_by_its_id_and_the_old_zip_by_the_old_id()
	{
		const string Catalog = """
			[{"id":"dino-music","kind":"music","version":"2","sha256":"zz","url":"https://h/dino-music-2.zip","sizeBytes":26000000},
			 {"id":"dino-music-tracks","kind":"music","version":"2","sha256":"tt","url":"https://h/dino-music-tracks-2.json","sizeBytes":4000}]
			""";

		MusicPackEntry? tracks = MusicPackEntry.Find(Catalog, MusicPackManifest.TracksId);

		Assert.Equal(new MusicPackEntry("2", "https://h/dino-music-tracks-2.json", "tt", 4000), tracks);
		Assert.Equal("zz", MusicPackEntry.Find(Catalog)!.Sha256);
	}

	[Fact]
	public void An_old_catalog_with_only_the_zip_has_no_track_list()
	{
		const string Old = """[{"id":"dino-music","kind":"music","version":"1","sha256":"zz","url":"https://h/m.zip"}]""";

		Assert.Null(MusicPackEntry.Find(Old, MusicPackManifest.TracksId));
		Assert.NotNull(MusicPackEntry.Find(Old));
	}
}
