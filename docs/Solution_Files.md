# Reference for the non-code files of the solution

- 📁 **`build/`** — C# programs (file-based apps) in folders by topic, a POSIX shell script and the inputs of the Linux packages; recipes in [Publish.md](Publishing/Publish.md).
  - 📁 **`Development/`**
    - 📁 **`Analysis/`**
      - 💻 [`gen-analyzer-report.cs`](../build/Development/Analysis/gen-analyzer-report.cs) — the findings of the latest run of the analyzers as a Markdown table.
      - 💻 [`report-analyzers.cs`](../build/Development/Analysis/report-analyzers.cs) — the findings of the latest run of the analyzers, grouped by rule.
      - 💻 [`run-analyzers.cs`](../build/Development/Analysis/run-analyzers.cs) — the run of every analyzer.
    - 💻 [`gen-app-icons.cs`](../build/Development/gen-app-icons.cs) — makes the icon files of the application from `Logo.svg`.
  - 📁 **`Installer/`** — run by the builds of the installers.
    - 💻 [`gen-license-rtf.cs`](../build/Installer/gen-license-rtf.cs) — `LICENSE` → `src/Setup/LICENSE.rtf`.
    - 💻 [`get-msi-product-code.cs`](../build/Installer/get-msi-product-code.cs) — the ProductCode of the `.msi`, for the bundle.
  - 📁 **`Publishing/`**
    - 📁 **`Packaging/`**
      - 💻 [`delete-package.cs`](../build/Publishing/Packaging/delete-package.cs) — deletes a package of an earlier run.
      - 💻 [`pack-dmg.cs`](../build/Publishing/Packaging/pack-dmg.cs) — the disk image for macOS.
      - 💻 [`pack-pkg.cs`](../build/Publishing/Packaging/pack-pkg.cs) — the installer for macOS.
      - 💻 [`pack-portable-linux.cs`](../build/Publishing/Packaging/pack-portable-linux.cs) — the portable `.tar.gz` for Linux.
      - 💻 [`pack-portable-macos.cs`](../build/Publishing/Packaging/pack-portable-macos.cs) — the portable `.zip` for macOS.
      - 💻 [`pack-portable-win.cs`](../build/Publishing/Packaging/pack-portable-win.cs) — the portable `.zip` for Windows.
      - 💻 [`reveal-package.cs`](../build/Publishing/Packaging/reveal-package.cs) — shows a package in the file manager.
      - 💻 [`verify-app-signature.cs`](../build/Publishing/Packaging/verify-app-signature.cs) — checks the signature of the macOS application.
    - 💻 [`bin-obj-clean.cs`](../build/Publishing/bin-obj-clean.cs) — deletes `bin` and `obj` of every project, for a build from scratch.
    - 💻 [`gen-release-notes.cs`](../build/Publishing/gen-release-notes.cs) — release notes from the template.
    - 💻 [`gen-third-party-notices.cs`](../build/Publishing/gen-third-party-notices.cs) — generates `THIRD-PARTY-NOTICES.txt`.
    - 💻 [`update-dotnet-runtime.cs`](../build/Publishing/update-dotnet-runtime.cs) — pins the bundle to the latest .NET runtime patch.
  - 📁 **`Shared/`** — code the programs include.
    - 📁 **`Analysis/`**
      - 💻 [`AnalyzerRun.cs`](../build/Shared/Analysis/AnalyzerRun.cs) — a run of the analyzers and its files.
      - 💻 [`Finding.cs`](../build/Shared/Analysis/Finding.cs) — a finding of an analyzer.
      - 💻 [`FindingGrouper.cs`](../build/Shared/Analysis/FindingGrouper.cs) — groups the findings by rule.
      - 💻 [`FindingParser.cs`](../build/Shared/Analysis/FindingParser.cs) — reads the findings from the output of a run.
      - 💻 [`MessageKind.cs`](../build/Shared/Analysis/MessageKind.cs) — a kind of message of a rule.
      - 💻 [`Place.cs`](../build/Shared/Analysis/Place.cs) — a place of a finding.
      - 💻 [`ReportPatterns.cs`](../build/Shared/Analysis/ReportPatterns.cs) — the patterns of the findings and their messages.
      - 💻 [`RuleGroup.cs`](../build/Shared/Analysis/RuleGroup.cs) — the findings of one rule.
      - 💻 [`SimilarMessages.cs`](../build/Shared/Analysis/SimilarMessages.cs) — joins messages that differ in a few words.
    - 📁 **`Packaging/`**
      - 💻 [`MacApp.cs`](../build/Shared/Packaging/MacApp.cs) — the published macOS application.
      - 💻 [`Package.cs`](../build/Shared/Packaging/Package.cs) — a package: its file and the published files it is made of.
      - 💻 [`PackageKind.cs`](../build/Shared/Packaging/PackageKind.cs) — the packages the recipes make.
      - 💻 [`PackageOptions.cs`](../build/Shared/Packaging/PackageOptions.cs) — the options of the programs.
      - 💻 [`PortableFiles.cs`](../build/Shared/Packaging/PortableFiles.cs) — the files of a portable application for Windows and Linux.
    - 📁 **`Testing/`**
      - 💻 [`MutationReports.cs`](../build/Shared/Testing/MutationReports.cs) — reads the reports of Stryker.
      - 💻 [`ReportedMutant.cs`](../build/Shared/Testing/ReportedMutant.cs) — a mutant of a report.
      - 💻 [`StrykerPaths.cs`](../build/Shared/Testing/StrykerPaths.cs) — the files that a mutation run leaves.
      - 💻 [`StrykerRun.cs`](../build/Shared/Testing/StrykerRun.cs) — the latest mutation run and its projects.
    - 💻 [`BuildProperties.cs`](../build/Shared/BuildProperties.cs) — the properties of the application that `Directory.Build.props` sets.
    - 💻 [`ExternalTool.cs`](../build/Shared/ExternalTool.cs) — runs command-line tools.
    - 💻 [`ProjectProperties.cs`](../build/Shared/ProjectProperties.cs) — the properties of a project as MSBuild evaluates them.
    - 💻 [`RepositoryPaths.cs`](../build/Shared/RepositoryPaths.cs) — the root of the repository and the path of the program that runs.
  - 📁 **`Testing/`**
    - 💻 [`join-stryker-reports.cs`](../build/Testing/join-stryker-reports.cs) — one report of all projects of the latest mutation run.
    - 💻 [`report-stryker.cs`](../build/Testing/report-stryker.cs) — the scores of the latest mutation run.
    - 💻 [`run-stryker.cs`](../build/Testing/run-stryker.cs) — the mutation run.
  - ⚙️ [`app.metainfo.xml`](../build/app.metainfo.xml) — AppStream metadata for software centres.
  - ⚙️ [`app.pupnet.conf`](../build/app.pupnet.conf) — PupNet configuration.
  - ⚙️ [`Directory.Packages.props`](../build/Directory.Packages.props) — the version of every NuGet package that only the programs take.
  - 💻 [`post-publish.sh`](../build/post-publish.sh) — opens the published files to every user before PupNet packs them.
