import json, os

P = r"C:\Users\jvane\Projekty\NOVA-OS\graphify-out\.graphify_chunk_03.json"
D = r"C:\Users\jvane\Projekty\NOVA-OS\Documentation"
B = D + r"\04_PROJECTS\BUILDER"
C = D + r"\04_PROJECTS\CONTROL_CENTER"
P04 = D + r"\04_PROJECTS\README.md"

BR = B + r"\README.md"; BA = B + r"\AGENTS.md"; BC = B + r"\CHANGELOG.md"
BD = B + r"\DEVELOPMENT_GUIDE.md"; BK = B + r"\KNOWN_ISSUES.md"
BP = B + r"\PROJECT_ARCHITECTURE.md"; BS = B + r"\PROJECT_STATUS.md"
BRM = B + r"\ROADMAP.md"; BT = B + r"\THIRD_PARTY_NOTICES.md"

CR = C + r"\README.md"; CA = C + r"\AGENTS.md"; CC_ = C + r"\CHANGELOG.md"
CD = C + r"\DEVELOPMENT_GUIDE.md"; CK = C + r"\KNOWN_ISSUES.md"
CP = C + r"\PROJECT_ARCHITECTURE.md"; CS = C + r"\PROJECT_STATUS.md"
CRM = C + r"\ROADMAP.md"

d = json.load(open(P, encoding="utf-8"))
nodes, edges, hyps = d["nodes"], d["edges"], d.get("hyperedges", [])
have = {n["id"] for n in nodes}

def N(nid, label, file, rationale=None, ft="document"):
    n = {"id": nid, "label": label, "file_type": ft, "source_file": file,
         "source_location": None, "source_url": None, "captured_at": None,
         "author": None, "contributor": None}
    if rationale:
        n["rationale"] = rationale
    return n

def C(nid, label, file, rationale=None):
    return N(nid, label, file, rationale, "concept")

def E(src, tgt, rel, cf="EXTRACTED", cs=1.0, sf=None, w=1.0):
    return {"source": src, "target": tgt, "relation": rel, "confidence": cf,
            "confidence_score": cs, "source_file": sf or "", "source_location": None, "weight": w}

def H(nid, label, ns, rel, sf, cs=1.0):
    return {"id": nid, "label": label, "nodes": ns, "relation": rel,
            "confidence": "EXTRACTED", "confidence_score": cs, "source_file": sf}

def add(nodes_, edges_, hyps_):
    for n in nodes_:
        if n["id"] not in have:
            nodes.append(n); have.add(n["id"])
    edges.extend(edges_)
    hyps.extend(hyps_)

# ---------------- BUILDER ----------------
B = []
B += [N("documentation_04_projects_builder_readme_nova_os_builder", "N\u00d8VA OS Builder project README", BR,
        "Project entry README for N\u00d8VA OS Builder: tagline, Milestone 1 status, tech stack and package versions, docs index, prerequisites and proprietary licensing."),
      C("documentation_04_projects_builder_readme_tagline", "Tagline: Your setup. Your experience.", BR),
      C("documentation_04_projects_builder_readme_milestone_status", "Milestone 1 status", BR),
      C("documentation_04_projects_builder_readme_tech_stack_versions", "Builder tech stack and package versions", BR),
      C("documentation_04_projects_builder_readme_docs_index", "Builder docs index", BR),
      C("documentation_04_projects_builder_readme_prerequisites", "Builder prerequisites", BR),
      C("documentation_04_projects_builder_readme_licensing", "Builder licensing (proprietary, all rights reserved)", BR)]
