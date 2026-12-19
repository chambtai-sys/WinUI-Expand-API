namespace WinUIExpand.Core.Tests;

public class CapabilityDetectorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(7601)]   // Windows 7 SP1
    [InlineData(10240)]  // Windows 10 RTM
    [InlineData(17134)]  // Windows 10 1803
    [InlineData(17762)]  // one build below the floor
    public void BuildsBelow1809_AreUnsupported(int build)
    {
        Assert.Equal(SupportLevel.Unsupported, CapabilityDetector.GetSupportLevel(build));

        var capabilities = CapabilityDetector.Detect(build);
        Assert.False(capabilities.SupportsXamlIslands);
        Assert.False(capabilities.SupportsFullWinUI3);
        Assert.False(capabilities.SupportsMica);
        Assert.False(capabilities.SupportsImmersiveDarkMode);
    }

    [Theory]
    [InlineData(17763)]  // 1809, the floor
    [InlineData(18363)]  // 1909
    [InlineData(19045)]  // 22H2
    [InlineData(21999)]  // just below Windows 11
    public void Windows10From1809_SupportsIslandsButNotBackdrops(int build)
    {
        Assert.Equal(SupportLevel.Islands, CapabilityDetector.GetSupportLevel(build));

        var capabilities = CapabilityDetector.Detect(build);
        Assert.True(capabilities.SupportsXamlIslands);
        Assert.True(capabilities.SupportsImmersiveDarkMode);
        Assert.False(capabilities.SupportsFullWinUI3);
        Assert.False(capabilities.SupportsMica);
        Assert.False(capabilities.SupportsAcrylicBackdrop);
        Assert.False(capabilities.SupportsMicaAlt);
        Assert.False(capabilities.IsWindows11);
    }

    [Theory]
    [InlineData(22000)]  // Windows 11 21H2
    [InlineData(22621)]  // 22H2
    [InlineData(26100)]  // 24H2
    [InlineData(28000)]  // some future build
    public void Windows11_SupportsFullWinUI3(int build)
    {
        Assert.Equal(SupportLevel.FullWinUI3, CapabilityDetector.GetSupportLevel(build));

        var capabilities = CapabilityDetector.Detect(build);
        Assert.True(capabilities.SupportsXamlIslands);
        Assert.True(capabilities.SupportsFullWinUI3);
        Assert.True(capabilities.SupportsMica);
        Assert.True(capabilities.SupportsAcrylicBackdrop);
        Assert.True(capabilities.IsWindows11);
    }

    [Fact]
    public void MicaAlt_Needs22H2()
    {
        Assert.False(CapabilityDetector.Detect(22000).SupportsMicaAlt);
        Assert.True(CapabilityDetector.Detect(22621).SupportsMicaAlt);
    }

    [Fact]
    public void SupportsBackdrop_MatchesBuild()
    {
        var windows10 = CapabilityDetector.Detect(19045);
        Assert.True(windows10.SupportsBackdrop(BackdropKind.None));
        Assert.False(windows10.SupportsBackdrop(BackdropKind.Mica));
        Assert.False(windows10.SupportsBackdrop(BackdropKind.Acrylic));
        Assert.False(windows10.SupportsBackdrop(BackdropKind.MicaAlt));

        var windows11 = CapabilityDetector.Detect(26100);
        Assert.True(windows11.SupportsBackdrop(BackdropKind.None));
        Assert.True(windows11.SupportsBackdrop(BackdropKind.Mica));
        Assert.True(windows11.SupportsBackdrop(BackdropKind.Acrylic));
        Assert.True(windows11.SupportsBackdrop(BackdropKind.MicaAlt));
    }

    [Fact]
    public void DetectFromVersion_UsesBuildComponent()
    {
        Assert.Equal(SupportLevel.Islands,
            CapabilityDetector.Detect(new Version(10, 0, 19045)).SupportLevel);
        Assert.Equal(SupportLevel.FullWinUI3,
            CapabilityDetector.Detect(new Version(10, 0, 26100)).SupportLevel);
        Assert.Equal(SupportLevel.Unsupported,
            CapabilityDetector.Detect((Version?)null).SupportLevel);
        Assert.Equal(SupportLevel.Unsupported,
            CapabilityDetector.Detect(new Version(10, 0)).SupportLevel);
    }

    [Theory]
    [InlineData(17763, "Windows 10 1809")]
    [InlineData(19045, "Windows 10 2004-22H2")]
    [InlineData(22000, "Windows 11 21H2")]
    [InlineData(26100, "Windows 11 24H2")]
    public void DescribeBuild_NamesKnownBuilds(int build, string expected)
    {
        Assert.Equal(expected, CapabilityDetector.DescribeBuild(build));
    }

    [Fact]
    public void Description_MentionsBuildAndLevel()
    {
        var description = CapabilityDetector.Detect(26100).Description;
        Assert.Contains("26100", description);
        Assert.Contains("FullWinUI3", description);
    }
}
