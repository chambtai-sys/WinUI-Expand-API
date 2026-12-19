namespace WinUIExpand.Core.Tests;

public class ExpandOptionsTests
{
    [Fact]
    public void Defaults_AreSensibleAndValid()
    {
        var options = new ExpandOptions();

        Assert.Equal(ThemeMode.System, options.Theme);
        Assert.Null(options.Accent);
        Assert.Equal(BackdropKind.Mica, options.Backdrop);
        Assert.False(options.EnableXamlIslands);
        Assert.Equal(FallbackMode.DegradeGracefully, options.Fallback);
        Assert.Equal(HostKind.Unknown, options.Host);
        Assert.True(options.IsValid);
        Assert.Empty(options.Validate());
    }

    [Fact]
    public void TransparentAccent_IsError()
    {
        var options = new ExpandOptions { Accent = AccentColor.Transparent };

        Assert.False(options.IsValid);
        var issue = Assert.Single(options.Validate());
        Assert.True(issue.IsError);
        Assert.Equal("accent-transparent", issue.Code);
    }

    [Fact]
    public void TranslucentAccent_IsWarningOnly()
    {
        var options = new ExpandOptions { Accent = new AccentColor(0, 120, 212, 128) };

        Assert.True(options.IsValid);
        var issue = Assert.Single(options.Validate());
        Assert.Equal(MessageSeverity.Warning, issue.Severity);
        Assert.Equal("accent-translucent", issue.Code);
    }

    [Fact]
    public void UndefinedEnumValues_AreErrors()
    {
        var options = new ExpandOptions
        {
            Theme = (ThemeMode)99,
            Backdrop = (BackdropKind)99,
            Fallback = (FallbackMode)99,
        };

        Assert.False(options.IsValid);
        Assert.Equal(3, options.Validate().Count(issue => issue.IsError));
    }

    [Fact]
    public void VeryLightAccentOnLightTheme_Warns()
    {
        var options = new ExpandOptions
        {
            Theme = ThemeMode.Light,
            Accent = new AccentColor(250, 250, 250),
        };

        Assert.True(options.IsValid);
        Assert.Contains(options.Validate(), issue => issue.Code == "accent-low-contrast");
    }

    [Fact]
    public void WithExpression_DerivesVariantWithoutMutatingOriginal()
    {
        var original = new ExpandOptions();
        var derived = original with { Theme = ThemeMode.Dark, EnableXamlIslands = true };

        Assert.Equal(ThemeMode.System, original.Theme);
        Assert.Equal(ThemeMode.Dark, derived.Theme);
        Assert.True(derived.EnableXamlIslands);
    }
}

public class AccentColorTests
{
    [Theory]
    [InlineData("#0078D4", 0, 120, 212, 255)]
    [InlineData("0078D4", 0, 120, 212, 255)]
    [InlineData("#0078d4", 0, 120, 212, 255)]
    [InlineData("#FFF", 255, 255, 255, 255)]
    [InlineData("#80FF0000", 255, 0, 0, 128)]
    public void FromHex_ParsesSupportedForms(string hex, int r, int g, int b, int a)
    {
        var color = AccentColor.FromHex(hex);
        Assert.Equal((byte)r, color.R);
        Assert.Equal((byte)g, color.G);
        Assert.Equal((byte)b, color.B);
        Assert.Equal((byte)a, color.A);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("#12")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData("not-a-color")]
    public void TryFromHex_RejectsInvalid(string? hex)
    {
        Assert.False(AccentColor.TryFromHex(hex, out _));
    }

    [Fact]
    public void FromHex_Invalid_Throws()
    {
        Assert.Throws<FormatException>(() => AccentColor.FromHex("#XYZ"));
    }

    [Fact]
    public void ToHex_RoundTrips()
    {
        Assert.Equal("#0078D4", AccentColor.WindowsBlue.ToHex());
        Assert.Equal(AccentColor.WindowsBlue, AccentColor.FromHex(AccentColor.WindowsBlue.ToHex()));

        var translucent = new AccentColor(255, 0, 0, 128);
        Assert.Equal("#80FF0000", translucent.ToHex());
        Assert.Equal(translucent, AccentColor.FromHex(translucent.ToHex()));
    }

    [Fact]
    public void Luminance_AndContrastForeground()
    {
        var white = new AccentColor(255, 255, 255);
        var black = new AccentColor(0, 0, 0);

        Assert.Equal(1.0, white.RelativeLuminance, precision: 3);
        Assert.Equal(0.0, black.RelativeLuminance, precision: 3);
        Assert.True(white.IsLight);
        Assert.False(black.IsLight);
        Assert.Equal(black, white.ContrastForeground);
        Assert.Equal(white, black.ContrastForeground);
        // Windows blue luminance > 0.179, so black text contrasts better (WCAG).
        Assert.Equal(black, AccentColor.WindowsBlue.ContrastForeground);
    }
}

public class ExpandResultTests
{
    [Theory]
    [InlineData(ExpandStatus.Success, true)]
    [InlineData(ExpandStatus.Degraded, true)]
    [InlineData(ExpandStatus.Unsupported, false)]
    [InlineData(ExpandStatus.Failed, false)]
    public void Succeeded_MatchesStatus(ExpandStatus status, bool expected)
    {
        Assert.Equal(expected, new ExpandResult(status).Succeeded);
    }

    [Fact]
    public void Defaults_AreEmptyAndInactive()
    {
        using var result = new ExpandResult(ExpandStatus.Degraded);

        Assert.Empty(result.Messages);
        Assert.Empty(result.AppliedSteps);
        Assert.Empty(result.SkippedSteps);
        Assert.Null(result.Plan);
        Assert.False(result.IsMicaActive);
        Assert.False(result.IsBackdropActive);
        Assert.False(result.IsXamlIslandsActive);
    }

    [Fact]
    public void ThrowIfFailed_ThrowsForUnsupportedAndFailedOnly()
    {
        Assert.Throws<PlatformNotSupportedException>(
            () => new ExpandResult(ExpandStatus.Unsupported).ThrowIfFailed());
        Assert.Throws<InvalidOperationException>(
            () => new ExpandResult(ExpandStatus.Failed).ThrowIfFailed());

        var ok = new ExpandResult(ExpandStatus.Degraded);
        Assert.Same(ok, ok.ThrowIfFailed());
    }

    [Fact]
    public void Dispose_DisposesLifetimeOnce()
    {
        var lifetime = new CountingDisposable();
        var result = new ExpandResult(ExpandStatus.Success, lifetime: lifetime);

        result.Dispose();
        result.Dispose();

        Assert.Equal(1, lifetime.DisposeCount);
    }

    private sealed class CountingDisposable : IDisposable
    {
        internal int DisposeCount { get; private set; }
        public void Dispose() => DisposeCount++;
    }
}
