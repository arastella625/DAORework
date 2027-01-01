using CommunityToolkit.Mvvm.Input;

namespace DAORework.App.ViewModels;

/// <summary>What is asked before a change is undone, finished or put back: the sheet's words and what its button does (ADR-0066 §4).</summary>
public sealed record ChangeQuestion(string Title, string Text, string Button, string KeepButton, IAsyncRelayCommand Confirm);
