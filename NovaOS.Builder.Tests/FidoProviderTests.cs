using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using Moq;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.Tests;

[TestClass]
public class FidoProviderTests
{
    private static FidoOptions MakeOptions(string scriptPath = "C:/tmp/fakescript/Fido.ps1")
        => new FidoOptions { ScriptPath = scriptPath, PowerShellPath = "pwsh", Timeout = TimeSpan.FromSeconds(5) };

    [TestMethod]
    public async Task ValidUrl_ReturnsSuccess()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(0, "https://example.com/iso.iso\n", "", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsTrue(res.Success);
        Assert.AreEqual("https://example.com/iso.iso", res.Url);
    }

    [TestMethod]
    public async Task EmptyStdout_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(0, "", "", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
        Assert.AreEqual("Fido did not return a valid URL.", res.Error);
    }

    [TestMethod]
    public async Task InvalidUrl_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(0, "not-a-url\n", "", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
    }

    [TestMethod]
    public async Task MultipleUrls_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(0, "https://a.com/x\nhttps://b.com/y\n", "", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
        Assert.AreEqual("Fido returned multiple URLs; expected exactly one.", res.Error);
    }

    [TestMethod]
    public async Task NonZeroExit_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(1, "", "boom", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
        Assert.AreEqual(1, res.ExitCode);
    }

    [TestMethod]
    public async Task Timeout_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(-1, "", "", true, false));
        var p = new FidoProvider(MakeOptions(), runner.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
        Assert.IsTrue(res.Error!.Contains("timed out"));
    }

    [TestMethod]
    public async Task Cancellation_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(-1, "", "", false, true));
        var p = new FidoProvider(MakeOptions(), runner.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
        Assert.IsTrue(res.Error!.Contains("cancelled"));
    }

    [TestMethod]
    public async Task MissingScript_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        var p = new FidoProvider(MakeOptions("C:\\does\\not\\exist.ps1"), runner.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
        Assert.IsTrue(res.Error!.Contains("not found"));
    }

    [TestMethod]
    public async Task MissingPowerShell_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(-1, "", "The system cannot find the file specified.", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        // Accept either non-zero path; ensure no exception leaks
        Assert.IsFalse(res.Success);
    }
}
