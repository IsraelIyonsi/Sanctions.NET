using Sanctions.Net.Providers;

namespace Sanctions.Net.Tests.Providers;

public class LengthLimitedStreamTests
{
    private static LengthLimitedStream Wrap(byte[] bytes, long limit)
        => new(new MemoryStream(bytes), limit);

    [Fact]
    public async Task Allows_streams_up_to_the_limit()
    {
        await using var limited = Wrap(new byte[10], limit: 10);
        using var destination = new MemoryStream();

        await limited.CopyToAsync(destination);

        Assert.Equal(10, destination.Length);
    }

    [Fact]
    public async Task Throws_when_the_limit_is_exceeded_during_async_copy()
    {
        await using var limited = Wrap(new byte[11], limit: 10);
        using var destination = new MemoryStream();

        await Assert.ThrowsAsync<IOException>(() => limited.CopyToAsync(destination));
    }

    [Fact]
    public void Throws_when_the_limit_is_exceeded_during_sync_reads()
    {
        using var limited = Wrap(new byte[64], limit: 16);
        var buffer = new byte[8];

        Assert.Throws<IOException>(() =>
        {
            while (limited.Read(buffer, 0, buffer.Length) > 0)
            {
            }
        });
    }

    [Fact]
    public void Reports_read_only_capabilities()
    {
        using var limited = Wrap([], limit: 1);

        Assert.True(limited.CanRead);
        Assert.False(limited.CanSeek);
        Assert.False(limited.CanWrite);
    }
}