B += [N("documentation_04_projects_builder_project_architecture", "Builder project architecture", BP,
        "Architecture of the single-project MSIX WinUI 3 Builder app: entry points, MVVM, services, view models, models, NovaConfiguration persistence, DI, profile selection, dashboard state, localization, theme/fonts and build status."),
      C("documentation_04_projects_builder_project_architecture_single_project_msix", "Single-project MSIX WinUI 3 app (NovaOS.Builder.csproj)", BP),
      C("documentation_04_projects_builder_project_architecture_entry_points", "App.xaml.cs / MainWindow.xaml / MainPage.xaml entry points", BP),
      C("documentation_04_projects_builder_project_architecture_mvvm_source_generators", "MVVM via CommunityToolkit.Mvvm source generators", BP),
      C("documentation_04_projects_builder_project_architecture_builder_services", "Builder services: INavigationService, IProjectDataService, IConfigurationService", BP),
      C("documentation_04_projects_builder_project_architecture_builder_viewmodels", "Builder view models: Dashboard, Main, BuildConfiguration and placeholder view models", BP),
      C("documentation_04_projects_builder_project_architecture_builder_models", "Builder models: ActivityItem, BuildConfigInfo, ProjectStatus, WindowsSourceInfo, NovaConfiguration, NovaProfile", BP),
      C("documentation_04_projects_builder_project_architecture_configuration_model", "NovaConfiguration and NovaProfile fields (SchemaVersion, SelectedProfile, IsApplied, LastModified)", BP),
      C("documentation_04_projects_builder_project_architecture_configuration_persistence", "NovaConfiguration JSON persistence at ApplicationData.Current.LocalFolder/nova-config.json via source-generated JsonSerializerContext", BP),
      C("documentation_04_projects_builder_project_architecture_di_and_lifecycle", "DI via ViewModelLocator (singletons services, transients view models); App.OnLaunched calls IConfigurationService.Load() before window activation", BP),
      C("documentation_04_projects_builder_project_architecture_profile_selection", "BuildConfigurationViewModel.SelectProfile updates SelectedProfile, sets IsApplied=false and saves", BP),
      C("documentation_04_projects_builder_project_architecture_dashboard_state", "DashboardViewModel reads Current and maps SelectedProfile to a display string", BP),
      C("documentation_04_projects_builder_project_architecture_localization", "Localization via x:Uid across Strings/{cs-CZ,en-US,sk-SK}/Resources.resw", BP),
      C("documentation_04_projects_builder_project_architecture_theme_fonts", "ThemeResources.xaml merged in App.xaml and Exo2Variable.ttf referenced via ms-appx URI", BP),
      C("documentation_04_projects_builder_project_architecture_build_status", "Builder build status: Debug/Release success; trimmed Release blocked by pre-existing MSIX tooling (NETSDK1102)", BP)]
B += [N("documentation_04_projects_builder_project_status", "Builder project status", BS,
        "Milestone 1 status for N\u00d8VA OS Builder: implemented, partial/placeholder, and build status, including Windows image inspection, Build ISO generation, project persistence and known gaps."),
      C("documentation_04_projects_builder_project_status_milestone_scope", "Milestone 1 scope: Phase 1 + Visual Identity 2.0 + Design System 2.0 groundwork + Configuration Persistence Integration", BS),
      C("documentation_04_projects_builder_project_status_implemented_features", "Builder implemented features (WinUI 3/MVVM, 4-page NavigationView, theme, localization, profiles, configuration service, WindowsSourceViewModel)", BS),
      C("documentation_04_projects_builder_project_status_windows_image_inspection", "Windows image inspection implementation: SHA-256, Mount-DiskImage, DISM /Get-ImageInfo, edition/index discovery, parsing, elevated PowerShell, cleanup", BS),
      C("documentation_04_projects_builder_project_status_build_iso_generation", "Build ISO generation implementation: source ISO mount, robocopy, DISM /Mount-Image, profile marker, MSIX provisioning, /Unmount-Image /Commit, oscdimg, output SHA-256, manifest/history", BS),
      C("documentation_04_projects_builder_project_status_project_persistence", "Project persistence via IProjectService/ProjectService: JSON per project, index.json, CRUD", BS),
      C("documentation_04_projects_builder_project_status_windows_source_vm", "WindowsSourceViewModel: browse/inspect, edition list, selection persists to project, ChecksumCalculated set true", BS),
      C("documentation_04_projects_builder_project_status_partial_placeholders", "Builder partial/placeholder features: granular component selection, Recent Activity empty state, static project status data, SettingsViewModel placeholder", BS),
      C("documentation_04_projects_builder_project_status_windows_download_blocked", "WindowsDownloadViewModel: LoadReleases works; Download throws NotSupportedException (intentionally blocked, NOT_SUPPORTED)", BS),
      C("documentation_04_projects_builder_project_status_build_iso_runtime_limbs", "BuildIso runtime unverified limbs: mounted_check always true, oscdimg hardcoded path, no elevation handling for DISM mount", BS),
      C("documentation_04_projects_builder_project_status_build_status", "Builder build status: Debug and Release (PublishTrimmed=false) success; trimmed Release blocked by NETSDK1102", BS)]
B += [N("documentation_04_projects_builder_roadmap", "Builder roadmap", BRM,
        "Builder roadmap: completed scaffolding/MVVM/DI/navigation, theme and localization foundations, visual identity 2.0 groundwork; current design system 2.0, dashboard redesign, responsive layout; future serialization/inspection/ISO/startup/runtime work."),
      C("documentation_04_projects_builder_roadmap_completed", "Builder completed milestones", BRM),
      C("documentation_04_projects_builder_roadmap_current", "Builder current work: design system 2.0, dashboard redesign, responsive layout verification", BRM),
      C("documentation_04_projects_builder_roadmap_future", "Builder future work: configuration serialization, source image inspection, ISO generation only when safety allows, startup animation, runtime verification", BRM)]
