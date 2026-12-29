> **Moved:** Execution now lives in the shared [Kenshi Mods by Jame](https://github.com/teppuM/Kenshi-Mods-by-Jame/tree/main/execution) repository. Please report new issues on the [shared issue tracker](https://github.com/teppuM/Kenshi-Mods-by-Jame/issues) and find future releases on the [shared releases page](https://github.com/teppuM/Kenshi-Mods-by-Jame/releases).

# Execution

A code mod for [MeitouClient](https://meitou.kenshi.wiki) that lets your characters execute enemies who have been knocked unconscious, or cut off their arms and legs.

It only works in MeitouClient. The original Kenshi ignores it.

## What it does

- Right-click a knocked-out or play-dead character who is not in your squad and choose **Violence...**. A menu opens in its place: Execute, Execute all, Left Arm, Right Arm, Both Arms, Left Leg, Right Leg, Both Legs and All Limbs. Limbs that are already gone are greyed out, and a prosthetic counts as gone (take it from their inventory instead).
- **Execute**: the nearest eligible selected character walks over and chops at the body until it dies. Turn on **Group executions** under Settings → Mods → Execution to send every eligible selected character after the same target with one Execute order. Someone only playing dead gets up when the first executioner reaches them.
- **Execute all**: queues one-off execution orders for the clicked body plus every downed hostile lying in the immediate skirmish area around it (plus nearby downed neutrals only when **Execute Neutrals** is on, never your own faction or allies). Multiple selected characters split the nearby bodies among themselves (or move through the pile together with **Group executions** on) and stop once finished without adding a permanent Executing job.
- **A limb**: the same, but every swing goes at that limb, and the executioner stops the moment it comes off. Limbs come off this way even with the game's Dismemberment option set to Never; that setting still holds for every other hit. Losing a limb makes the victim bleed badly, so without first aid they can bleed to death.
- Hold Shift when you choose Violence... to give the selected characters the **Executing** job instead. Like any other job, they carry it out on their own when nothing more important is going on, finishing off downed bodies nearby after a fight.
- With **Group executions** on, the Executing job gives idle squadmates the nearest eligible unclaimed target first. When there are no eligible unclaimed targets in range, they can join the nearest execution already underway. Any number of eligible squadmates can help.
- The swing depends on what the executioner holds: a big overhead chop with heavy weapons, hackers, blunt weapons, polearms and sabres, a downward combo with katanas, and a low kick bare-handed.
- Every swing is a real hit. How hard it lands depends on the executioner's weapon, skill and strength, and the victim's armor still counts. A weak character may need many swings, and the victim can wake up and crawl away before it is over.
- Executing someone is murder. Guards of law-abiding factions who see it put a bounty on you and come to arrest you. Witnesses whose faction is at war with the victim's don't care, and killing bandits is no crime. Every swing also counts against you with the victim's faction, just like hitting a downed body in a fight.
- Cutting off a limb is assault, with a smaller bounty. If the victim later bleeds to death, it becomes murder: at once if their faction already wants you for the assault, otherwise only if someone sees you.
- Executing and maiming give no skill experience.

## Squad AI option

In the squad overview's AI tab, beside Heal Allies and Rescue Allies:

- **Execute Neutrals**: off (the default), the Executing job only takes hostiles: factions at war with you and anyone who fought your squad. On, it also takes downed neutrals, everyone except your own faction and its allies. Their factions will turn against you, and guards who see it will call it murder. The option is saved with each game. The orders from the Violence... menu are never limited.

## Languages

Works in English, Russian, French, Spanish and Simplified Chinese, following the language the game is set to.

## Install

1. Download the zip from the Releases page and unzip it into Kenshi's `mods` folder, so that you have `Kenshi\mods\Execution\Execution.mod`, `Execution.dll`, `Execution.Chooser.dll` and `meitou.json`.
2. Turn it on in the MeitouClient launcher's mod list.

Or subscribe on the Steam Workshop and turn it on the same way.

The mod works on MeitouClient 0.21.0 and newer, including the nightly builds with the reworked AI from 2026-11-21 on (tested on 0.22.1 and the 0.22.2 nightly of 2026-11-21). Those nightlies changed how a mod registers a job, so the mod carries both ways and uses the one the running game has: `Execution.Chooser.dll` holds the newer one. It uses the game's own mod hooks for its menu row, its AI tab option, its job and its swings, and patches none of the game's code. On an older version MeitouClient tells you it was built for a different version instead of loading it; for MeitouClient 0.17.4 to 0.20, use Execution 0.5.0.

## Saves

Saves stay readable by the original game: MeitouClient saves the Executing job in its place in the job list under keys of its own, and an execution in progress is not saved. An Executing job in a save made with Execution 0.5.0 or older is dropped when the save loads; give the job again with Shift + Violence...

## Building

Build with the .NET 11 SDK against official MeitouClient releases, in two steps: `dotnet build Execution.csproj -c Release -p:MeitouBin=<the oldest release it supports, 0.21.0>/`, then `dotnet build chooser/Execution.Chooser.csproj -c Release -p:ChooserBin=<a release with the chooser registry, the 0.22.2 nightly of 2026-11-21 or newer>/`. Ship `bin/Release/Execution.dll` and `chooser/bin/Release/Execution.Chooser.dll` together. Build `Execution.dll` against the oldest release: a mod compiled against a newer game does not load in an older one. A self-built MeitouClient won't do: its files carry a different version number, and a mod built against them won't load in the official releases.

## License

GNU General Public License, version 3 or (at your option) any later version, the same as MeitouClient. See [LICENSE](LICENSE).
