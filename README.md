# GK Bone Steed (Graveyard Keeper mod)

A BepInEx 5 plugin that gives the Keeper a mount: a horse skeleton raised in the morgue. There's nothing to unlock; it's available from the start.

## In game

| Key / action | What it does |
|---|---|
| **H**, or click the steed slot left of the hotbar | Opens / closes the mount bank |
| **1** in the bank, or **Trot** | Rides at normal walking speed |
| **2** in the bank, or **Gallop** | Rides at 3x speed, wreathed in blue soul-fire |
| **Dismount** in the bank, or **Shift+H** | Gets off |
| Esc | Closes the bank |

* **Mount bank**: a small parchment panel above the slot showing each mount with an animated preview. The bone steed is the only mount for now; there's room for more.
* **Indoors**: you can't ride inside buildings, the cellar, the morgue, the church or the dungeon. Walking indoors gets you off automatically, and the slot is greyed out until you step outside.
* **Looks**: the steed is pixel art drawn in code, so there are no image files to ship. It has trot, gallop and idle animations, with side, front and back views. While riding, the Keeper sits astride with his boots in the stirrups and his hands on the reins.
* Using a tool, fighting and other actions hide the steed for a moment, then you're back in the saddle.

## Settings

`BepInEx/config/gkbonesteed.mount.cfg` is created on first launch. Restart the game after editing it.

| Setting | Default | What it does |
|---|---|---|
| `Keys.MountBank` | H | Key that opens the bank (Shift + it dismounts) |
| `Speed.Trot` / `Speed.Gallop` | 1 / 3 | Speed multipliers |
| `Riding.IndoorZones` | home, cellar, morgue, church, ... | Zone ids where riding isn't allowed. Any id containing `inside` or `dungeon` also counts |
| `Look.SteedSize` | 1.3 | How big the steed is drawn |
| `Look.RiderSeat` | 0.05 | Lower = the Keeper sits higher on the steed |
| `Look.GroundY` | -0.21 | Where the hooves meet the ground |

## Building

Needs the .NET SDK (8+). `dotnet build -c Release` builds and copies the DLL into
`<game>/BepInEx/plugins/GKBoneSteed/`. If the game is installed elsewhere, pass `-p:GameDir="D:\path\to\Graveyard Keeper"`.

## Uninstall

Delete `BepInEx/plugins/GKBoneSteed` and `BepInEx/config/gkbonesteed.mount.cfg`.