B += [N("documentation_04_projects_builder_known_issues", "Builder known issues", BK,
        "Builder known issues: static mock/status data, unimplemented source inspection, safety-disabled ISO, placeholders, language restart requirement, pending brand glyph and no runtime visual verification."),
      C("documentation_04_projects_builder_known_issues_recent_activity_static", "Recent Activity uses static mock data; no real activity tracking", BK),
      C("documentation_04_projects_builder_known_issues_project_status_static", "Project status fields are static", BK),
      C("documentation_04_projects_builder_known_issues_source_image_not_implemented", "Source image inspection not implemented", BK),
      C("documentation_04_projects_builder_known_issues_iso_disabled_safety", "ISO generation disabled by safety policy", BK),
      C("documentation_04_projects_builder_known_issues_granular_components_placeholder", "Granular component selection placeholder only", BK),
      C("documentation_04_projects_builder_known_issues_language_restart", "Language change requires app restart (WinUI resource limitation)", BK),
      C("documentation_04_projects_builder_known_issues_sidebar_nought_glyph", "Sidebar simplified 'N\u00d8' glyph; proper brand symbol asset pending", BK),
      C("documentation_04_projects_builder_known_issues_no_runtime_verification", "No runtime visual verification performed in this environment", BK)]
B += [N("documentation_04_projects_builder_agents", "Builder agent working guide (AGENTS.md)", BA,
        "Builder working guide: WinApp CLI commands, the dotnet build/run plus winapp ui inspect/invoke/set-value/screenshot verification loop, discovering commands via --help/--cli-schema, and WinUI plugin skills installation."),
      C("documentation_04_projects_builder_agents_winapp_cli_commands", "WinApp CLI commands (run, find-ui, ui inspect/invoke/set-value/send-keys/ui screenshot, manifest, package/sign, cert)", BA),
      C("documentation_04_projects_builder_agents_development_workflow", "Agent development workflow: dotnet build, dotnet run, winapp ui inspect --interactive, invoke/set-value to exercise changes, inspect again, screenshot", BA),
      C("documentation_04_projects_builder_agents_discovering_commands", "Discovering WinApp CLI commands: winapp --help, <command> --help, winapp --cli-schema", BA),
      C("documentation_04_projects_builder_agents_winui_skills_install", "WinUI plugin skills installation (Copilot CLI marketplace microsoft/WinAppCli, winui@winappcli)", BA)]
B += [N("documentation_04_projects_builder_third_party_notices", "Builder third-party notices", BT,
        "Builder third-party notices: Windows App SDK and SDK BuildTools under Microsoft license, DI and CommunityToolkit.Mvvm under MIT, Exo 2 under SIL OFL 1.1, no other bundled assets."),
      C("documentation_04_projects_builder_third_party_notices_windowsappsdk_license", "Microsoft.WindowsAppSDK 2.7.2 \u2014 Microsoft Software License", BT),
      C("documentation_04_projects_builder_third_party_notices_mit_dependencies", "Microsoft.Extensions.DependencyInjection 11.0.1 and CommunityToolkit.Mvvm 8.4.2 \u2014 MIT", BT),
      C("documentation_04_projects_builder_third_party_notices_sdk_buildtools", "Microsoft.Windows.SDK.BuildTools \u2014 Microsoft", BT),
      C("documentation_04_projects_builder_third_party_notices_exo2_license", "Exo 2 font \u2014 SIL Open Font License 1.1 (see Assets/Fonts/OFL.txt)", BT),
      C("documentation_04_projects_builder_third_party_notices_no_other_assets", "No other third-party assets bundled", BT)]
B += [N("documentation_04_projects_builder_development_guide", "Builder development guide", BD,
        "Builder development guide: prerequisites (Windows 10/11, .NET 10 SDK, Windows App SDK 2.7.2, VS 2022+ with WinUI workload), the build command, and structure pointers."),
      C("documentation_04_projects_builder_development_guide_prerequisites", "Builder prerequisites", BD),
      C("documentation_04_projects_builder_development_guide_build_command", "Builder build command (dotnet build NovaOS.Builder/NovaOS.Builder.csproj)", BD),
      C("documentation_04_projects_builder_development_guide_structure", "Builder structure: PROJECT_ARCHITECTURE.md, Strings/{culture}/Resources.resw, Styles/ThemeResources.xaml", BD)]

