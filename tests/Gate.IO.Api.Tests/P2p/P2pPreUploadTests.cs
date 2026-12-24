using Gate.IO.Api.Tests.Infrastructure;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests.P2p;

[Trait("Category", "Contract")]
public class P2pPreUploadTests
{
    private const string Url = "https://bucket.example.invalid/uploads/?x=A%2fb";
    private const string Response = """
        {"code":0,"data":{"url":"https://bucket.example.invalid/uploads/?x=A%2fb","fields":{"Content-Type":"image/png","X-Amz-Signature":"secret","Policy":"2026-12-02T00:00:00Z"},"file_key":"tmp/object|bucket"}}
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Signed_form_is_returned_verbatim_without_an_upload(bool raw)
    {
        var handler = Handler(Response);
        using var client = Client(handler, raw);
        var result = await client.P2p.PreUploadChatFileAsync("image/png");
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(Url, result.Data.Url);
        Assert.Equal("tmp/object|bucket", result.Data.FileKey);
        Assert.Equal("2026-12-02T00:00:00Z", result.Data.Fields["Policy"]);
        Assert.Equal("image/png", result.Data.Fields["Content-Type"]);
        Assert.Equal("secret", result.Data.Fields["X-Amz-Signature"]);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/v4/p2p/merchant/chat/pre_upload_chat_file", request.RequestUri.AbsolutePath);
        Assert.Contains("SIGN", request.Headers.Keys);
        Assert.Equal("image/png", (string?)JObject.Parse(request.Content)["content_type"]);
    }

    [Theory]
    [InlineData("https://account@bucket.example.invalid/")]
    [InlineData("https://@bucket.example.invalid/")]
    [InlineData("https://bucket.example.invalid/#fragment")]
    [InlineData(" https://bucket.example.invalid/")]
    [InlineData("https://bucket.example.invalid/a b")]
    [InlineData("https://bucket.example.invalid/a\\b")]
    [InlineData("https://bucket.example.invalid/\t")]
    [InlineData("http://bucket.example.invalid/")]
    public Task Reject_ambiguous_or_insecure_destinations(string url)
        => Reject(Response.Replace($"\"{Url}\"", Newtonsoft.Json.JsonConvert.ToString(url)));

    [Theory]
    [InlineData("url", "Url", "\"http://other.invalid/\"")]
    [InlineData("url", "url", "\"https://other.invalid/\"")]
    [InlineData("file_key", "File_Key", "\"other\"")]
    [InlineData("fields", "Fields", "{\"Content-Type\":\"other\"}")]
    [InlineData("code", "Code", "5")]
    [InlineData("code", "code", "5")]
    [InlineData("data", "Data", "{}")]
    [InlineData("Policy", "Policy", "\"other\"")]
    public Task Never_select_between_competing_values(string field, string alias, string value)
        => Reject(Response.Replace($"\"{field}\":", $"\"{alias}\":{value},\"{field}\":"));

    [Fact]
    public Task A_later_alias_cannot_replace_the_checked_https_url()
        => Reject(Response.Replace("\"fields\":", "\"Url\":\"http://other.invalid/\",\"fields\":"));

    [Fact]
    public Task Reject_multiple_documents() => Reject(Response + """{"code":1}""");

    [Fact]
    public Task Http_errors_never_expose_signed_form_values()
        => Reject(Response, HttpStatusCode.BadRequest);

    private static async Task Reject(string body, HttpStatusCode status = HttpStatusCode.OK)
    {
        foreach (var raw in new[] { false, true })
        {
            var handler = Handler(body, status);
            using var client = Client(handler, raw);
            var result = await client.P2p.PreUploadChatFileAsync("image/png");
            Assert.False(result.Success);
            Assert.Null(result.Data);
            Assert.Null(result.Error!.Data);
            Assert.DoesNotContain("secret", result.Error.ToString());
            Assert.Equal(status, result.Response!.StatusCode);
            Assert.Single(handler.Requests);
        }
    }

    private static RecordingHttpMessageHandler Handler(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler, bool raw)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }
}
