using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace CEBEP.URSS.Store.Core.Infrastructure;

public interface IDownloadService
{
    Task DownloadFileAsync(string url, string destination, string displayName, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
}

public record DownloadProgress(
    long BytesReceived,
    long TotalBytes,
    double PercentComplete,
    double SpeedBytesPerSecond
);

public sealed class DownloadService : IDownloadService
{
    private readonly ILogger<DownloadService> _logger;
    private readonly HttpClient _httpClient;
    private const long MaxFileSize = 1100L * 1024 * 1024; // 1.1 GB
    private const int BufferSize = 128 * 1024; // 128 KB

    public DownloadService(ILogger<DownloadService> logger, HttpClient httpClient)
    {
        _logger = logger;
        _httpClient = httpClient;
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("CEBEP-URSS-Store/1.0");
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task DownloadFileAsync(string url, string destination, string displayName, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting download: {DisplayName} from {Url}", displayName, url);

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength ?? -1L;
        if (totalBytes > MaxFileSize)
            throw new InvalidOperationException($"O arquivo excede o limite de segurança do CEBEP (1,1 GB).");

        using var inputStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var outputStream = File.Create(destination);

        var buffer = new byte[BufferSize];
        long totalReceived = 0;
        var startTime = DateTime.UtcNow;
        int read;

        while ((read = await inputStream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await outputStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            totalReceived += read;

            if (totalReceived > MaxFileSize)
                throw new InvalidOperationException($"O download excedeu o limite de segurança do CEBEP (1,1 GB).");

            if (progress != null)
            {
                var elapsed = DateTime.UtcNow - startTime;
                var speed = elapsed.TotalSeconds > 0 ? totalReceived / elapsed.TotalSeconds : 0;
                var percent = totalBytes > 0 ? (double)totalReceived * 100 / totalBytes : 0;

                progress.Report(new DownloadProgress(
                    BytesReceived: totalReceived,
                    TotalBytes: totalBytes,
                    PercentComplete: percent,
                    SpeedBytesPerSecond: speed
                ));
            }
        }

        await outputStream.FlushAsync(cancellationToken);

        if (totalBytes > 0 && totalReceived != totalBytes)
            throw new InvalidOperationException("Download incompleto: o tamanho recebido não corresponde ao informado pelo servidor.");

        _logger.LogInformation("Download completed: {DisplayName} ({Size:N0} bytes)", displayName, totalReceived);
    }
}