B += [E("documentation_04_projects_builder_readme_nova_os_builder", "documentation_04_projects_builder_project_status", "references", sf=BR),
      E("documentation_04_projects_builder_readme_nova_os_builder", "documentation_04_projects_builder_project_architecture", "references", sf=BR),
      E("documentation_04_projects_builder_readme_nova_os_builder", "documentation_04_projects_builder_roadmap", "references", sf=BR),
      E("documentation_04_projects_builder_readme_nova_os_builder", "documentation_04_projects_builder_known_issues", "references", sf=BR),
      E("documentation_04_projects_builder_readme_nova_os_builder", "documentation_04_projects_builder_development_guide", "references", sf=BR),
      E("documentation_04_projects_builder_readme_nova_os_builder", "documentation_04_projects_builder_changelog", "references", sf=BR),
      E("documentation_04_projects_builder_readme_nova_os_builder", "documentation_04_projects_builder_agents", "references", sf=BR),
      E("documentation_04_projects_builder_readme_nova_os_builder", "documentation_04_projects_builder_third_party_notices", "references", sf=BR),
      E("documentation_04_projects_builder_development_guide", "documentation_04_projects_builder_project_architecture", "references", sf=BD),
      E("documentation_04_projects_builder_known_issues", "documentation_04_projects_builder_project_status", "references", sf=BK),
      E("documentation_04_projects_builder_roadmap", "documentation_04_projects_builder_project_status", "references", sf=BRM),
      E("documentation_04_projects_builder_roadmap", "documentation_04_projects_builder_project_architecture", "references", sf=BRM),
      E("documentation_04_projects_builder_project_architecture", "documentation_03_architecture_data_persistence_nova_configuration", "references", "INFERRED", 0.85, BP),
      E("documentation_04_projects_builder_project_architecture", "documentation_03_architecture_data_persistence_config_location", "references", "INFERRED", 0.85, BP),
      E("documentation_04_projects_builder_project_architecture", "documentation_03_architecture_data_persistence_projects_folder", "references", "INFERRED", 0.85, BP),
      E("documentation_04_projects_builder_project_status_windows_image_inspection", "documentation_03_architecture_architecture_principles_security_boundary", "references", "INFERRED", 0.75, BS),
      E("documentation_04_projects_builder_project_status_windows_download_blocked", "documentation_04_projects_builder_known_issues_iso_disabled_safety", "references", "INFERRED", 0.8, BS),
      E("documentation_04_projects_builder_known_issues_iso_disabled_safety", "documentation_03_architecture_architecture_principles_security_boundary", "references", "INFERRED", 0.85, BK)]

# ---------------- CONTROL CENTER ----------------
C2 = []
C2 += [N("documentation_04_projects_control_center_readme_nova_os_control_center", "N\u00d8VA OS Control Center project README", CR,
        "Project entry README for N\u00d8VA OS Control Center: tagline, Milestone 1 status, tech stack and package versions, docs index, prerequisites, proprietary licensing and the shared contracts/service layer it shares."),
      C("documentation_04_projects_control_center_readme_tagline", "Tagline: Your setup. Your experience.", CR),
      C("documentation_04_projects_control_center_readme_milestone_status", "Milestone 1 status", CR),
      C("documentation_04_projects_control_center_readme_tech_stack_versions", "Control Center tech stack and package versions", CR),
      C("documentation_04_projects_control_center_readme_docs_index", "Control Center docs index", CR),
      C("documentation_04_projects_control_center_readme_prerequisites", "Control Center prerequisites", CR),
      C("documentation_04_projects_control_center_readme_licensing", "Control Center licensing (proprietary, all rights reserved)", CR),
      C("documentation_04_projects_control_center_readme_shared_contracts_service_layer", "Sharing the N\u00d8VA OS shared contracts and service layer", CR)]
