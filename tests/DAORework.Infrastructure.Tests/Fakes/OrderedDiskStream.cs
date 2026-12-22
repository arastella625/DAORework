using System.IO.Abstractions;

namespace DAORework.Infrastructure.Tests.Fakes;

/// <summary>A file an <see cref="OrderedDisk"/> opened for writing: notes when its bytes reach the disk itself, or don't.</summary>
internal sealed class OrderedDiskStream(FileSystemStream inner, List<string> did) : FileSystemStream(inner, inner.Name, inner.IsAsync)
{
    private bool _unwritten;

    public override void Flush(bool flushToDisk)
    {
        base.Flush(flushToDisk);
        if (flushToDisk)
        {
            did.Add($"flush {Path.GetFileName(Name)}");
            _unwritten = false;
        }
    }

    public override void Write(ReadOnlySpan<byte> buffer)
    {
        _unwritten = true;
        base.Write(buffer);
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        _unwritten = true;
        base.Write(buffer, offset, count);
    }

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        _unwritten = true;
        return base.WriteAsync(buffer, offset, count, cancellationToken);
    }

    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        _unwritten = true;
        return base.WriteAsync(buffer, cancellationToken);
    }

    protected override void Dispose(bool disposing)
    {
        if (_unwritten)
        {
            did.Add($"closed with bytes only in memory: {Path.GetFileName(Name)}");
            _unwritten = false;
        }

        base.Dispose(disposing);
    }
}