- 📁 **`docs/`**
  - 📁 **`Design/`**
    - 📄 [`Architecture.md`](Design/Architecture.md) — the projects, their topics and the references between them.
    - 📄 [`Encryption_Format.md`](Design/Encryption_Format.md) — the layout of encrypted data.
  - 📁 **`Development/`**
    - 📄 [`App_Icon.md`](Development/App_Icon.md) — changing the application icon.
    - 📄 [`Code_Analysis.md`](Development/Code_Analysis.md) — the analyzers of the build, the levels of their rules and the report of their findings.
    - 📄 [`Database_Migrations.md`](Development/Database_Migrations.md) — EF Core migration commands.
    - 📄 [`Development_Setup.md`](Development/Development_Setup.md) — setting up Linux and macOS to build from source.
    - 📄 [`File_Based_App_Package_Updates.md`](Development/File_Based_App_Package_Updates.md) — finding updates of the packages that only the programs of `build` take.
    - 📄 [`MacOS_Intel_Build.md`](Development/MacOS_Intel_Build.md) — building the macOS app on an Intel Mac with an older Xcode.
    - 📄 [`Markup_Formatting.md`](Development/Markup_Formatting.md) — how the markup keeps the format of XAML Styler, with the extension or without it.
  - 📁 **`Images/`**
    - 🖼️ `*.png` — screenshots for [`README.md`](../README.md).
  - 📁 **`Publishing/`**
    - 📁 **`PupNet_Instructions/`**
      - 📄 [`1_Setup.md`](Publishing/PupNet_Instructions/1_Setup.md) — stage 1: the WSL environment.
      - 📄 [`2_Build.md`](Publishing/PupNet_Instructions/2_Build.md) — stage 2: building the packages.
    - 📄 [`GitHub_Release.md`](Publishing/GitHub_Release.md) — checklist for publishing a release.
    - 📄 [`Publish.md`](Publishing/Publish.md) — building the distributables for Windows, Linux and macOS.
    - 📄 [`release-notes.template.md`](Publishing/release-notes.template.md) — release description template.
  - 📁 **`Testing/`**
    - 📄 [`Debugging_Tests.md`](Testing/Debugging_Tests.md) — how to run `Debug All Tests` without stops on expected exceptions.
    - 📄 [`Stryker_Mutation_Testing.md`](Testing/Stryker_Mutation_Testing.md) — running and reading the mutation tests.
  - 📄 [`Solution_Files.md`](Solution_Files.md) — this file; `SolutionFilesReferenceTests` checks it against the solution.