C2 += [N("documentation_04_projects_control_center_project_architecture", "Control Center project architecture", CP,
        "Architecture of the single-project MSIX WinUI 3 Control Center app: six singleton services, three implemented plus three placeholder view models, shared-contract models and JSON contexts, project persistence, system info collection, navigation routes, profile selection, dashboard state, localization, theme/fonts and build status."),
      C("documentation_04_projects_control_center_project_architecture_single_project_msix", "Single-project MSIX WinUI 3 app (NovaOS.ControlCenter.csproj)", CP),
      C("documentation_04_projects_control_center_project_architecture_entry_points", "App.xaml.cs / MainWindow.xaml / MainPage.xaml entry points", CP),
      C("documentation_04_projects_control_center_project_architecture_mvvm_source_generators", "MVVM via CommunityToolkit.Mvvm source generators", CP),
      C("documentation_04_projects_control_center_project_architecture_services_singletons", "Six services all singletons in ViewModelLocator: INavigationService, IProjectDataService, IConfigurationService, IProjectService, ISystemInfoService, ILocalizationService", CP),
      C("documentation_04_projects_control_center_project_architecture_viewmodels", "ViewModels (transients): Main/Dashboard/BuildConfiguration implemented; WindowsSource/BuildIso/Settings empty placeholders in PlaceholderViewModels.cs", CP),
      C("documentation_04_projects_control_center_project_architecture_models_shared_contracts", "Models incl. BuildProject family, HostSystemInfo/DriveInfoModel, WindowsSourceSelection and WindowsImageIndexInfo (from NovaOS.Shared.Contracts)", CP),
      C("documentation_04_projects_control_center_project_architecture_json_contexts", "NovaConfigurationJsonContext and BuildProjectJsonContext", CP),
      C("documentation_04_projects_control_center_project_architecture_configuration_model", "NovaConfiguration and NovaProfile fields (SchemaVersion, SelectedProfile, IsApplied, LastModified)", CP),
      C("documentation_04_projects_control_center_project_architecture_configuration_persistence", "NovaConfiguration JSON persistence at ApplicationData.Current.LocalFolder/nova-config.json via source-generated JsonSerializerContext", CP),
      C("documentation_04_projects_control_center_project_architecture_project_persistence", "ProjectService stores projects as JSON in LocalFolder/Projects/{id}.json plus index.json (CreateProject, LoadProjectAsync, SetCurrent); IProjectDataService returns static empty defaults", CP),
      C("documentation_04_projects_control_center_project_architecture_system_info", "SystemInfoService.GetHostSystemInfo: registry (ProductName, DisplayVersion, CurrentBuild), SoftwareProtectionPlatform, MEMORYSTATUSEX via kernel32, plus CPU/GPU/motherboard/BIOS/TPM/Defender/Firewall/drives", CP),
      C("documentation_04_projects_control_center_project_architecture_navigation_routes", "NavigationRoute enum (Dashboard, BuildWizard, Settings) with only these 3 routes registered; WindowsSource/BuildConfiguration/BuildIso/WizardCompletion pages exist but are not in the route map", CP),
      C("documentation_04_projects_control_center_project_architecture_profile_selection", "BuildConfigurationViewModel.SelectProfile updates SelectedProfile, sets IsApplied=false and saves", CP),
      C("documentation_04_projects_control_center_project_architecture_dashboard_state", "DashboardViewModel reads Current and maps SelectedProfile to a display string", CP),
      C("documentation_04_projects_control_center_project_architecture_localization", "Localization via x:Uid across Strings/{cs-CZ,en-US,sk-SK}/Resources.resw", CP),
      C("documentation_04_projects_control_center_project_architecture_theme_fonts", "ThemeResources.xaml merged in App.xaml and Exo2Variable.ttf referenced via ms-appx URI", CP),
      C("documentation_04_projects_control_center_project_architecture_build_status", "Control Center build status: Debug/Release success; trimmed Release blocked by pre-existing MSIX tooling (NETSDK1102)", CP)]
C2 += [N("documentation_04_projects_control_center_project_status", "Control Center project status", CS,
        "Milestone 1 status for N\u00d8VA OS Control Center: implemented features, partial/placeholder items, DISM/ISO/servicing explicitly non-functional by design, and build status."),
      C("documentation_04_projects_control_center_project_status_milestone_scope", "Milestone 1 scope: Phase 1 + Visual Identity 2.0 + Design System 2.0 groundwork + Configuration Persistence Integration; DISM/ISO pipelines intentionally inactive per safety rules", CS),
      C("documentation_04_projects_control_center_project_status_implemented_features", "Control Center implemented features (WinUI 3/MVVM, 4-page NavigationView, theme, localization, profiles, configuration service, IProjectService and ISystemInfoService singletons)", CS),
      C("documentation_04_projects_control_center_project_status_partial_placeholders", "Control Center partial/placeholder items: Build ISO generation, source image inspection, granular component selection, Recent Activity empty state, static project status data", CS),
      C("documentation_04_projects_control_center_project_status_non_functional_by_design", "Non-functional by design: DISM, ISO creation and Windows image servicing excluded by project safety constraints", CS),
      C("documentation_04_projects_control_center_project_status_project_status_static", "Project status data is static (ProjectStatus, BuildConfigInfo) with honest 'Not configured' defaults", CS),
      C("documentation_04_projects_control_center_project_status_build_status", "Control Center build status: Debug and Release (PublishTrimmed=false) success; trimmed Release blocked by NETSDK1102", CS)]
C2 += [N("documentation_04_projects_control_center_roadmap", "Control Center roadmap", CRM,
        "Control Center roadmap: completed scaffolding/MVVM/DI/navigation, theme and localization foundations, visual identity 2.0 groundwork and configuration serialization/persistence service; current design system 2.0, dashboard redesign, responsive layout; future inspection/ISO/startup/runtime work."),
      C("documentation_04_projects_control_center_roadmap_completed", "Control Center completed milestones (including Configuration serialization/persistence service: ConfigurationService, NovaConfigurationJsonContext, atomic JSON write)", CRM),
      C("documentation_04_projects_control_center_roadmap_current", "Control Center current work: design system 2.0, dashboard redesign, responsive layout verification", CRM),
      C("documentation_04_projects_control_center_roadmap_future", "Control Center future work: source image inspection pipeline, ISO generation only when safety constraints allow, startup animation, runtime verification and screenshots", CRM)]
