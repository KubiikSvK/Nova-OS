using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using Moq;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.Tests;

[TestClass]
public class FidoProviderTests
{
    private static FidoOptions MakeOptions(string? scriptPath = null)
    {
        if (scriptPath is null)
        {
            var tmp = Path.Combine(Path.GetTempPath(), "Fido.ps1");
            File.WriteAllText(tmp, "# fake");
            scriptPath = tmp;
        }
        return new FidoOptions { ScriptPath = scriptPath, PowerShellPath = "pwsh", Timeout = TimeSpan.FromSeconds(5) };
    }

    private static IFidoIntegrityVerifier MakeVerifier(bool ok = true)
    {
        var v = new Mock<IFidoIntegrityVerifier>();
        v.Setup(x => x.TrustedHash).Returns("89a26b4a8be2721e610ba3f563ec44024e6cf7975938ee5b61d624d2bfbf4643");
        v.Setup(x => x.VerifyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(ok);
        return v.Object;
    }

    [TestMethod]
    public async Task ValidUrl_ReturnsSuccess()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(0, "https://example.com/iso.iso\n", "", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object, MakeVerifier());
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
        var p = new FidoProvider(MakeOptions(), runner.Object, MakeVerifier());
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
        var p = new FidoProvider(MakeOptions(), runner.Object, MakeVerifier());
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
    }