- 📁 **`Solution Items/`** — a virtual folder; the files live in the repository root.
  - 📁 **`.config/`**
    - ⚙️ [`dotnet-ef.json`](../.config/dotnet-ef.json) — default options of `dotnet ef`: the migrations project.
    - ⚙️ [`dotnet-tools.json`](../.config/dotnet-tools.json) — local .NET tools.
  - 📁 **`.github/`**
    - 📁 **`ISSUE_TEMPLATE/`**
      - ⚙️ [`bug_report.yml`](../.github/ISSUE_TEMPLATE/bug_report.yml) — bug report form.
      - ⚙️ [`config.yml`](../.github/ISSUE_TEMPLATE/config.yml) — issue form settings.
      - ⚙️ [`feature_request.yml`](../.github/ISSUE_TEMPLATE/feature_request.yml) — feature request form.
    - 📁 **`workflows/`**
      - ⚙️ [`ci.yml`](../.github/workflows/ci.yml) — build and tests on Windows, Linux and macOS, and a start of the universal macOS app on Apple Silicon.
    - 📄 [`CODE_OF_CONDUCT.md`](../.github/CODE_OF_CONDUCT.md) — code of conduct.
    - 📄 [`CONTRIBUTING.md`](../.github/CONTRIBUTING.md) — how to contribute.
    - 📄 [`PULL_REQUEST_TEMPLATE.md`](../.github/PULL_REQUEST_TEMPLATE.md) — pull request template.
    - ⚙️ [`release.yml`](../.github/release.yml) — categories of the generated release notes.
    - 📄 [`SECURITY.md`](../.github/SECURITY.md) — security policy.
  - 📁 **`.vscode/`** — VS Code only.
    - ⚙️ [`launch.json`](../.vscode/launch.json) — launch configurations.
    - ⚙️ [`settings.json`](../.vscode/settings.json) — workspace settings.
    - ⚙️ [`tasks.json`](../.vscode/tasks.json) — build tasks.
  - ⚙️ [`.editorconfig`](../.editorconfig) — code style and naming rules.
  - ⚙️ [`.gitattributes`](../.gitattributes) — line ending normalisation.
  - ⚙️ [`.gitignore`](../.gitignore) — what stays out of the repository, after the [`VisualStudio.gitignore`](https://github.com/github/gitignore/blob/main/VisualStudio.gitignore) template.
  - ⚙️ [`.globalconfig`](../.globalconfig) — levels of the analyzer rules whose findings lie outside the C# files.
  - ⚙️ [`BannedSymbols.txt`](../BannedSymbols.txt) — the API no project calls.
  - ⚙️ [`CodeMetricsConfig.txt`](../CodeMetricsConfig.txt) — the thresholds of the code metrics rules, such as the cyclomatic complexity of a method.
  - ⚙️ [`DataOrganizerApp.Tests.slnf`](../DataOrganizerApp.Tests.slnf) — the projects the tests build, without macOS and the installers.
  - ⚙️ [`Directory.Build.props`](../Directory.Build.props) — version, names and assembly metadata of the application, C# settings shared by the projects.
  - ⚙️ [`Directory.Build.targets`](../Directory.Build.targets) — settings that depend on the target framework of a project.
  - ⚙️ [`Directory.Packages.props`](../Directory.Packages.props) — the version of every NuGet package but those that only the programs of `build` take.
  - ⚙️ [`global.json`](../global.json) — the .NET SDK the repository builds with.
  - ⚖️ [`LICENSE`](../LICENSE) — Apache 2.0.
  - ⚖️ [`NOTICE`](../NOTICE) — the notice Apache 2.0 requires.
  - ⚙️ [`nuget.config`](../nuget.config) — the package source.
  - 📄 [`README.md`](../README.md) — the repository front page.
  - ⚙️ [`ResXManager.config.xml`](../ResXManager.config.xml) — settings of the ResXManager extension for this solution.
  - ⚙️ [`Settings.XamlStyler`](../Settings.XamlStyler) — XAML formatting rules; guard tests check the markup against them.
  - ⚙️ [`stryker-config.json`](../stryker-config.json) — shared settings of the mutation runs.
  - ⚖️ [`THIRD-PARTY-NOTICES.txt`](../THIRD-PARTY-NOTICES.txt) — third-party licences; generated, never edited by hand.
- 📁 **`src/`** — the projects of the application.
  - ⚙️ [`BannedSymbols.txt`](../src/BannedSymbols.txt) — the API the application does not call, on top of the list of every project.
  - ⚙️ [`Directory.Build.props`](../src/Directory.Build.props) — settings shared by the projects of the application.
- 📁 **`tests/`** — the test projects.
  - ⚙️ [`BannedSymbols.txt`](../tests/BannedSymbols.txt) — the API no test calls, on top of the list of every project.
  - ⚙️ [`BannedSymbols.UnitTests.txt`](../tests/BannedSymbols.UnitTests.txt) — the API no unit test calls: the disk.
  - ⚙️ [`Directory.Build.props`](../tests/Directory.Build.props) — packages and settings shared by the test projects.

**Project files** — not part of the tree above.

**`AvaloniaEdit.Localization`**

- ⚙️ [`SR.ru.resx`](../src/AvaloniaEdit.Localization/SR.ru.resx) — Russian texts of the AvaloniaEdit search panel.

**`DataOrganizer.Desktop`**

- ⚙️ [`app.manifest`](../src/DataOrganizer.Desktop/app.manifest) — Windows application manifest.

**`DataOrganizer.MacOS`**

- ⚙️ [`Info.plist`](../src/DataOrganizer.MacOS/Info.plist) — `.app` bundle metadata.
- ⚙️ [`Roots.xml`](../src/DataOrganizer.MacOS/Roots.xml) — trimmer roots for publishing.
- 🖼️ `Logo.icns` — application icon for macOS; generated, never edited by hand, checked by a guard test.

**`DataOrganizer.Shared`**

- ⚙️ [`Strings.resx`](../src/DataOrganizer.Shared/Properties/Strings.resx) — interface strings, English.
- ⚙️ [`Strings.ru.resx`](../src/DataOrganizer.Shared/Properties/Strings.ru.resx) — interface strings, Russian.

**`DataOrganizer.UI`**

- 🖼️ `Assets/Logo.ico` — application icon; generated, never edited by hand, checked by a guard test.
- 🖼️ `Assets/Logo.svg` — the source of the application icons; vector icon for the Linux packages.
- 🖼️ `Assets/Logo.256.png` — raster icon for AppImage; generated, never edited by hand, checked by a guard test.
- 🖼️ `Assets/Background.jpg` — background of a record card.

---

📁 folder · 📄 documentation · ⚙️ configuration · 💻 script · ⚖️ legal · 🖼️ images
