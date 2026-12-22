using System.IO.Abstractions;
using System.Reflection;

namespace DAORework.Infrastructure.Tests.Fakes;

/// <summary>One part of an <see cref="OrderedDisk"/>. Public and not sealed, as a proxy's class has to be.</summary>
public class OrderedDiskPart<T> : DispatchProxy
    where T : class
{
    private T _target = null!; // Set by Watch, which OrderedDisk calls on each one it makes.
    private List<string> _did = null!; // The same.

    internal void Watch(T target, List<string> did) => (_target, _did) = (target, did);

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        if (targetMethod.Name == "Move")
        {
            _did.Add($"move {Path.GetFileName((string?)args?[0])}");
        }

        var result = targetMethod.Invoke(_target, BindingFlags.DoNotWrapExceptions, binder: null, args, culture: null);
        return result is FileSystemStream { CanWrite: true } stream ? new OrderedDiskStream(stream, _did) : result;
    }
}