    [TestMethod]
    public async Task MultipleUrls_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(0, "https://a.com/x\nhttps://b.com/y\n", "", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object, MakeVerifier());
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
        var p = new FidoProvider(MakeOptions(), runner.Object, MakeVerifier());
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
        var p = new FidoProvider(MakeOptions(), runner.Object, MakeVerifier());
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
        var p = new FidoProvider(MakeOptions(), runner.Object, MakeVerifier());
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
        Assert.IsTrue(res.Error!.Contains("cancelled"));
    }

    [TestMethod]
    public async Task MissingScript_ReturnsFailure()
    {
        var runner = new Mock<IFidoProcessRunner>();
        var p = new FidoProvider(MakeOptions("C:\\does\\not\\exist.ps1"), runner.Object, MakeVerifier());
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "en-US", "x64");
        Assert.IsFalse(res.Success);
        Assert.IsTrue(res.Error!.Contains("not found"));
    }

    [TestMethod]
    public async Task Arguments_UseArgumentListAndNoVerbosity()
    {
        ProcessStartInfo? captured = null;
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Callback<ProcessStartInfo, TimeSpan, CancellationToken>((psi, t, ct) => captured = psi)
            .ReturnsAsync(new FidoProcessResult(0, "https://example.com/iso.iso\n", "", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object, MakeVerifier());
        await p.ResolveUrlAsync("Windows 11", "Pro", "Czech", "x64");
        Assert.IsNotNull(captured);
        Assert.IsTrue(captured!.ArgumentList.Contains("Windows 11"));
        Assert.IsTrue(captured.ArgumentList.Contains("Czech"));
        Assert.IsTrue(captured.ArgumentList.Contains("-GetUrl"));
        Assert.IsFalse(captured.ArgumentList.Contains("-Verbosity"));
        Assert.IsFalse(captured.ArgumentList.Contains("0"));
    }

    [TestMethod]
    public async Task Arguments_ARM64AndSlovak()
    {
        ProcessStartInfo? captured = null;
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Callback<ProcessStartInfo, TimeSpan, CancellationToken>((psi, t, ct) => captured = psi)
            .ReturnsAsync(new FidoProcessResult(0, "https://example.com/iso.iso\n", "", false, false));
        var p = new FidoProvider(MakeOptions(), runner.Object, MakeVerifier());
        await p.ResolveUrlAsync("Windows 10", "Pro", "Slovak", "arm64");
        Assert.IsNotNull(captured);
        Assert.IsTrue(captured!.ArgumentList.Contains("Windows 10"));
        Assert.IsTrue(captured.ArgumentList.Contains("Slovak"));
        Assert.IsTrue(captured.ArgumentList.Contains("arm64"));
    }

    [TestMethod]
    public async Task IntegrityFailure_ReturnsFailureAndDoesNotRun()
    {
        var runner = new Mock<IFidoProcessRunner>();
        var verifier = new Mock<IFidoIntegrityVerifier>();
        verifier.Setup(v => v.TrustedHash).Returns("0000000000000000000000000000000000000000000000000000000000000000");
        verifier.Setup(v => v.VerifyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var p = new FidoProvider(MakeOptions(), runner.Object, verifier.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "English", "x64");
        Assert.IsFalse(res.Success);
        Assert.IsTrue(res.Error!.Contains("integrity check failed"));
        runner.Verify(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task IntegritySuccess_Proceeds()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FidoProcessResult(0, "https://example.com/iso.iso\n", "", false, false));
        var verifier = new Mock<IFidoIntegrityVerifier>();
        verifier.Setup(v => v.TrustedHash).Returns("89a26b4a8be2721e610ba3f563ec44024e6cf7975938ee5b61d624d2bfbf4643");
        verifier.Setup(v => v.VerifyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var p = new FidoProvider(MakeOptions(), runner.Object, verifier.Object);
        var res = await p.ResolveUrlAsync("Windows 11", "Pro", "English", "x64");
        Assert.IsTrue(res.Success);
    }

    [TestMethod]
    public async Task IntegrityVerifier_InvalidHashThrows()
    {
        Assert.ThrowsException<ArgumentException>(() => new DefaultFidoIntegrityVerifier("short"));
    }

    [TestMethod]
    public void IntegrityVerifier_InvalidHashNonHexThrows()
    {
        Assert.ThrowsException<ArgumentException>(() => new DefaultFidoIntegrityVerifier(new string('z', 64)));
    }

    [TestMethod]
    public async Task IntegrityVerifier_RealFileHashMatch()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "Fido-real.ps1");
        File.WriteAllText(tmp, "# hello world");
        try
        {
            var expected = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(tmp))).ToLowerInvariant();
            var v = new DefaultFidoIntegrityVerifier(expected);
            Assert.IsTrue(await v.VerifyAsync(tmp));
        }
        finally { File.Delete(tmp); }
    }

    [TestMethod]
    public async Task IntegrityVerifier_RealFileHashMismatch()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "Fido-mismatch.ps1");
        File.WriteAllText(tmp, "# hello world");
        try
        {
            var v = new DefaultFidoIntegrityVerifier(new string('0', 64));
            Assert.IsFalse(await v.VerifyAsync(tmp));
        }
        finally { File.Delete(tmp); }
    }

    [TestMethod]
    public async Task IntegrityVerifier_MissingFileReturnsFalse()
    {
        var v = new DefaultFidoIntegrityVerifier(new string('0', 64));
        Assert.IsFalse(await v.VerifyAsync("C:\\does\\not\\exist.ps1"));
    }

    [TestMethod]
    public async Task IntegrityVerifier_BlankPathReturnsFalse()
    {
        var v = new DefaultFidoIntegrityVerifier(new string('0', 64));
        Assert.IsFalse(await v.VerifyAsync("   "));
    }

    [TestMethod]
    public async Task IntegrityVerifier_OversizedFileReturnsFalse()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "Fido-big.ps1");
        try
        {
            using (var fs = new FileStream(tmp, FileMode.Create)) { fs.SetLength(DefaultFidoIntegrityVerifier.MaxFileSizeBytes + 1); }
            var v = new DefaultFidoIntegrityVerifier(new string('0', 64));
            Assert.IsFalse(await v.VerifyAsync(tmp));
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    [TestMethod]
    public async Task IntegrityVerifier_CancellationThrows()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "Fido-cancel.ps1");
        File.WriteAllText(tmp, new string('a', 1024 * 1024));
        try
        {
            var v = new DefaultFidoIntegrityVerifier(new string('0', 64));
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            try
            {
                await v.VerifyAsync(tmp, cts.Token);
                Assert.Fail("Expected OperationCanceledException.");
            }
            catch (OperationCanceledException) { }
        }
        finally { File.Delete(tmp); }
    }
}
