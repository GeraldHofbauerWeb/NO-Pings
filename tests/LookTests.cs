using NOPings.Core;
using Xunit;

public class PingLookTests
{
    [Fact]
    public void Alpha_FadesWithAge()
    {
        Assert.Equal(1, PingLook.Alpha(0, 90), 6);
        Assert.True(PingLook.Alpha(45, 90) < 1 && PingLook.Alpha(45, 90) > PingLook.MinAlpha);
        Assert.Equal(1 - (1 - PingLook.MinAlpha) * 88 / 90, PingLook.Alpha(88, 90), 6);
        Assert.Equal(0, PingLook.Alpha(90, 90));
        Assert.Equal(0, PingLook.Alpha(100, 90));
    }

    [Fact]
    public void Alpha_GoesToZeroInTheLastSeconds()
    {
        double before = PingLook.Alpha(87.9, 90);
        double mid = PingLook.Alpha(89, 90);
        Assert.True(mid < before);
        Assert.True(mid > 0);
        Assert.True(PingLook.Alpha(89.99, 90) < 0.01);
    }

    [Fact]
    public void Pulse_StartsLargeAndSettles()
    {
        Assert.Equal(PingLook.PulseScale, PingLook.Pulse(0));
        double half = PingLook.Pulse(PingLook.PulseSeconds / 2);
        Assert.True(half > 1 && half < PingLook.PulseScale);
        Assert.Equal(1, PingLook.Pulse(PingLook.PulseSeconds));
        Assert.Equal(1, PingLook.Pulse(10));
    }
}

public class ScreenEdgeTests
{
    private const double W = 1920, H = 1080, M = 40;

    [Fact]
    public void APointOnScreen_StaysWhereItIs()
    {
        EdgePin p = ScreenEdge.Pin(500, 300, 100, W, H, M);
        Assert.True(p.OnScreen);
        Assert.Equal(500, p.X);
        Assert.Equal(300, p.Y);
    }

    [Fact]
    public void APointOffToTheRight_IsPinnedToTheRightEdge()
    {
        EdgePin p = ScreenEdge.Pin(5000, 540, 100, W, H, M);
        Assert.False(p.OnScreen);
        Assert.Equal(W - M, p.X, 6);
        Assert.Equal(540, p.Y, 6);
        Assert.Equal(0, p.Angle, 6);
    }

    [Fact]
    public void APointAbove_IsPinnedToTheTop()
    {
        EdgePin p = ScreenEdge.Pin(960, 9000, 100, W, H, M);
        Assert.Equal(H - M, p.Y, 6);
        Assert.Equal(90, p.Angle, 6);
    }

    [Fact]
    public void APointInTheMargin_IsPinned()
    {
        EdgePin p = ScreenEdge.Pin(10, 540, 100, W, H, M);
        Assert.False(p.OnScreen);
        Assert.Equal(M, p.X, 6);
    }

    [Fact]
    public void APointBehind_IsFlippedAndPinned()
    {
        // Behind the camera and to the right, Unity projects it mirrored to the left half of the screen.
        EdgePin p = ScreenEdge.Pin(700, 540, -50, W, H, M);
        Assert.False(p.OnScreen);
        Assert.Equal(W - M, p.X, 6);
    }

    [Fact]
    public void APointRightBehind_GoesToTheBottom()
    {
        EdgePin p = ScreenEdge.Pin(960, 540, -50, W, H, M);
        Assert.False(p.OnScreen);
        Assert.Equal(M, p.Y, 6);
        Assert.Equal(-90, p.Angle, 6);
    }

    [Fact]
    public void ADiagonal_HitsTheNearerEdge()
    {
        EdgePin p = ScreenEdge.Pin(960 + 2000, 540 + 2000, 100, W, H, M);
        Assert.Equal(H - M, p.Y, 6);
        Assert.True(p.X < W - M);
    }
}
