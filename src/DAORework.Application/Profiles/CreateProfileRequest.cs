namespace DAORework.Application.Profiles;

/// <param name="Name">What to call it.</param>
/// <param name="KeepsExisting">Whether a profile that has the name already stays as it is, and creating fails. Otherwise it is replaced.</param>
public sealed record CreateProfileRequest(string Name, bool KeepsExisting = false);