C2 += [N("documentation_04_projects_control_center_known_issues", "Control Center known issues", CK,
        "Control Center known issues: static project status defaults, unimplemented source inspection, safety-disabled ISO/BuildIso placeholder, granular component placeholder, language restart requirement, pending brand glyph and no runtime visual verification."),
      C("documentation_04_projects_control_center_known_issues_static_project_status_fields", "Project status fields are static (IProjectDataService returns empty defaults; ProjectService is separate, CRUD-backed)", CK),
      C("documentation_04_projects_control_center_known_issues_source_image_placeholder", "Source image inspection not implemented (WindowsSourceViewModel is an empty placeholder)", CK),
      C("documentation_04_projects_control_center_known_issues_iso_disabled_placeholder", "ISO generation disabled by safety policy (BuildIsoViewModel is an empty placeholder; DISM/ISO excluded by design)", CK),
      C("documentation_04_projects_control_center_known_issues_granular_placeholder", "Granular component selection is placeholder only", CK),
      C("documentation_04_projects_control_center_known_issues_language_restart", "Language change requires app restart (WinUI resource limitation)", CK),
      C("documentation_04_projects_control_center_known_issues_sidebar_nought_glyph", "Sidebar simplified 'N\u00d8' glyph; proper brand symbol asset pending", CK),
      C("documentation_04_projects_control_center_known_issues_no_runtime_verification", "No runtime visual verification performed in this environment", CK)]
C2 += [N("documentation_04_projects_control_center_agents", "Control Center agent working guide (AGENTS.md)", CA,
        "Control Center working guide: WinApp CLI commands, the dotnet build/run plus winapp ui inspect/invoke/set-value/screenshot verification loop, discovering commands via --help/--cli-schema, and WinUI plugin skills installation."),
      C("documentation_04_projects_control_center_agents_winapp_cli_commands", "WinApp CLI commands (run, find-ui, ui inspect/invoke/set-value/send-keys/ui screenshot, manifest, package/sign, cert)", CA),
      C("documentation_04_projects_control_center_agents_development_workflow", "Agent development workflow: dotnet build, dotnet run, winapp ui inspect --interactive, invoke/set-value to exercise changes, inspect again, screenshot", CA),
      C("documentation_04_projects_control_center_agents_discovering_commands", "Discovering WinApp CLI commands: winapp --help, <command> --help, winapp --cli-schema", CA),
      C("documentation_04_projects_control_center_agents_winui_skills_install", "WinUI plugin skills installation (Copilot CLI marketplace microsoft/WinAppCli, winui@winappcli)", CA)]
C2 += [N("documentation_04_projects_control_center_changelog", "Control Center changelog", CC_,
        "Control Center changelog: 2026 Baseline entries for the initial scaffold, MVVM/DI/navigation, cosmic purple/graphite theme and Exo 2, localization, profile rework, InfoBar localization and the tagline."),
      C("documentation_04_projects_control_center_changelog_baseline_scaffold", "2026 Baseline: initial WinUI 3 project scaffold", CC_),
      C("documentation_04_projects_control_center_changelog_mvvm_di_navigation", "MVVM architecture, DI, navigation", CC_),
      C("documentation_04_projects_control_center_changelog_theme_exo2", "Cosmic purple/graphite theme, Exo 2 integration", CC_),
      C("documentation_04_projects_control_center_changelog_localization", "Localization: cs-CZ, en-US, sk-SK with OS detection and manual selector", CC_),
      C("documentation_04_projects_control_center_changelog_profiles_rework", "Build Configuration profiles reworked to Gaming / Gaming & Streaming / Everyday", CC_),
      C("documentation_04_projects_control_center_changelog_infobar_localization", "InfoBar localization (Czech per spec)", CC_),
      C("documentation_04_projects_control_center_changelog_tagline", "Tagline set to 'Your setup. Your experience.'", CC_)]
C2 += [N("documentation_04_projects_control_center_development_guide", "Control Center development guide", CD,
        "Control Center development guide: prerequisites (Windows 10/11, .NET 10 SDK, Windows App SDK 2.7.2, VS 2022+ with WinUI workload), the build command, and structure pointers."),
      C("documentation_04_projects_control_center_development_guide_prerequisites", "Control Center prerequisites", CD),
      C("documentation_04_projects_control_center_development_guide_build_command", "Control Center build command (dotnet build NovaOS.ControlCenter/NovaOS.ControlCenter.csproj)", CD),
      C("documentation_04_projects_control_center_development_guide_structure", "Control Center structure: PROJECT_ARCHITECTURE.md, Strings/{culture}/Resources.resw, Styles/ThemeResources.xaml", CD)]

