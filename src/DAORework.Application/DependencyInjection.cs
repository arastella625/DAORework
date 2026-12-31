using DAORework.Application.Catalog;
using DAORework.Application.Catalog.Matchers;
using DAORework.Application.Diagnostics;
using DAORework.Application.Diagnostics.Rules;
using DAORework.Application.Documents;
using DAORework.Application.Fixes;
using DAORework.Application.Installations;
using DAORework.Application.Launching;
using DAORework.Application.Looks;
using DAORework.Application.Mods;
using DAORework.Application.Mods.AddIns;
using DAORework.Application.Mods.Adoption;
using DAORework.Application.Mods.Apply;
using DAORework.Application.Mods.Backups;
using DAORework.Application.Mods.Changes;
using DAORework.Application.Mods.Combining;
using DAORework.Application.Mods.Downloads;
using DAORework.Application.Mods.Handover;
using DAORework.Application.Mods.Library;
using DAORework.Application.Mods.Nexus;
using DAORework.Application.Mods.Programs;
using DAORework.Application.Preferences;
using DAORework.Application.Profiles;
using DAORework.Application.Saves;
using DAORework.Application.Support;
using Microsoft.Extensions.DependencyInjection;

namespace DAORework.Application;

/// <summary>Registers every use case and rule. Ports are registered by the layer that implements them (Standards §2).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Diagnostic rules run in registration order (SDD §5, Composite). Add a check by adding a rule here.
        services.AddSingleton<IDiagnosticRule, InstallDirectoryRule>();
        services.AddSingleton<IDiagnosticRule, GameExecutableRule>();
        services.AddSingleton<IDiagnosticRule, LauncherExecutableRule>();
        services.AddSingleton<IDiagnosticRule, DocumentsDirectoryRule>();
        services.AddSingleton<IDiagnosticRule, DocumentsRedirectionRule>();
        services.AddSingleton<IDiagnosticRule, GameDocumentsFolderRule>();
        services.AddSingleton<IDiagnosticRule, ProtonPrefixRule>();
        services.AddSingleton<IDiagnosticRule, ModFoldersRule>();
        services.AddSingleton<IDiagnosticRule, InstallOverrideRule>();
        services.AddSingleton<IDiagnosticRule, AddInClashRule>();
        services.AddSingleton<IDiagnosticRule, BinShipProgramsRule>();
        services.AddSingleton<IDiagnosticRule, LargeAddressAwareRule>();
        services.AddSingleton<IDiagnosticRule, SteamProtectedExecutableRule>();
        services.AddSingleton<IDiagnosticRule, PrerequisitesRule>();
        services.AddSingleton<IDiagnosticRule, ConfigRule>();
        services.AddSingleton<IDiagnosticRule, SavesRule>();
        services.AddSingleton<IDiagnosticRule, DlcRule>();
        services.AddSingleton<IDiagnosticRule, KnownItemsRule>();

        // One matcher per fingerprint kind in the known-items catalog (ADR-0011).
        services.AddSingleton<IFingerprintMatcher, AddInUidMatcher>();
        services.AddSingleton<IFingerprintMatcher, OverrideFileMatcher>();
        services.AddSingleton<IFingerprintMatcher, GameFileMatcher>();
        services.AddSingleton<IFingerprintMatcher, LargeAddressAwareMatcher>();

        services.AddSingleton<ReadInstallOverride>();
        services.AddSingleton<FindAddInClashes>();
        services.AddSingleton<OpenModPage>();
        services.AddSingleton<ReadVortexHandover>();
        services.AddSingleton<CopyVortexMods>();
        services.AddSingleton<FindLostDlc>();
        services.AddSingleton<FindNewDownloads>();
        services.AddSingleton<SetDownloadHandled>();
        services.AddSingleton<SetNewDownloads>();
        services.AddSingleton<GetNewDownloadsSettings>();
        services.AddSingleton<ReadLoadOrderDetails>();
        services.AddSingleton<RecordPlay>();
        services.AddSingleton<ReadPlayChanges>();
        services.AddSingleton<RunDiagnostics>();
        services.AddSingleton<CheckGame>();
        services.AddSingleton<InstallationProbe>();
        services.AddSingleton<DetectInstallations>();
        services.AddSingleton<ApplyInstallation>();
        services.AddSingleton<ProfileDocumentsFolders>();
        services.AddSingleton<DetectDocumentsFolders>();
        services.AddSingleton<SameFolder>();
        services.AddSingleton<CreateProfile>();
        services.AddSingleton<GetProfile>();
        services.AddSingleton<ListProfiles>();
        services.AddSingleton<GetPreferences>();
        services.AddSingleton<SetLook>();
        services.AddSingleton<SetGuideClosed>();
        services.AddSingleton<SetHallOpen>();
        services.AddSingleton<SetModsAsCards>();
        services.AddSingleton<SetMotion>();
        services.AddSingleton<SetNamesAsWritten>();
        services.AddSingleton<ListLooks>();
        services.AddSingleton<CreateLook>();
        services.AddSingleton<UpdateLook>();
        services.AddSingleton<DeleteLook>();
        services.AddSingleton<SetProfileLook>();
        services.AddSingleton<SetLookBackground>();
        services.AddSingleton<UseOurLookPicture>();
        services.AddSingleton<RemoveLookBackground>();
        services.AddSingleton<AdjustLookBackground>();
        services.AddSingleton<LoadLook>();
        services.AddSingleton<UpdateLaunchTarget>();
        services.AddSingleton<UpdateProfilePath>();
        services.AddSingleton<InspectModFolders>();
        services.AddSingleton<BuildModInventory>();
        services.AddSingleton<LaunchGame>();
        services.AddSingleton<ExportSupportBundle>();
        services.AddSingleton<DescribeForHelp>();
        services.AddSingleton<BackupSaves>();
        services.AddSingleton<ListSaveBackups>();
        services.AddSingleton<CountSavesNotBackedUp>();
        services.AddSingleton<OpenSaveBackupsFolder>();
        services.AddSingleton<FindUnfinishedPutBack>();
        services.AddSingleton<FindSavesFolder>();
        services.AddSingleton<HoldSavesFolder>();
        services.AddSingleton<ExpireSaveBackups>();
        services.AddSingleton<ReadSavesPutBack>();
        services.AddSingleton<BackUpBeforePutBack>();
        services.AddSingleton<SavesPutBackRunner>();
        services.AddSingleton<PlanSavesPutBack>();
        services.AddSingleton<PutSavesBack>();
        services.AddSingleton<RecoverSavesPutBack>();
        services.AddSingleton<KeepSavesAsTheyAre>();
        services.AddSingleton<ListSavesPutBacks>();
        services.AddSingleton<DetectKnownItems>();
        services.AddSingleton<BackUpDeployment>();
        services.AddSingleton<RestoreDeployment>();
        services.AddSingleton<JournaledApplyRunner>();
        services.AddSingleton<PlanHashesCheck>();
        services.AddSingleton<ApplyModPlan>();
        services.AddSingleton<RecoverModPlan>();
        services.AddSingleton<ImportMod>();
        services.AddSingleton<LookBeforeAdding>();
        services.AddSingleton<CopyFolders>();
        services.AddSingleton<FindModsInside>();
        services.AddSingleton<CountChargenMorphAdds>();
        services.AddSingleton<PlanKeepCopy>();
        services.AddSingleton<PlanKeepEach>();
        services.AddSingleton<RecordSwap>();
        services.AddSingleton<RemoveCopies>();
        services.AddSingleton<PlanRemoveMod>();
        services.AddSingleton<CheckKnownDownload>();
        services.AddSingleton<ListLibrary>();
        services.AddSingleton<AddModPicture>();
        services.AddSingleton<ChooseLeadPicture>();
        services.AddSingleton<PlanModChange>();
        services.AddSingleton<ReadOptionPicks>();
        services.AddSingleton<PlanTurnOn>();
        services.AddSingleton<RollBackModChange>();
        services.AddSingleton<UndoChangesTo>();
        services.AddSingleton<GetModStatus>();
        services.AddSingleton<ScanForAdoption>();
        services.AddSingleton<AdoptCandidate>();
        services.AddSingleton<PlanAdoption>();

        // One strategy per managed fix (ADR-0013). Add a fix by adding its IManagedFix here.
        services.AddSingleton<IManagedFix, LargeAddressAwareFix>();
        services.AddSingleton<IManagedFix, DxvkFix>();
        services.AddSingleton<ReadInstallState>();
        services.AddSingleton<PlanFix>();
        services.AddSingleton<ApplyFix>();
        services.AddSingleton<ReadGameProgramFiles>();
        services.AddSingleton<PlanGameProgramMod>();
        services.AddSingleton<ApplyGameProgramMod>();
        services.AddSingleton<GetGameProgramStatus>();
        services.AddSingleton<FindProgramsNotInEffect>();
        services.AddSingleton<FindMissingNeeds>();
        services.AddSingleton<GameProgramSteps>();
        services.AddSingleton<GetFixStatus>();
        services.AddSingleton<ReadGameProgramState>();

        return services;
    }

    /// <summary>Registers <i>Check with Nexus</i>. Only the test build for Nexus calls this (ADR-0074 §7).</summary>
    public static IServiceCollection AddNexusUseCases(this IServiceCollection services)
    {
        services.AddSingleton<GetNexusChecks>();
        services.AddSingleton<SetNexusAllowed>();
        services.AddSingleton<CheckDownloadWithNexus>();
        return services;
    }
}
