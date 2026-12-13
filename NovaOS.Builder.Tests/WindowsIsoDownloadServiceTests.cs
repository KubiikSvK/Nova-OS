using System.Net;
using System.Net.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Moq.Protected;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.Tests;

[TestClass]
public class WindowsIsoDownloadServiceTests
{
    private static string TempDir()
    {
        var d = Path.Combine(Path.GetTempPath(), "novaos-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        return d;
    }

    private static WindowsIsoDownloadService MakeService(HttpMessageHandler handler, string? dir = null)
    {
        var factory = new Mock<IHttpClientFactory>();
        var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(client);
        var opts = new WindowsIsoDownloadOptions { HttpClientName = "Default", BufferSize = 1024, ProgressReportIntervalMs = 0 };
        return new WindowsIsoDownloadService(factory.Object, opts);
    }

    private static HttpMessageHandler HandlerReturning(byte[] body, HttpStatusCode status = HttpStatusCode.OK, long? contentLength = null)
    {
        var mock = new Mock<HttpMessageHandler>();
        mock.Protected().Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() =>
            {
                var resp = new HttpResponseMessage(status) { Content = new ByteArrayContent(body) };
                if (contentLength.HasValue) resp.Content.Headers.ContentLength = contentLength.Value;
                else resp.Content.Headers.ContentLength = body.Length;
                return resp;
            });
        return mock.Object;
    }

    [TestMethod]
    public async Task Success_DownloadsAndWritesFile()
    {
        var dir = TempDir();
        try
        {
            var data = new byte[] { 1, 2, 3, 4, 5 };
            var svc = MakeService(HandlerReturning(data));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "out.iso");
            Assert.IsTrue(res.Success);
            Assert.AreEqual(Path.Combine(dir, "out.iso"), res.FilePath);
            Assert.AreEqual(5, res.BytesDownloaded);
            Assert.IsTrue(File.Exists(res.FilePath));
            Assert.IsTrue(File.ReadAllBytes(res.FilePath).SequenceEqual(data));
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task DestinationConflict_ReturnsConflict()
    {
        var dir = TempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "out.iso"), "x");
            var svc = MakeService(HandlerReturning(new byte[] { 1 }));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "out.iso");
            Assert.AreEqual(WindowsIsoDownloadStatus.DestinationConflict, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task InvalidUrl_ReturnsInvalidInput()
    {
        var dir = TempDir();
        try
        {
            var svc = MakeService(HandlerReturning(Array.Empty<byte>()));
            var res = await svc.DownloadAsync("not a url", dir, "out.iso");
            Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task HttpError_ReturnsHttpError()
    {
        var dir = TempDir();
        try
        {
            var svc = MakeService(HandlerReturning(Array.Empty<byte>(), HttpStatusCode.NotFound));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "out.iso");
            Assert.AreEqual(WindowsIsoDownloadStatus.HttpError, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task Cancelled_CleansTempFile()
    {
        var dir = TempDir();
        try
        {
            var mock = new Mock<HttpMessageHandler>();
            mock.Protected().Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .Returns<HttpRequestMessage, CancellationToken>(async (req, ct) =>
                {
                    await Task.Delay(5000, ct);
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Array.Empty<byte>()) };
                });
            var svc = MakeService(mock.Object);
            using var cts = new CancellationTokenSource();
            cts.CancelAfter(50);
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "out.iso", null, cts.Token);
            Assert.AreEqual(WindowsIsoDownloadStatus.Cancelled, res.Status);
            Assert.IsFalse(Directory.GetFiles(dir, ".*.tmp-*").Any());
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task Progress_Reports()
    {
        var dir = TempDir();
        try
        {
            var data = new byte[5000];
            var progress = new Mock<IProgress<WindowsIsoDownloadProgress>>();
            var svc = MakeService(HandlerReturning(data));
            await svc.DownloadAsync("http://localhost/file.iso", dir, "out.iso", progress.Object);
            progress.Verify(p => p.Report(It.IsAny<WindowsIsoDownloadProgress>()), Times.AtLeastOnce);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task InvalidFilename_Empty_ReturnsInvalidInput()
    {
        var dir = TempDir();
        try
        {
            var svc = MakeService(HandlerReturning(Array.Empty<byte>()));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "   ");
            Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task InvalidFilename_SeparatorSlash_ReturnsInvalidInput()
    {
        var dir = TempDir();
        try
        {
            var svc = MakeService(HandlerReturning(Array.Empty<byte>()));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "a/b.iso");
            Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task InvalidFilename_SeparatorBackslash_ReturnsInvalidInput()
    {
        var dir = TempDir();
        try
        {
            var svc = MakeService(HandlerReturning(Array.Empty<byte>()));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "a\\b.iso");
            Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task InvalidFilename_Traversal_ReturnsInvalidInput()
    {
        var dir = TempDir();
        try
        {
            var svc = MakeService(HandlerReturning(Array.Empty<byte>()));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "..\\x.iso");
            Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task InvalidFilename_Rooted_ReturnsInvalidInput()
    {
        var dir = TempDir();
        try
        {
            var svc = MakeService(HandlerReturning(Array.Empty<byte>()));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "C:\\x.iso");
            Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task InvalidFilename_BadChars_ReturnsInvalidInput()
    {
        var dir = TempDir();
        try
        {
            var svc = MakeService(HandlerReturning(Array.Empty<byte>()));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "a<b.iso");
            Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task InvalidFilename_MissingExtension_ReturnsInvalidInput()
    {
        var dir = TempDir();
        try
        {
            var svc = MakeService(HandlerReturning(Array.Empty<byte>()));
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "out.txt");
            Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestMethod]
    public async Task InvalidDestinationDir_ReturnsInvalidInput()
    {
        var svc = MakeService(HandlerReturning(Array.Empty<byte>()));
        var res = await svc.DownloadAsync("http://localhost/file.iso", "C:\\nonexistent-dir-xyz", "out.iso");
        Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
    }

    [TestMethod]
    public async Task InvalidFilename_NoNetworkCall()
    {
        var dir = TempDir();
        try
        {
            var mock = new Mock<HttpMessageHandler>();
            mock.Protected().Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK));
            var svc = MakeService(mock.Object);
            var res = await svc.DownloadAsync("http://localhost/file.iso", dir, "bad/name.iso");
            Assert.AreEqual(WindowsIsoDownloadStatus.InvalidInput, res.Status);
            mock.Protected().Verify("SendAsync", Times.Never(), ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
        }
        finally { Directory.Delete(dir, true); }
    }
}