C2 += [E("documentation_04_projects_control_center_readme_nova_os_control_center", "documentation_04_projects_control_center_project_status", "references", sf=CR),
      E("documentation_04_projects_control_center_readme_nova_os_control_center", "documentation_04_projects_control_center_project_architecture", "references", sf=CR),
      E("documentation_04_projects_control_center_readme_nova_os_control_center", "documentation_04_projects_control_center_roadmap", "references", sf=CR),
      E("documentation_04_projects_control_center_readme_nova_os_control_center", "documentation_04_projects_control_center_known_issues", "references", sf=CR),
      E("documentation_04_projects_control_center_readme_nova_os_control_center", "documentation_04_projects_control_center_development_guide", "references", sf=CR),
      E("documentation_04_projects_control_center_readme_nova_os_control_center", "documentation_04_projects_control_center_changelog", "references", sf=CR),
      E("documentation_04_projects_control_center_readme_nova_os_control_center", "documentation_04_projects_control_center_agents", "references", sf=CR),
      E("documentation_04_projects_control_center_readme_nova_os_control_center", "documentation_04_projects_control_center_third_party_notices", "references", sf=CR),
      E("documentation_04_projects_control_center_readme_nova_os_control_center", "documentation_04_projects_projects_readme_shared_contracts_folder", "references", "EXTRACTED", 1.0, CR),
      E("documentation_04_projects_control_center_development_guide", "documentation_04_projects_control_center_project_architecture", "references", sf=CD),
      E("documentation_04_projects_control_center_known_issues", "documentation_04_projects_control_center_project_status", "references", sf=CK),
      E("documentation_04_projects_control_center_roadmap", "documentation_04_projects_control_center_project_status", "references", sf=CRM),
      E("documentation_04_projects_control_center_project_architecture", "documentation_03_architecture_data_persistence_nova_configuration", "references", "INFERRED", 0.85, CP),
      E("documentation_04_projects_control_center_project_architecture", "documentation_03_architecture_data_persistence_config_location", "references", "INFERRED", 0.85, CP),
      E("documentation_04_projects_control_center_project_architecture", "documentation_03_architecture_data_persistence_projects_folder", "references", "INFERRED", 0.85, CP),
      E("documentation_04_projects_control_center_project_architecture_models_shared_contracts", "documentation_04_projects_projects_readme_shared_contracts_folder", "references", "INFERRED", 0.8, CP),
      E("documentation_04_projects_control_center_project_status_non_functional_by_design", "documentation_03_architecture_architecture_principles_security_boundary", "references", "INFERRED", 0.85, CS)]

# cross-file parity / similarity edges
CROSS = [
 ("documentation_04_projects_builder_readme_nova_os_builder", "documentation_04_projects_control_center_readme_nova_os_control_center", 0.8, BR),
 ("documentation_04_projects_builder_project_architecture", "documentation_04_projects_control_center_project_architecture", 0.8, BP),
 ("documentation_04_projects_builder_project_status", "documentation_04_projects_control_center_project_status", 0.8, BS),
 ("documentation_04_projects_builder_roadmap", "documentation_04_projects_control_center_roadmap", 0.8, BRM),
 ("documentation_04_projects_builder_agents", "documentation_04_projects_control_center_agents", 0.9, BA),
 ("documentation_04_projects_builder_changelog", "documentation_04_projects_control_center_changelog", 0.9, BC),
 ("documentation_04_projects_builder_development_guide", "documentation_04_projects_control_center_development_guide", 0.85, BD),
 ("documentation_04_projects_builder_third_party_notices", "documentation_04_projects_control_center_third_party_notices", 0.95, BT),
]
CROSS_IDS = {
 "documentation_04_projects_builder_changelog": "documentation_04_projects_builder_changelog",
}
# ensure builder changelog ids used above are consistent
for s, t, cs, sf in CROSS:
    edges.append(E(s, t, "semantically_similar_to", "INFERRED", cs, sf))

# ---------------- 04_PROJECTS README links ----------------
P04N = []
P04N += [E("documentation_04_projects_projects_readme_builder_folder", "documentation_04_projects_builder_readme_nova_os_builder", "references", sf=P04),
         E("documentation_04_projects_projects_readme_control_center_folder", "documentation_04_projects_control_center_readme_nova_os_control_center", "references", sf=P04),
         E("documentation_04_projects_projects_readme_project_documentation", "documentation_04_projects_builder_readme_nova_os_builder", "conceptually_related_to", "INFERRED", 0.75, P04),
         E("documentation_04_projects_projects_readme_project_documentation", "documentation_04_projects_control_center_readme_nova_os_control_center", "conceptually_related_to", "INFERRED", 0.75, P04)]

add(B, B + [] if False else [], [])
# the add helper takes (nodes, edges, hyps); calls below are explicit
add([x for x in B if "label" in x and x["id"].endswith(("_nova_os_builder", "_project_architecture", "_project_status", "_roadmap", "_known_issues", "_agents", "_third_party_notices", "_development_guide")) and x["file_type"] == "document"],
    [e for e in B if "source" in e], [])
add([x for x in C2 if x["file_type"] == "document"], [e for e in C2 if "source" in e], [])
add(P04N, [], [])

