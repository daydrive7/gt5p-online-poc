# Gran Turismo 5 Prologue Online Server PoC

This is an unofficial, standalone C#/.NET 8 server proof of concept for Gran Turismo 5 Prologue. Spec II and Spec III are separate server implementations with independent settings and data. The source exposes experimental handlers for discovery, sessions, rankings, replays and matchmaking. Game-client compatibility and feature coverage vary by version.

The sample discovery lists advertise three regions: Americas (`us`), Europe (`eu`), and Japan (`jp`). The UK is grouped under Europe.

| Version | Project directory | Default HTTP URL |
| --- | --- | --- |
| Spec II | spec-ii | http://127.0.0.1:8180 |
| Spec III | spec-iii | http://127.0.0.1:8181 |

## Tested game editions

- EU Spec II physical copy, without the Spec III upgrade
- EU Spec III digital copy (previous testing)
- EU Spec III physical disc (BCES00104, disc version 03.00), tested in RPCS3 with News, Online Time Trial, and rankings in Online and Arcade

Online races remain untested. GT-TV playback and My Page weather/calendar display still need in-game verification on the updated build.

## Run locally

Install the .NET 8 SDK, enter the project directory for the version you want, and run:

    dotnet run --project Gt5pOnlineServer.csproj

From another terminal, request /init/regionlist.xml or /init/eu/serverlist.xml on the corresponding URL. Both projects use Entity Framework Core for data access. Each starts with an in-memory database. Set the ConnectionStrings__GrimDb environment variable to use PostgreSQL for persistent storage.

These builds are for controlled local testing. The HTTP listener binds to loopback by default, and DNS, TLS, dynamic weather and the experimental real-time UDP listener are opt-in. The admin interface has no authentication and can display client data. Keep the server on an isolated test network if you configure it for console access.

Each Spec includes examples for server discovery, event listings and definitions, news categories, and weather cities. The event catalogues and news examples show the formats used by these builds. Each news example links a category and list to news item 500. Edit the corresponding `resources/news/500.xml` to change the announcement. GT-TV examples in `resources/tv` show a category, list, and illustrative video metadata for each Spec. The example contains placeholder sizes and an empty content key. Compatible video, descriptors and artwork must be supplied separately, and playback has not been verified. Console testing requires a separately configured compatible client.

## Spec III disc testing

The supported disc target is the European Spec III release (`BCES00104`). The game list shows application version `01.00`, and the boot log reports disc `VERSION=03.00`. Check both the disc version and the `EMAIN.SELF` PPU hash in the boot log, since the earlier European disc uses the same title ID.

For RPCS3 on the same PC as the server, start the Spec III project on its default HTTP port `8181`. Copy `spec-iii/patches/BCES00104_patch.yml` into RPCS3's `patches` folder, keeping the filename. Open Manage → Game Patches, enable both **Spec III disc local server** entries, and boot the disc. The game can load `EMAIN.SELF` from the disc or from installed game data. Each patch changes the server URL at runtime for one of those executables.

The EU disc and digital releases use the same Spec III service. The default initial and localized server lists advertise the address and port from `Server__HostIp` and `Server__HttpPort`. Regional and localized XML overrides still take precedence. A shared `resources/serverlist.xml` with its own `grim_http` entry supplies the advertised endpoint directly.

The localized Online menu uses the shared native event catalog under `spec-iii/resources/event/native/`. The starter catalog includes the Suzuka East Integra Time Trial on board `1073741847`, scheduled through December 31, 2026 UTC. Add native event documents to that catalog for both editions, or supply regional overrides under `resources/event/<region>/<locale>/`.

The Spec III log records one line per HTTP request by default. To focus on discovery and login, set `Server__HttpLogPathPrefixes__0=/init`, `Server__HttpLogPathPrefixes__1=/data2/init`, and `Server__HttpLogPathPrefixes__2=/ap/ticket`. Failed responses are always logged. Set `Server__DetailedHttpLogging=true` to include request headers and bodies for the selected paths.

## Credits and license

The server source is available under the MIT License. Credit to Nenkai for [Grimoire](https://github.com/Nenkai/Grimoire) and its work on the Grim protocol, including the NP ticket format, XML envelopes, and route shapes used as references for this project. Grimoire's MIT notice is included in THIRD-PARTY-NOTICES.md. See LICENSE for this project's license.

Gran Turismo is a trademark of its respective owner. This community project is unaffiliated with Sony Interactive Entertainment or Polyphony Digital.
