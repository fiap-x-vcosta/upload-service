using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Http.Auth;
using IntegrationTests.Infrastructure;

namespace IntegrationTests.SystemApi;

[Collection(nameof(IntegrationFixture))]
public sealed class VideoSystemTests(CustomWebApplicationFactory factory)
{
    private const string ServiceAuthKey = "integration-service-auth-key";

    [Fact]
    public async Task GetVideo_SemChave_Unauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync($"/system/upload/videos/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetVideo_ComChaveVideoInexistente_NotFound()
    {
        var client = factory.CreateClient();
        using var request = CriarRequest(Guid.NewGuid());

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetVideo_ComChave_RetornaDadosDoVideo()
    {
        var userId = Guid.NewGuid();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(userId));

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[64]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        form.Add(fileContent, "arquivo", "ferias.mp4");
        var uploadResponse = await client.PostAsync("/upload/videos", form);
        var uploadBody = await uploadResponse.Content.ReadFromJsonAsync<JsonElement>();
        var videoId = uploadBody.GetProperty("videoId").GetGuid();

        var systemClient = factory.CreateClient();
        using var request = CriarRequest(videoId);
        var response = await systemClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(videoId, body.GetProperty("videoId").GetGuid());
        Assert.Equal(userId, body.GetProperty("userId").GetGuid());
        Assert.Equal("ferias.mp4", body.GetProperty("nomeOriginal").GetString());
        Assert.Equal("EmTriagem", body.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("motivoFalha").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("durationSeconds").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("width").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("height").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("sizeBytes").ValueKind);
        Assert.True(body.TryGetProperty("criadoEm", out _));
    }

    private static HttpRequestMessage CriarRequest(Guid videoId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/system/upload/videos/{videoId}");
        request.Headers.Add(ServiceKeyAuthorizeAttribute.HeaderName, ServiceAuthKey);
        return request;
    }
}