# ---------------- hyperedges ----------------
hyps += [
 H("documentation_04_projects_builder_documentation_set", "N\u00d8VA OS Builder documentation set",
   ["documentation_04_projects_builder_readme_nova_os_builder",
    "documentation_04_projects_builder_project_status",
    "documentation_04_projects_builder_project_architecture",
    "documentation_04_projects_builder_roadmap",
    "documentation_04_projects_builder_known_issues",
    "documentation_04_projects_builder_development_guide",
    "documentation_04_projects_builder_changelog",
    "documentation_04_projects_builder_agents",
    "documentation_04_projects_builder_third_party_notices"],
   "participate_in", BR),
 H("documentation_04_projects_control_center_documentation_set", "N\u00d8VA OS Control Center documentation set",
   ["documentation_04_projects_control_center_readme_nova_os_control_center",
    "documentation_04_projects_control_center_project_status",
    "documentation_04_projects_control_center_project_architecture",
    "documentation_04_projects_control_center_roadmap",
    "documentation_04_projects_control_center_known_issues",
    "documentation_04_projects_control_center_development_guide",
    "documentation_04_projects_control_center_changelog",
    "documentation_04_projects_control_center_agents",
    "documentation_04_projects_control_center_third_party_notices"],
   "participate_in", CR),
 H("documentation_04_projects_documentation_tree", "N\u00d8VA project documentation tree",
   ["documentation_04_projects_projects_readme_project_documentation",
    "documentation_04_projects_projects_readme_builder_folder",
    "documentation_04_projects_projects_readme_control_center_folder",
    "documentation_04_projects_builder_readme_nova_os_builder",
    "documentation_04_projects_control_center_readme_nova_os_control_center"],
   "participate_in", P04),
 H("documentation_04_projects_builder_configuration_persistence", "Builder configuration persistence and profile selection flow",
   ["documentation_03_architecture_data_persistence_nova_configuration",
    "documentation_03_architecture_data_persistence_json_serialization",
    "documentation_03_architecture_data_persistence_config_location",
    "documentation_04_projects_builder_project_architecture_configuration_model",
    "documentation_04_projects_builder_project_architecture_configuration_persistence",
    "documentation_04_projects_builder_project_architecture_di_and_lifecycle",
    "documentation_04_projects_builder_project_architecture_profile_selection",
    "documentation_04_projects_builder_project_architecture_dashboard_state"],
   "participate_in", BP),
 H("documentation_04_projects_control_center_configuration_persistence", "Control Center configuration persistence and profile selection flow",
   ["documentation_03_architecture_data_persistence_nova_configuration",
    "documentation_03_architecture_data_persistence_json_serialization",
    "documentation_03_architecture_data_persistence_config_location",
    "documentation_04_projects_control_center_project_architecture_configuration_model",
    "documentation_04_projects_control_center_project_architecture_configuration_persistence",
    "documentation_04_projects_control_center_project_architecture_project_persistence",
    "documentation_04_projects_control_center_project_architecture_profile_selection",
    "documentation_04_projects_control_center_project_architecture_dashboard_state"],
   "participate_in", CP),
 H("documentation_04_projects_safety_constrained_iso_pipeline", "Safety-constrained ISO/DISM pipeline status",
   ["documentation_04_projects_builder_project_status_windows_download_blocked",
    "documentation_04_projects_builder_project_status_build_iso_runtime_limbs",
    "documentation_04_projects_builder_known_issues_iso_disabled_safety",
    "documentation_04_projects_control_center_project_status_non_functional_by_design",
    "documentation_04_projects_control_center_known_issues_iso_disabled_placeholder"],
   "participate_in", BS),
 H("documentation_04_projects_static_project_status_data", "Static project status data and placeholders",
   ["documentation_04_projects_builder_known_issues_project_status_static",
    "documentation_04_projects_builder_project_status_partial_placeholders",
    "documentation_04_projects_control_center_known_issues_static_project_status_fields",
    "documentation_04_projects_control_center_project_status_partial_placeholders",
    "documentation_04_projects_control_center_project_status_project_status_static"],
   "participate_in", BK),
 H("documentation_04_projects_winapp_cli_workflows", "WinApp CLI development and verification workflow (Builder and Control Center)",
   ["documentation_04_projects_builder_agents_winapp_cli_commands",
    "documentation_04_projects_builder_agents_development_workflow",
    "documentation_04_projects_builder_agents_discovering_commands",
    "documentation_04_projects_control_center_agents_winapp_cli_commands",
    "documentation_04_projects_control_center_agents_development_workflow",
    "documentation_04_projects_control_center_agents_discovering_commands"],
   "participate_in", BA),
]

json.dump(d, open(P, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
print("nodes", len(d["nodes"]), "edges", len(d["edges"]), "hyp", len(d["hyperedges"]), "cov", len(d["coverage"]))
