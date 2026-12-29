using Sirous.Reading.Application.Net;

namespace DinoReader.Tests;

/// <summary>Slice 453: which error kind the store list call reports (the real mapping the store client uses).</summary>
public class StoreListErrorTests
{
    [Fact]
    public void A_listing_body_that_does_not_parse_is_a_server_error()
    {
        Assert.Equal(HttpErrorKind.ServerError, StoreListError.KindOf(new StoreListFormatException(new System.Text.Json.JsonException("bad"))));
    }

    [Fact]
    public void A_json_error_from_a_local_read_is_not_a_server_error()
    {
        Assert.Null(StoreListError.KindOf(new System.Text.Json.JsonException("local purchase file")));
    }

    [Fact]
    public void A_503_is_a_server_error_and_no_answer_is_offline()
    {
        Assert.Equal(HttpErrorKind.ServerError, StoreListError.KindOf(new HttpRequestException("x", null, System.Net.HttpStatusCode.ServiceUnavailable)));
        Assert.Equal(HttpErrorKind.Offline, StoreListError.KindOf(new HttpRequestException("no network")));
        Assert.Equal(HttpErrorKind.Offline, StoreListError.KindOf(new TimeoutException()));
    }
}
