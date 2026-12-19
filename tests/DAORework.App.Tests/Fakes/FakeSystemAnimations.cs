using DAORework.Application.Abstractions;

namespace DAORework.App.Tests.Fakes;

internal sealed class FakeSystemAnimations : ISystemAnimations
{
    public bool AreOn { get; set; }
}
