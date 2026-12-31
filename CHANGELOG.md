# Changelog

## Version 1.0.1
* Under the hood cleanup and small fixes; portal rules unchanged.
* `itemgate status` now shows the real tier state for admins with AdminBypass on, instead of the bypassed one.
* Tier config changes are re-parsed only for synced settings; client-only hint settings no longer rebuild the tier tables.
* Startup log warns when two tiers share the same GlobalKey (only the first one gets the unlock announcement).
* Slightly cheaper portal checks (cart lookup cached per frame, bag item location string built only for blocked items).

## Version 1.0.0
* Initial release.
* Item gate by boss tiers (T0–T7): biome ores and metals start teleporting once the biome's boss is beaten.
* Portal hints, accurate tooltips and icons, tier-unlock announcements, `itemgate status` command.
* Stands down automatically when the full BossGatedPortals is installed.
