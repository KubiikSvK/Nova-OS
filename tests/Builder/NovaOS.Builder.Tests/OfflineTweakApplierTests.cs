using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.Tests;

[TestClass]
public class OfflineTweakApplierTests
{
    private const string MountDir = @"D:\NovaOSImage";

    private static TweakDefinition CreateTweak(string pattern, bool isProtected = false) => new()
    {
        Key = "consumerexp.remove",
        Name = "Remove Consumer Experience",
        Category = TweakCategory.Debloat,
        Target = TweakApplicationTarget.OfflineImage,
        Risk = TweakRisk.Low,
        ProvisionedAppPackagePattern = pattern,
        IsProtected = isProtected
    };

    private static FidoProcessResult Result(int exitCode, string stdout = "", string stderr = "")
        => new(exitCode, stdout, stderr, false, false);

    [TestMethod]
    public async Task GetProvisionedPackages_SendsImageAndGetArgumentViaArgumentList()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(
                It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result(0, "Package Identity : Microsoft.Windows.ContentDeliveryManager_..."));
        var applier = new OfflineTweakApplier(MountDir, CreateTweak("Microsoft.Windows.ContentDeliveryManager"), runner.Object);

        await applier.ApplyAsync();

        runner.Verify(r => r.RunAsync(It.Is<ProcessStartInfo>(psi =>
            psi.FileName == "dism.exe"
            && psi.ArgumentList.Count == 2
            && psi.ArgumentList[0] == $"/Image:{MountDir}"
            && psi.ArgumentList[1] == "/Get-ProvisionedAppxPackages"
            && string.IsNullOrEmpty(psi.Arguments)), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [TestMethod]
    public async Task RemoveProvisionedPackage_SendsImageRemoveAndPackageNameViaArgumentList()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.SetupSequence(r => r.RunAsync(
                It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result(0, PackageOutput("Microsoft.Windows.ContentDeliveryManager")))
            .ReturnsAsync(Result(0, ""))
            .ReturnsAsync(Result(0, "Package Identity : absent"));
        var applier = new OfflineTweakApplier(MountDir, CreateTweak("Microsoft.Windows.ContentDeliveryManager"), runner.Object);

        var result = await applier.ApplyAsync();

        Assert.IsTrue(result.IsSuccess);
        runner.Verify(r => r.RunAsync(It.Is<ProcessStartInfo>(psi =>
            psi.FileName == "dism.exe"
            && psi.ArgumentList.Count == 3
            && psi.ArgumentList[0] == $"/Image:{MountDir}"
            && psi.ArgumentList[1] == "/Remove-ProvisionedAppxPackage"
            && psi.ArgumentList[2] == "/PackageName:Microsoft.Windows.ContentDeliveryManager"
            && string.IsNullOrEmpty(psi.Arguments)), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task PackageIdentityInDismOutput_IsRecognized()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.SetupSequence(r => r.RunAsync(
                It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result(0, PackageOutput("Microsoft.Windows.ContentDeliveryManager")))
            .ReturnsAsync(Result(0, ""))
            .ReturnsAsync(Result(0, "No provisioned appx packages."));
        var applier = new OfflineTweakApplier(MountDir, CreateTweak("Microsoft.Windows.ContentDeliveryManager"), runner.Object);

        var result = await applier.ApplyAsync();

        Assert.AreEqual(TweakApplicationStatus.Applied, result.Status);
    }

    [TestMethod]
    public async Task DisplayNameInDismOutput_IsRecognized()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.SetupSequence(r => r.RunAsync(
                It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result(0, "DisplayName    : Consumer Experience\nPackage Identity : Microsoft.Windows.ContentDeliveryManager_8wekyb3d8bbwe!App\n"))
            .ReturnsAsync(Result(0, ""))
            .ReturnsAsync(Result(0, "No provisioned appx packages."));
        var applier = new OfflineTweakApplier(MountDir, CreateTweak("ContentDeliveryManager"), runner.Object);

        var result = await applier.ApplyAsync();

        Assert.AreEqual(TweakApplicationStatus.Applied, result.Status);
        runner.Verify(r => r.RunAsync(It.Is<ProcessStartInfo>(psi =>
            psi.ArgumentList.Count == 3 && psi.ArgumentList[2] == "/PackageName:ContentDeliveryManager"), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task ProtectedTweak_IsRejected_WithoutRunningDism()
    {
        var runner = new Mock<IFidoProcessRunner>();
        var applier = new OfflineTweakApplier(MountDir, CreateTweak("Microsoft.Windows.ContentDeliveryManager", isProtected: true), runner.Object);

        var result = await applier.ApplyAsync();

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual(TweakApplicationStatus.Failed, result.Status);
        runner.Verify(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task PackageNotInImage_ReturnsNotNeeded_WithoutRemoval()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(
                It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result(0, "No provisioned appx packages."));
        var applier = new OfflineTweakApplier(MountDir, CreateTweak("Microsoft.Windows.ContentDeliveryManager"), runner.Object);

        var result = await applier.ApplyAsync();

        Assert.AreEqual(TweakApplicationStatus.NotNeeded, result.Status);
        Assert.IsTrue(result.IsSuccess);
        runner.Verify(r => r.RunAsync(It.Is<ProcessStartInfo>(psi => psi.ArgumentList[1] == "/Get-ProvisionedAppxPackages"), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
        runner.Verify(r => r.RunAsync(It.Is<ProcessStartInfo>(psi => psi.ArgumentList[1] == "/Remove-ProvisionedAppxPackage"), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task PackageStillPresentAfterRemoval_Fails()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.SetupSequence(r => r.RunAsync(
                It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result(0, PackageOutput("Microsoft.Windows.ContentDeliveryManager")))
            .ReturnsAsync(Result(0, ""))
            .ReturnsAsync(Result(0, PackageOutput("Microsoft.Windows.ContentDeliveryManager")));
        var applier = new OfflineTweakApplier(MountDir, CreateTweak("Microsoft.Windows.ContentDeliveryManager"), runner.Object);

        var result = await applier.ApplyAsync();

        Assert.AreEqual(TweakApplicationStatus.Failed, result.Status);
        runner.Verify(r => r.RunAsync(It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [TestMethod]
    public async Task DismGetFailure_Throws()
    {
        var runner = new Mock<IFidoProcessRunner>();
        runner.Setup(r => r.RunAsync(
                It.IsAny<ProcessStartInfo>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result(3010, "", "OpenImage failed"));
        var applier = new OfflineTweakApplier(MountDir, CreateTweak("Microsoft.Windows.ContentDeliveryManager"), runner.Object);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => applier.ApplyAsync());
    }

    private static string PackageOutput(string pattern) =>
        "Package Identity : " + pattern + "_8wekyb3d8bbwe!App\n" +
        "DisplayName    : Consumer Experience\n" +
        "State : Installed\n";
}
