# Building from source (contributors)

Normal players should use a verified self-contained Windows executable from [GitHub Releases](https://github.com/WillDeVos/wow-retail-singleplayer/releases). They do not need Python, a compiler or Windows Scheduled Tasks.

## Native launcher — Windows

Install the official .NET 10 SDK, then run in the repository root:

    dotnet restore native-launcher/WoWRetailLauncher.csproj --runtime win-x64
    dotnet publish native-launcher/WoWRetailLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false

This builds a standalone WPF executable. The project's Windows GitHub Actions workflow also builds it and runs source-only/synthetic-data QA. Bundled SSH.NET is licensed separately; see native-launcher/THIRD-PARTY-NOTICES.md.

## Original TrinityCore server

The original server is developed from the public [WillDeVos/TrinityCore](https://github.com/WillDeVos/TrinityCore) fork, which tracks original TrinityCore master. The approved pinned revision is held in config/upstream.lock. Source updates are reviewed before adoption. GitHub-hosted Windows and Ubuntu runners compile the original source and test dependencies and database-only behavior.

Public game server releases will need correctly packaged original worldserver/bnetserver binaries, runtime dependencies, configs, corresponding GPL source and actual client/server compatibility. No complete gameplay-compatible stable release is currently published.

## Source tests

The repository includes independent C++ and Python test modules for release packaging and safety. They are developer tools, not dependencies of the native Windows launcher.

    cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
    cmake --build build --parallel 2
    ctest --test-dir build --output-on-failure

Original retail assets, credentials, extracted maps, database backups and private SSH keys must remain outside GitHub. See [the release policy](RELEASES.md) and [launcher instructions](NATIVE-LAUNCHER.md).
