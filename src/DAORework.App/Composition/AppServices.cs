using DAORework.App.Services;
using DAORework.App.Themes;
using DAORework.App.ViewModels;
using DAORework.Application;
using DAORework.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace DAORework.App.Composition;

/// <summary>Registers the presentation layer: one view model per page, the picker that opens the OS dialogs, and the theme.</summary>
public static class AppServices
{
    public static IServiceCollection AddAppViewModels(this IServiceCollection services)
    {
        services.AddSingleton<IPathPicker, StorageProviderPathPicker>();
        services.AddSingleton<IClipboardText, TopLevelClipboardText>();

        // The switcher belongs to the running App, which creates it before any window (ADR-0016).
        services.AddSingleton(_ => ((App)Avalonia.Application.Current!).Themes);
        services.AddSingleton<LookPresenter>();
        services.AddSingleton<ThemePreference>();
        services.AddTransient<LookPictureEditor>();
        services.AddTransient<LookTiles>();
        services.AddTransient<ProfileListViewModel>();
        services.AddTransient<ProfilePathsViewModel>();
        services.AddTransient<InstallsViewModel>();
        services.AddTransient<ProfileLookViewModel>();
        services.AddTransient<ProfilePageViewModel>();
        services.AddTransient<DiagnosticsPageViewModel>();
        services.AddTransient<ModsPageViewModel>();
        services.AddTransient<ModAdoptionViewModel>();
        services.AddTransient<HandInstalledViewModel>();
        services.AddTransient<LibraryViewModel>();
        services.AddTransient<PanelRefreshes>();
        services.AddTransient<ModListsViewModel>();
        services.AddSingleton<ChangeInProgress>();
        services.AddSingleton<StallWatch>();
        services.AddTransient<ModActivationViewModel>();
        services.AddTransient<ModChangesViewModel>();
        services.AddTransient<LoadOrderViewModel>();
        services.AddTransient<VortexHandoverViewModel>();
        services.AddTransient<NewDownloadsSettingsViewModel>();
        services.AddTransient<NewDownloadsViewModel>();
        services.AddTransient<AddModsViewModel>();
        services.AddTransient<DeployedModsViewModel>();
        services.AddTransient<ModPageViewModel>();
        services.AddTransient<ModPictureChoiceViewModel>();
        services.AddTransient<LookFirstViewModel>();
        services.AddTransient<CopyRemoval>();
        services.AddTransient<KeepCopyViewModel>();
        services.AddTransient<RemoveModViewModel>();
        services.AddTransient<KeepEachViewModel>();
        services.AddTransient<ProblemSearchViewModel>();
        services.AddTransient<LastGameViewModel>();
        services.AddTransient<TroubleshootingViewModel>();
        services.AddTransient<AddInPriorityViewModel>();
        services.AddTransient<ChargenMorphAddsViewModel>();
        services.AddTransient<AddedNamesStyleViewModel>();
        services.AddTransient<KeepActionsViewModel>();
        services.AddTransient<GameProgramChangeViewModel>();
        services.AddTransient<LibraryActionsViewModel>();
        services.AddTransient<ModsLayoutViewModel>();
        services.AddTransient<ModsTabViewModel>();
        services.AddTransient<SavesReading>();
        services.AddTransient<SavesSettling>();
        services.AddTransient<SavesPutBackViewModel>();
        services.AddTransient<SavesHistoryViewModel>();
        services.AddTransient<SavesPageViewModel>();
        services.AddTransient<FixStatusViewModel>();
        services.AddTransient<FixChangeViewModel>();
        services.AddTransient<DxvkSetupViewModel>();
        services.AddTransient<FixSwitchesViewModel>();
        services.AddTransient<FixesTabViewModel>();
        services.AddTransient<LookListViewModel>();
        services.AddTransient<LookDetailsViewModel>();
        services.AddTransient<LookPictureViewModel>();
        services.AddTransient<HelpDetailsViewModel>();
        services.AddTransient<SettingsPageViewModel>();
        services.AddTransient<NextStepsViewModel>();
        services.AddTransient<CozyGuideViewModel>();
        services.AddTransient<MotionViewModel>();
        services.AddTransient<FirstRunViewModel>();
        services.AddTransient<HistoryViewModel>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<PagesViewModel>();
        services.AddTransient<LaunchViewModel>();
        services.AddTransient<MainWindowViewModel>();
        return services;
    }

    /// <summary>Adds <i>Check with Nexus</i>, whole: without this, nothing in the window or behind it knows how to ask (ADR-0074 §7).</summary>
    public static IServiceCollection AddNexusCheck(this IServiceCollection services) =>
        services.AddNexusUseCases().AddNexusClient().AddTransient<NexusCheckViewModel>();
}
