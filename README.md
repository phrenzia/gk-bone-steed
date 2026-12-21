# GK Bone Steed (Graveyard Keeper mod)

A BepInEx 5 plugin that gives the Keeper a mount: a horse skeleton raised in the morgue. There's nothing to unlock; it's available from the start.

## In game

| Key / action | What it does |
|---|---|
| **H**, or click the steed slot left of the hotbar | Gets on or off the bone steed |

* **Speed**: riding is 2x walking speed, at a gallop wreathed in blue soul-fire.
* **Interacting gets you off**: talking, gathering, using a tool or workbench, fishing or fighting all put you back on foot. You stay on foot until you press **H** again.
* **Indoors**: you can't ride inside buildings, the cellar, the morgue, the church or the dungeon. Walking indoors gets you off, and the slot is greyed out until you step outside.
* **Looks**: the steed is pixel art drawn in code, so there are no image files to ship. It has gallop and idle animations, with side, front and back views. While riding, the Keeper sits astride with his boots in the stirrups and his hands on the reins. The slot has a gold frame while you're riding.

## Settings

`BepInEx/config/gkbonesteed.mount.cfg` is created on first launch. Restart the game after editing it.

| Setting | Default | What it does |
|---|---|---|
| `Keys.Mount` | H | Key that gets you on or off |
| `Speed.Riding` | 2 | Speed multiplier while riding |
| `Riding.IndoorZones` | home, cellar, morgue, church, ... | Zone ids where riding isn't allowed. Any id containing `inside` or `dungeon` also counts |
| `Look.SteedSize` | 1.3 | How big the steed is drawn |
| `Look.RiderSeat` | 0.05 | Lower = the Keeper sits higher on the steed |
| `Look.GroundY` | -0.21 | Where the hooves meet the ground |

## Building

Needs the .NET SDK (8+). `dotnet build -c Release` builds and copies the DLL into
`<game>/BepInEx/plugins/GKBoneSteed/`. If the game is installed elsewhere, pass `-p:GameDir="D:\path\to\Graveyard Keeper"`.

## Uninstall

Delete `BepInEx/plugins/GKBoneSteed` and `BepInEx/config/gkbonesteed.mount.cfg`.
