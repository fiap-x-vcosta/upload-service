using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Application.UseCases.Video.Commands.ProcessarTriagem;
using Application.UseCases.Video.Commands.RegistrarObjetoRecebido;
using IntegrationTests.Infrastructure;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
    public async Task Sessao_Finalize_Triagem_Thumb_Cancel_Flow()
    {
        var userId = Guid.NewGuid();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(userId));

        using var sessionContent = new StringContent(
            """{"nomeOriginal":"sample.mp4","contentType":"video/mp4","tamanhoBytes":1024}""",
            Encoding.UTF8,
            "application/json");
        var uploadResponse = await client.PostAsync("/upload/videos", sessionContent);
        Assert.Equal(HttpStatusCode.Accepted, uploadResponse.StatusCode);
        var uploadBody = await uploadResponse.Content.ReadFromJsonAsync<JsonElement>();
        var videoId = uploadBody.GetProperty("videoId").GetGuid();
        Assert.True(uploadBody.TryGetProperty("uploadUrl", out _));
        Assert.True(uploadBody.TryGetProperty("expiresAt", out _));

        using (var scope = factory.Services.CreateScope())
        {
            var storage = scope.ServiceProvider.GetRequiredService<IObjectStorage>();
            var options = scope.ServiceProvider.GetRequiredService<IOptions<StorageOptions>>().Value;
            var videos = scope.ServiceProvider.GetRequiredService<IVideoRepository>();
            var video = await videos.GetByIdAsync(videoId);
            Assert.NotNull(video);
            Assert.Equal(Domain.Enums.StatusVideo.AguardandoUpload, video.Status);

            await using var bytes = new MemoryStream(new byte[64]);
            await storage.UploadAsync(
                options.OriginaisBucket,
                video.ObjectKeyOriginal,
                bytes,
                "video/mp4");

            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var finalized = await mediator.Send(
                new RegistrarObjetoRecebidoCommand(options.OriginaisBucket, video.ObjectKeyOriginal));
            Assert.True(finalized);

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
    public async Task Sessao_SemToken_Unauthorized()
    {
        var client = factory.CreateClient();
        using var content = new StringContent(
            """{"nomeOriginal":"a.mp4","contentType":"video/mp4","tamanhoBytes":1024}""",
            Encoding.UTF8,
            "application/json");
        var response = await client.PostAsync("/upload/videos", content);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("""{"nomeOriginal":"a.mp4"}""")]
    [InlineData("""{"nomeOriginal":"a.mp4","tamanhoBytes":0}""")]
    [InlineData("""{"nomeOriginal":"a.mp4","tamanhoBytes":-1}""")]
    [InlineData("""{"nomeOriginal":"a.mp4","tamanhoBytes":1.5}""")]
    [InlineData("""{"nomeOriginal":"a.mp4","tamanhoBytes":"abc"}""")]
    public async Task Sessao_TamanhoBytesInvalido_BadRequest(string json)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(Guid.NewGuid()));
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/upload/videos", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Retomada_SubstituiODeclarado_ETriagemRejeitaArquivoMaior()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(Guid.NewGuid()));
        var created = await client.PostAsJsonAsync(
            "/upload/videos",
            new { nomeOriginal = "a.mp4", contentType = "video/mp4", tamanhoBytes = 1024 });
        var videoId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("videoId").GetGuid();

        var retomada = await client.PostAsJsonAsync(
            $"/upload/videos/{videoId}/retomada-upload",
            new { contentType = "video/mp4", tamanhoBytes = 32 });

        Assert.Equal(HttpStatusCode.OK, retomada.StatusCode);
        using var scope = factory.Services.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IObjectStorage>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<StorageOptions>>().Value;
        var videos = scope.ServiceProvider.GetRequiredService<IVideoRepository>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var video = await videos.GetByIdAsync(videoId);
        Assert.NotNull(video);
        Assert.Equal(32, video.TamanhoDeclaradoBytes);

        await using var bytes = new MemoryStream(new byte[64]);
        await storage.UploadAsync(options.OriginaisBucket, video.ObjectKeyOriginal, bytes, "video/mp4");
        await mediator.Send(new RegistrarObjetoRecebidoCommand(options.OriginaisBucket, video.ObjectKeyOriginal));
        await mediator.Send(new ProcessarTriagemCommand(videoId));

        Assert.Equal(Domain.Enums.StatusVideo.RejeitadoNaTriagem, video.Status);
        Assert.Equal("Arquivo excede o tamanho declarado no envio.", video.MotivoFalha);
    }
}
