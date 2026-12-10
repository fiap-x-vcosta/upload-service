using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Abstractions.Persistence;
using Application.UseCases.Video.Commands.ProcessarTriagem;
using IntegrationTests.Infrastructure;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests;

[Collection(nameof(IntegrationFixture))]
public sealed class UploadFlowTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task Health_ReturnsOk()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/upload/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Upload_List_Triagem_Thumb_Cancel_Flow()
    {
        var userId = Guid.NewGuid();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(userId));

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[64]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");
        form.Add(fileContent, "arquivo", "sample.mp4");

        var uploadResponse = await client.PostAsync("/upload/videos", form);
        Assert.Equal(HttpStatusCode.Accepted, uploadResponse.StatusCode);
        var uploadBody = await uploadResponse.Content.ReadFromJsonAsync<JsonElement>();
        var videoId = uploadBody.GetProperty("videoId").GetGuid();

        using (var scope = factory.Services.CreateScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var processed = await mediator.Send(new ProcessarTriagemCommand(videoId));
            Assert.True(processed);
        }

        var listResponse = await client.GetAsync("/upload/videos?limit=10");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, list.GetProperty("items").ValueKind);
        Assert.Equal("Enfileirado", list.GetProperty("items")[0].GetProperty("status").GetString());
        Assert.Equal("sample.mp4", list.GetProperty("items")[0].GetProperty("nomeOriginal").GetString());

        var thumbs = list.GetProperty("items")[0].GetProperty("thumbs");
        Assert.Equal(JsonValueKind.Array, thumbs.ValueKind);
        Assert.Equal(5, thumbs.GetArrayLength());
        Assert.Equal($"/upload/videos/{videoId}/thumbs/0", thumbs[0].GetString());

        var thumbResponse = await client.GetAsync($"/upload/videos/{videoId}/thumbs/0");
        Assert.Equal(HttpStatusCode.OK, thumbResponse.StatusCode);
        Assert.Equal("image/jpeg", thumbResponse.Content.Headers.ContentType?.MediaType);

        var cancelResponse = await client.PostAsync($"/upload/videos/{videoId}/cancelamento", null);
        Assert.Equal(HttpStatusCode.Accepted, cancelResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var videos = scope.ServiceProvider.GetRequiredService<IVideoRepository>();
            var video = await videos.GetByIdAsync(videoId);
            Assert.NotNull(video);
            Assert.Equal(Domain.Enums.StatusVideo.CancelamentoSolicitado, video.Status);
        }
    }

    [Fact]
    public async Task Upload_SemToken_Unauthorized()
    {
        var client = factory.CreateClient();
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent([1, 2, 3]), "arquivo", "a.mp4");
        var response = await client.PostAsync("/upload/videos", form);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
