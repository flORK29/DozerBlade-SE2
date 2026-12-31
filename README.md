# DozerBlade/Planierschild – Terrain Leveler for Space Engineers 2

![Heavy blades, 5 m and 10 m](bilder/Heavy.png)

**[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3867282929)** · [Deutsch](#deutsch)

Blades for your rover that turn bumpy ground into a flat surface while you drive.

> **The mod needs the launch option `-loadScripts`.** It turns on scripts for *all* mods you load, so only use script mods from sources you trust.

## Features

| Blade | Width | Height | Levels a strip of |
|---|---|---|---|
| DozerBlade/Planierschild | 5 m | 1 m | about 6 m |
| DozerBlade/Planierschild 10 m | 10 m | 1 m | about 11 m |
| DozerBlade/Planierschild Heavy 5 m | 5 m | 2 m | about 6 m |
| DozerBlade/Planierschild Heavy 10 m | 10 m | 2 m | about 11 m |

- Cuts up to 1.5 m above and fills up to 2.5 m below the plane
- Mode 1: level surface. Mode 2: sloped like the blade
- Switch modes in the control panel or with a toolbar action in the cockpit
- The frame of the Heavy blades takes the block color

![Heavy blade in four colors](bilder/Heavy_Farben.png)

## How to use

1. Mount the blade at the front of your rover.
2. Put the action **Control** of the blade on the cockpit toolbar and select it, just like a drill.
3. **Right-click** sets the height at the lower edge of the blade. It is kept until the next right-click.
4. **Hold the left mouse button** and drive forward at up to 10 m/s.

| Mode 1: level | Mode 2: sloped |
|---|---|
| ![Mode 1: the surface is always level](bilder/Modus_1_waagerecht.png) | ![Mode 2: the surface has the tilt of the blade](bilder/Modus_2_schraeg.png) |

Tested in single player only. Changes to the terrain are permanent, so back up your world first.

**Planned:** filling will need dirt or stone from the inventory, like a drill in reverse.

## What is in here

| Folder | Content |
|---|---|
| `SE2Grader/` | Mod project: models, icons, block menu entries, texts |
| `werkzeug/Scripts/` | The scripts (C#): leveling, controls, voxel access, control panel |
| `werkzeug/*.ps1`, `*.bat` | Build and test scripts for Windows, made for the author's own use |
| `Workshop/` | Title and description of the Workshop page |

The block definitions are generated from the Mod SDK while building and are not part of this repository.

## License

**All rights reserved, for viewing only.** See [LICENSE.md](LICENSE.md). Parts of `Panel.cs` are under xianson's license, see [THIRD-PARTY.md](THIRD-PARTY.md).

This mod was made with the help of AI (Claude). It is not affiliated with Keen Software House.

---

## Deutsch

Schilde für deinen Rover, die holprigen Boden beim Fahren in eine ebene Fläche verwandeln.

> **Die Mod braucht die Startoption `-loadScripts`.** Sie schaltet Skripte für *alle* geladenen Mods ein. Nutze Skript-Mods nur aus Quellen, denen du vertraust.

- Vier Schilde: normal und Heavy, jeweils 5 m oder 10 m breit
- Trägt bis 1,5 m über der Ebene ab und füllt bis 2,5 m darunter auf
- Modus 1: waagerecht. Modus 2: schräg wie das Schild
- Modus umschalten im Control Panel oder als Aktion im Cockpit
- Der Rahmen der Heavy-Schilde nimmt die Blockfarbe an

**So geht es**

1. Schild vorne an den Rover bauen.
2. Aktion **Control** des Schilds auf die Cockpit-Leiste legen und auswählen, genau wie beim Bohrer.
3. **Rechtsklick** legt die Höhe an der Unterkante des Schilds fest. Sie gilt bis zum nächsten Rechtsklick.
4. **Linke Maustaste halten** und mit bis zu 10 m/s vorwärts fahren.

Die Schemabilder zu beiden Modi stehen oben im englischen Teil, sie sind zweisprachig beschriftet.

Nur im Einzelspieler getestet. Änderungen am Gelände sind dauerhaft, sichere deine Welt vorher.

**Geplant:** Auffüllen soll nur noch mit Erde oder Stein aus dem Inventar gehen, wie ein Bohrer, nur rückwärts.

**Lizenz:** Alle Rechte vorbehalten, nur zum Ansehen. Siehe [LICENSE.md](LICENSE.md) und [THIRD-PARTY.md](THIRD-PARTY.md).

Die Mod ist mit Hilfe von KI (Claude) entstanden und gehört nicht zu Keen Software House.
