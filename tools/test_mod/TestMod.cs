using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CombatExtended;
using ModularWeapons2;
using MW2Patch_CombatExtended;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MW2CE.Test;

/// <summary>Advances the test once per frame. The test outlives the load, which replaces this component.</summary>
public class Runner(Game _) : GameComponent
{
    private static IEnumerator flow;

    public override void GameComponentUpdate()
    {
        if (Current.ProgramState != ProgramState.Playing || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null)
            return;
        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
        flow ??= WeaponTest.Run();
        bool more = false;
        WeaponTest.Try(WeaponTest.Current, WeaponTest.BetweenChecks, () => more = flow.MoveNext());
        if (!more)
            WeaponTest.Finish();
    }
}

/// <summary>
/// Tests the weapons in test-request.txt and writes one line per result: state, weapon, check and detail,
/// separated by tabs. The states are ok, FAIL and "not covered". Features are found from components and verbs.
/// </summary>
public static class WeaponTest
{
    // Other components can add behavior that this test does not know.
    private static readonly HashSet<Type> KnownComps = new()
    {
        typeof(CompAmmoUser), typeof(CompFireModes), typeof(CompEquippable), typeof(CompForbiddable), typeof(CompQuality),
        typeof(CompArt), typeof(CompBiocodable), typeof(CompStyleable), typeof(CompColorable), typeof(CompModularWeapon),
        typeof(BipodComp), typeof(CompUnderBarrel), typeof(CompM72StackCompatibility),
    };
    private static readonly string Folder = GenFilePaths.SaveDataFolderPath;
    private static readonly StreamWriter Output = new(Path.Combine(Folder, "results.partial.txt")) { AutoFlush = true };
    private static readonly List<string> Errors = new();
    private static bool finished;
    public const string BetweenChecks = "between checks";
    /// <summary>The weapon whose late effects can still cause errors between two checks.</summary>
    public static string Current = "";
    private static Pawn pawn;
    private static ThingWithComps weapon;

    private static CompModularWeapon Slots => weapon.TryGetComp<CompModularWeapon>();
    private static CompAmmoUser Ammo => weapon.TryGetComp<CompAmmoUser>();
    private static CompUnderBarrel Second => weapon.TryGetComp<CompUnderBarrel>();
    private static Verb Verb => weapon.TryGetComp<CompEquippable>().PrimaryVerb;
    private static bool HasMagazine => Ammo?.Props.ammoSet != null && Ammo.Props.magazineSize > 0;
    private static bool HasSecond => Second?.Props.propsUnderBarrel != null;
    private static bool UsesSecond => Second?.usingUnderBarrel == true;
    private static bool SharesMagazine => HasSecond && Second.Props.oneAmmoHolder;
    /// <summary>What the second side should be, read from the attached launcher or the weapon's definition.</summary>
    private static CompProperties_UnderBarrel SecondProps =>
        Slots.AttachedParts.Select(part => part?.GetModExtension<MW2PartsExtension_CEUnderbarrel>()?.underBarrelProps)
            .FirstOrDefault(props => props != null) ?? weapon.def.GetCompProperties<CompProperties_UnderBarrel>();
    private static bool SecondHasMagazine => SecondProps.propsUnderBarrel is { ammoSet: not null, magazineSize: > 0 };
    private static AmmoSetDef FirstAmmoSet =>
        Slots.AttachedParts.Select(part => part?.GetModExtension<MW2PartsExtension_CEAmmoUser>()?.ammoSetOverride)
            .FirstOrDefault(set => set != null) ?? weapon.def.GetCompProperties<CompProperties_AmmoUser>()?.ammoSet;
    private static int FirstMagazine => (HasSecond ? Second.CompPropsAmmo : Ammo.Props).magazineSize;
    private static string Parts => string.Join("+", Slots.AttachedParts.Where(part => part != null).Select(part => part.defName));

    private static void Write(string state, string name, string check, string detail) =>
        Output.WriteLine($"{state}\t{name}\t{check}\t{detail.Replace("\r", "").Replace("\n", " | ").Replace("\t", " ")}");

    /// <summary>Runs one check. It fails if it returns a problem, throws or causes an error in the log.</summary>
    public static void Try(string name, string check, Action action) => Try(name, check, () => { action(); return ""; });

    private static void Try(string name, string check, Func<string> action)
    {
        string problem;
        try
        {
            problem = action();
        }
        catch (Exception e)
        {
            problem = e.ToString();
        }
        lock (Errors)
        {
            problem = string.Join("; ", Errors.Distinct().Take(3).Prepend(problem).Where(text => text != ""));
            Errors.Clear();
        }
        // Steps that belong to no weapon, and the time between checks, are reported only when something is wrong.
        if (problem != "" || name != "" && check != BetweenChecks)
            Write(problem == "" ? "ok" : "FAIL", name, check, problem);
        Log.ResetMessageCount();
    }

    public static void Finish()
    {
        if (finished)
            return;
        finished = true;
        Output.Close();
        File.Move(Path.Combine(Folder, "results.partial.txt"), Path.Combine(Folder, "results.txt"));
        Application.Quit();
    }

    public static IEnumerator Run()
    {
        if (finished)
            yield break;
        Errors.AddRange(Log.Messages.Where(message => message.type == LogMessageType.Error).Select(message => message.text));
        Try("", "startup", () => "");
        Application.logMessageReceivedThreaded += (text, _, type) =>
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert)
                lock (Errors)
                    Errors.Add(text);
        };
        Prepare();
        yield return null;
        var tested = new List<ThingWithComps>();
        foreach (string name in File.ReadAllLines(Path.Combine(Folder, "test-request.txt")).Where(line => line != ""))
        {
            weapon = null;
            Current = name;
            Try(name, "parts and firing", () => TestWeapon(name));
            foreach (object frame in LateEffects())
                yield return frame;
            if (weapon is { Destroyed: false } && Slots != null)
            {
                Idle();
                pawn.equipment.Remove(weapon);
                // Away from the shots of the next weapons.
                GenPlace.TryPlaceThing(weapon, pawn.Position + new IntVec3(0, 0, -20), pawn.Map, ThingPlaceMode.Near);
                tested.Add(weapon);
                if (HasSecond)
                    Try(name, "copy", () => tested.Add(CopyWithFirstSide()));
            }
        }
        Current = "";
        string id = pawn.ThingID;
        // Rain that starts or ends changes how fast weapons on the ground wear.
        WeatherManager weather = pawn.Map.weatherManager;
        weather.curWeather = weather.lastWeather = WeatherDefOf.Clear;
        // Weapons on the ground wear, so read the values just before saving.
        var saved = tested.ToDictionary(thing => thing.ThingID, thing =>
        {
            weapon = thing;
            return (def: thing.def.defName, state: State(), values: Values());
        });
        Try("", "save", () => GameDataSaveLoader.SaveGame("test"));
        yield return null;
        GameDataSaveLoader.LoadGame("test");
        // Loading starts after this frame, and MW2 refreshes the parts in the frames after it.
        for (int i = 0; i < 10; i++)
            yield return null;
        Try("", "load", () => "");
        pawn = Find.CurrentMap.mapPawns.AllPawnsSpawned.First(p => p.ThingID == id);
        var loaded = pawn.Map.listerThings.AllThings.Where(thing => saved.ContainsKey(thing.ThingID)).ToDictionary(thing => thing.ThingID);
        foreach ((string key, var before) in saved)
        {
            Try(before.def, "save and load", () =>
            {
                weapon = (ThingWithComps)loaded[key];
                return State() != before.state ? $"{before.state} became {State()}"
                    : Difference(before.values, Values()) is var changed and not "" ? changed : CheckSide();
            });
        }
        // Firing takes time, in which the other weapons wear. So compare all of them first.
        foreach ((string key, var before) in saved)
        {
            Current = before.def;
            Try(before.def, "firing after loading", () =>
            {
                weapon = (ThingWithComps)loaded[key];
                weapon.DeSpawn();
                Equip();
                if (Unsupported() != null)
                    return "";
                string problem = Fire();
                if (!HasSecond)
                    return problem;
                // Both sides were saved loaded, so fire both before reloading.
                Switch();
                return problem + Labeled("after switching", Fire()) + ReloadAndFire();
            });
            foreach (object frame in LateEffects())
                yield return frame;
        }
    }

    /// <summary>The tested weapon is saved with its second side selected. A copy with the same parts is saved with the first.</summary>
    private static ThingWithComps CopyWithFirstSide()
    {
        IReadOnlyList<ModularPartsDef> parts = Slots.AttachedParts;
        weapon = (ThingWithComps)GenSpawn.Spawn(ThingMaker.MakeThing(weapon.def, weapon.Stuff), weapon.Position + new IntVec3(1, 0, 0), pawn.Map);
        int slots = Slots.MountAdapters.Count;
        for (int i = 0; i < slots; i++)
            Attach(Slots.MountAdapters[i], parts[i]);
        Fill();
        return weapon;
    }

    /// <summary>
    /// Waits until nothing flies or explodes any more. CE launches the fragments of an explosion in up to ten portions, one per
    /// frame and not per tick, and does not stop when the game is replaced. So one frame without a projectile is not
    /// enough: a portion can hit something at once. Any projectile can explode and start the count again.
    /// </summary>
    private static IEnumerable LateEffects()
    {
        ListerThings things = pawn.Map.listerThings;
        Thing Active() => things.ThingsInGroup(ThingRequestGroup.Projectile).Concat(things.ThingsOfDef(CE_ThingDefOf.ExplosionCE)).FirstOrDefault();
        for (int quiet = 0; quiet < 12; quiet++)
        {
            if (Active() != null)
            {
                quiet = 0;
                if (!TickUntil(() => Active() == null, 2500))
                    throw new InvalidOperationException($"{Active()} is still active");
            }
            yield return null;
        }
    }

    private static void Prepare()
    {
        DebugSettings.enableStoryteller = false;
        DebugSettings.enableRandomMentalStates = false;
        Map map = Find.CurrentMap;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(map.Center, 30, true).Where(cell => cell.InBounds(map)))
        {
            Clear(map, cell);
            map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
            map.roofGrid.SetRoof(cell, null);
            map.fogGrid.Unfog(cell);
        }
        map.weatherManager.curWeather = WeatherDefOf.Clear;
        pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
            forceGenerateNewPawn: true, mustBeCapableOfViolence: true));
        pawn.story.traits.allTraits.Clear();
        GenSpawn.Spawn(pawn, map.Center, map);
    }

    private static void Clear(Map map, IntVec3 cell)
    {
        foreach (Thing thing in cell.GetThingList(map).ToList())
            if (thing is not Pawn && !thing.Destroyed && thing.def.destroyable)
                thing.Destroy();
    }

    private static void Idle()
    {
        // The whole test takes more than a day in the game, and a tired or hungry pawn stops shooting.
        foreach (Need need in pawn.needs.AllNeeds)
            need.CurLevelPercentage = 1;
        pawn.TryGetComp<CompInventory>()?.UpdateInventory();
        pawn.jobs.StopAll();
        pawn.stances.CancelBusyStanceHard();
    }

    private static bool TickUntil(Func<bool> done, int limit)
    {
        for (int i = 0; i < limit && !done(); i++)
            Find.TickManager.DoSingleTick();
        return done();
    }

    private static void Equip()
    {
        // Ancient ruins on the random map hold enemies. The game does not list sleeping ones as pawns of the map.
        foreach (Thing thing in pawn.Map.listerThings.AllThings.Where(thing => thing is Pawn or Hive or Building_Casket && thing != pawn).ToList())
            thing.Destroy();
        pawn.health.RemoveAllHediffs();
        Idle();
        pawn.equipment.DestroyAllEquipment();
        pawn.equipment.AddEquipment(weapon);
        pawn.drafter.Drafted = true;
        Idle();
    }

    private static string TestWeapon(string name)
    {
        ThingDef def = ThingDef.Named(name);
        weapon = (ThingWithComps)ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
        // CE applies the values of a folded bipod when a weapon appears on the map, as every weapon in a real game does.
        GenSpawn.Spawn(weapon, pawn.Position, pawn.Map);
        weapon.DeSpawn();
        Equip();
        if (Slots == null || Slots.MountAdapters.Count == 0)
            return "it has no slots";
        foreach (ThingComp comp in weapon.AllComps.Where(comp => !KnownComps.Contains(comp.GetType())))
            Write("not covered", name, comp.GetType().Name, "a component that the test does not know");
        // MW2's own weapons start with parts, some of which cannot be removed. Other weapons must start without.
        if (def.modContentPack.PackageId == "kaitorisenkou.modularweapons2")
        {
            Write("not covered", name, "parts", "MW2's own weapon starts with parts, so only its magazines are changed");
            return TestMagazines();
        }
        var problems = new List<string>();
        Fill();
        Dictionary<string, string> bare = Values();
        int slots = Slots.MountAdapters.Count;
        for (int i = 0; i < slots; i++)
            TestSlot(Slots.MountAdapters[i], bare, problems);
        string unsupported = Unsupported();
        if (HasSecond && unsupported != null)
            Write("not covered", name, "second barrel or magazine", unsupported);
        else if (HasSecond)
        {
            TestSecondSide(slots, problems);
            problems.Add(Labeled("workbench", OpenWorkbench()));
        }
        if (unsupported != null)
            Write("not covered", name, "firing", unsupported);
        else
            problems.Add(Labeled("without parts", ReloadAndFire()));
        // One part in every slot. A launcher or a bipod comes first, because it adds a function.
        for (int i = 0; i < slots; i++)
        {
            MountAdapterClass mount = Slots.MountAdapters[i];
            Attach(mount, mount.GetAttatchableParts().Where(part => part != null)
                .OrderByDescending(part => part.HasModExtension<MW2PartsExtension_CEUnderbarrel>())
                .ThenByDescending(part => part.HasModExtension<MW2PartsExtension_CEBipod>())
                .ThenBy(part => part.defName, StringComparer.Ordinal).FirstOrDefault());
        }
        if (Slots.AttachedParts.Take(slots).Any(part => part == null))
            problems.Add($"a slot stays empty: {Parts}");
        if (unsupported == null)
            problems.Add(Labeled("with a part in each slot", ReloadAndFire()));
        // Save with the second side selected, which is the harder case.
        Fill(HasSecond);
        if (HasSecond)
            weapon.TryGetComp<CompFireModes>().CurrentFireMode = weapon.TryGetComp<CompFireModes>().AvailableFireModes.Last();
        return string.Join("; ", problems.Where(problem => problem != ""));
    }

    private static string Labeled(string label, string problem) => problem == "" ? "" : $"{label}: {problem}";

    /// <summary>Attaches and removes every part, with the given side selected. Other slots can hold a launcher.</summary>
    private static void TestSlot(MountAdapterClass mount, Dictionary<string, string> bare, List<string> problems, bool second = false)
    {
        string others = Parts;
        List<ModularPartsDef> parts = mount.GetAttatchableParts().Where(part => part != null).ToList();
        if (parts.Count == 0)
            problems.Add($"{mount.mountDef.defName} accepts no part");
        foreach (ModularPartsDef part in parts)
        {
            string other = AmmoState(true), problem = "";
            string rounds = ChangeMagazine(() => Attach(mount, part));
            var launcher = part.GetModExtension<MW2PartsExtension_CEUnderbarrel>();
            var bipod = part.GetModExtension<MW2PartsExtension_CEBipod>();
            if (!Slots.AttachedParts.Contains(part) || Slots.AttachedParts.Count(p => p != null) != (others == "" ? 1 : 2))
                problem = $"was not attached, the weapon has {Parts}";
            else if (!second && Difference(bare, Values()) == "")
                problem = "changes no value";
            else if (launcher != null && Second?.Props != launcher.underBarrelProps)
                problem = "does not give the weapon its launcher";
            else if (bipod != null && weapon.TryGetComp<BipodComp>()?.Props.catDef != bipod.categoryDef)
                problem = "does not give the weapon its bipod";
            else
                problem = CheckSide();
            if (problem == "")
                problem = rounds;
            if (problem == "" && launcher != null)
                problem = TestLauncher(mount, part, bare, problems);
            // Remove a part for another caliber or a larger magazine with that magazine full.
            if (part.HasModExtension<MW2PartsExtension_CEAmmoUser>())
                Fill(second);
            rounds = ChangeMagazine(() => Attach(mount, null));
            if (problem == "" && Parts != others)
                problem = $"was not removed, the weapon has {Parts}";
            if (problem == "")
                problem = rounds;
            if (problem == "" && launcher == null && AmmoState(true) != other)
                problem = $"changed the second side from {other} to {AmmoState(true)}";
            if (problem == "")
                problem = CheckSide();
            // Ammunition has weight, so compare with the same rounds as before.
            Fill(second);
            if (problem == "")
                problem = Labeled("after removal", Difference(bare, Values()));
            if (problem != "")
                problems.Add($"{(second ? "second side selected, " : "")}{(others == "" ? "" : others + " with ")}{part.defName} {problem}");
        }
    }

    /// <summary>Replaces every magazine with every other one, with each side selected if the weapon accepts a launcher.</summary>
    private static string TestMagazines()
    {
        static bool IsLauncher(ModularPartsDef part) => part?.HasModExtension<MW2PartsExtension_CEUnderbarrel>() == true;
        if (Slots.MountAdapters.FirstOrDefault(mount => mount.GetAttatchableParts().Any(IsLauncher)) is { } launcher)
            Attach(launcher, launcher.GetAttatchableParts().First(IsLauncher));
        var problems = new List<string>();
        MountAdapterClass magazine = Slots.MountAdapters.First(mount => mount.GetAttatchableParts().Any(part => part?.HasModExtension<MW2PartsExtension_CEAmmoUser>() == true));
        foreach (bool second in HasSecond ? new[] { false, true } : new[] { false })
            foreach (ModularPartsDef from in magazine.GetAttatchableParts().ToList())
                foreach (ModularPartsDef to in magazine.GetAttatchableParts().Where(part => part != from).ToList())
                {
                    Attach(magazine, from);
                    Fill(second);
                    problems.Add(Labeled($"{(second ? "second side selected, " : "")}{from?.defName ?? "no part"} replaced by {to?.defName ?? "no part"}",
                        ChangeMagazine(() => Attach(magazine, to)) + CheckSide()));
                }
        Fill(HasSecond);
        return string.Join("; ", problems.Where(problem => problem != ""));
    }

    /// <summary>Changes a part. Rounds of the first side that still fit must stay, and the others must return to the inventory.</summary>
    private static string ChangeMagazine(Action change)
    {
        if (Ammo == null)
        {
            change();
            return "";
        }
        pawn.inventory.DestroyAll();
        string before = AmmoState(false);
        (AmmoDef ammo, int count) = Side(false);
        change();
        (AmmoDef newAmmo, int newCount) = Side(false);
        bool fits = ammo == null || FirstAmmoSet.ammoTypes.Any(link => link.ammo == ammo);
        int stays = fits ? Math.Min(count, FirstMagazine) : 0;
        int returned = ammo == null ? 0 : pawn.inventory.Count(ammo) * ammo.ammoCount;
        pawn.inventory.DestroyAll();
        return newCount == stays && returned == count - stays && (fits ? newAmmo == ammo : FirstAmmoSet.ammoTypes.Any(link => link.ammo == newAmmo))
            ? "" : $"changed the ammunition from {before} to {AmmoState(false)} and returned {returned}, but {stays} fit";
    }

    /// <summary>Changes the parts in all free slots with each side selected.</summary>
    private static void TestSecondSide(int slots, List<string> problems)
    {
        foreach (bool second in new[] { false, true })
        {
            Fill(second);
            if (CheckSide() is var problem and not "")
                problems.Add(problem);
            Dictionary<string, string> bare = Values();
            for (int i = 0; i < slots; i++)
                if (Slots.AttachedParts[i] == null)
                    TestSlot(Slots.MountAdapters[i], bare, problems, second);
        }
        Fill();
    }

    /// <summary>Tests an attached launcher, and that nothing of it remains after its removal.</summary>
    private static string TestLauncher(MountAdapterClass mount, ModularPartsDef part, Dictionary<string, string> bare, List<string> problems)
    {
        if (Second.UnderBarrelMagCount != 0)
            return $"is attached with {AmmoState(true)}";
        TestSecondSide(Slots.MountAdapters.Count - part.AdditionalAdapters.Count, problems);
        // The launcher's rounds must return to the inventory. The first side must be selected and keep its own.
        string Change(ModularPartsDef next, bool selected = false)
        {
            pawn.inventory.DestroyAll();
            string first = AmmoState(false);
            AmmoDef chosen = selected ? Side(false).ammo : Ammo.SelectedAmmo;
            (AmmoDef ammo, int count) = Side(true);
            Attach(mount, next);
            int returned = ammo == null ? 0 : pawn.inventory.Count(ammo) * ammo.ammoCount;
            pawn.inventory.DestroyAll();
            string fault = returned != count ? $"returned {returned} of {count} {ammo?.defName}. " : "";
            if (UsesSecond || HasSecond != (next != null) || Second.CompGetGizmosExtra().Any() != (next != null))
                return fault + $"leaves its function: second side selected {UsesSecond}, ammunition set {Ammo.Props.ammoSet.defName}";
            if (AmmoState(false) != first || Ammo.SelectedAmmo != chosen)
                return fault + $"changed the first side from {first} to {AmmoState(false)} with {Ammo.SelectedAmmo?.defName} chosen";
            if (Side(true).count != 0)
                return fault + $"leaves {AmmoState(true)}";
            if (next == null)
            {
                Fill();
                return fault + Difference(bare, Values());
            }
            Switch();
            if (SecondProps.propsUnderBarrel.ammoSet.ammoTypes.All(link => link.ammo != Ammo.CurrentAmmo))
                fault += $"the new launcher expects {Ammo.CurrentAmmo?.defName}. ";
            return fault + CheckSide();
        }
        var faults = new List<string> { OpenWorkbench(), Labeled("after removal at the workbench", Change(null)) };
        // The work takes time, in which the player can still use the switch and reload.
        foreach (ModularPartsDef next in mount.GetAttatchableParts().Where(next => next != part && next?.HasModExtension<MW2PartsExtension_CEUnderbarrel>() == true).Prepend(null))
            foreach ((bool selected, bool loaded) in new[] { (false, false), (false, true), (true, false), (true, true) })
            {
                Attach(mount, part);
                Fill(true);
                if (!loaded)
                    Ammo.CurMagCount = 0;
                if (!selected)
                {
                    Switch();
                    Ammo.SelectedAmmo = FirstAmmoSet.ammoTypes[0].ammo;
                }
                faults.Add(Labeled((next == null ? "removed" : $"replaced by {next.defName}") + (loaded ? " loaded" : " empty")
                    + (selected ? " while it is selected" : ""), Change(next, selected)));
            }
        string problem = string.Join(", ", faults.Where(fault => fault != ""));
        // Leave a weapon that the next checks can use, with an empty launcher.
        Attach(mount, part);
        OpenWorkbench();
        return problem;
    }

    /// <summary>
    /// Runs what this patch does when the workbench window opens. It must unload both sides into the inventory and select
    /// the first. So a launcher is removed empty, and its rounds are returned.
    /// </summary>
    private static string OpenWorkbench()
    {
        Fill(true);
        var loaded = new Dictionary<AmmoDef, int>();
        foreach ((AmmoDef ammo, int count) in SharesMagazine ? new[] { Side(true) } : new[] { Side(false), Side(true) })
            loaded[ammo] = loaded.GetValueOrDefault(ammo) + count;
        pawn.inventory.DestroyAll();
        MW2Mod.CEBreakPoint_PostOpenGunsmith(weapon);
        Idle();
        string problem = UsesSecond || Side(false).count + Side(true).count != 0
            ? $"left the first side with {AmmoState(false)} and the second with {AmmoState(true)}, second side selected {UsesSecond}. " : "";
        foreach ((AmmoDef ammo, int count) in loaded)
            if (pawn.inventory.Count(ammo) * ammo.ammoCount != count)
                problem += $"returned {pawn.inventory.Count(ammo)} of {count} {ammo.defName}. ";
        pawn.inventory.DestroyAll();
        return problem;
    }

    /// <summary>Presses CE's button that selects the other side.</summary>
    private static void Switch()
    {
        ((Command_Action)Second.CompGetGizmosExtra().Single()).action();
        Idle();
    }

    /// <summary>
    /// Compares the selected side with the definition. Parts change the verb of a second side only if it fires through the
    /// main barrel. This patch marks those weapons, and CE marks two modes with one magazine.
    /// </summary>
    private static string CheckSide()
    {
        if (!HasSecond)
            return "";
        if (!UsesSecond)
            return Ammo.Props.ammoSet == FirstAmmoSet ? "" : $"the first side uses {Ammo.Props.ammoSet.defName}";
        CompProperties_UnderBarrel props = SecondProps;
        VerbProperties verb = props.verbPropsUnderBarrel.MemberwiseClone();
        if (props.oneAmmoHolder || weapon.def.HasModExtension<SharedBarrelExtension>())
            foreach (var offset in Slots.AttachedParts.Select(part => part?.effects.verbPropsOffset).Where(offset => offset != null).OrderBy(offset => offset.priority))
                offset.AffectVerbProps(verb);
        CompFireModes modes = weapon.TryGetComp<CompFireModes>();
        Dictionary<string, string> expected = new(), actual = new();
        AddFields(expected, "verb", verb);
        AddFields(expected, "ammunition", props.propsUnderBarrel);
        AddFields(expected, "fire modes", props.propsFireModesUnderBarrel);
        AddFields(actual, "verb", Verb.verbProps);
        AddFields(actual, "ammunition", Ammo.Props);
        AddFields(actual, "fire modes", modes.Props);
        // CE lists the modes when a side is selected. The list must agree with the values that apply now.
        actual["modes"] = Modes(modes);
        modes.InitAvailableFireModes();
        expected["modes"] = Modes(modes);
        return Labeled("second side differs from its definition", Difference(expected, actual));
    }

    private static void Attach(MountAdapterClass mount, ModularPartsDef part)
    {
        Slots.SetPart(mount.GenerateHelper(part));
        Slots.BufferCurrent(true);
    }

    /// <summary>The ammunition of one side. CE keeps that of the side that is not selected in the second component.</summary>
    private static (AmmoDef ammo, int count) Side(bool second) =>
        SharesMagazine || second == UsesSecond ? (Ammo?.CurrentAmmo, Ammo?.CurMagCount ?? 0)
        : second ? (Second?.UnderBarrelLoadedAmmo, Second?.UnderBarrelMagCount ?? 0) : (Second.mainGunLoadedAmmo, Second.mainGunMagCount);

    private static string AmmoState(bool second) => $"{Side(second).ammo?.defName ?? "none"} x{Side(second).count}";

    private static string State() => $"{Parts} with {AmmoState(false)} at {weapon.HitPoints} hit points" + (!HasSecond ? ""
        : $", {AmmoState(true)} on the second side, second side selected {UsesSecond}, {Ammo.SelectedAmmo?.defName} chosen, "
          + $"mode {weapon.TryGetComp<CompFireModes>().CurrentFireMode} {weapon.TryGetComp<CompFireModes>().CurrentAimMode}");

    /// <summary>
    /// Selects a side and loads the weapon. Two magazines get different kinds and counts, and not CE's default kind, so that
    /// a swap or a reset is noticed.
    /// </summary>
    private static void Fill(bool second = false)
    {
        if (!HasMagazine)
            return;
        if (HasSecond && UsesSecond != second)
            Switch();
        (AmmoDef ammo, int count) load = (Ammo.Props.ammoSet.ammoTypes[0].ammo, Ammo.Props.magazineSize);
        if (HasSecond && !SharesMagazine && SecondHasMagazine)
        {
            CompProperties_AmmoUser props = SecondProps.propsUnderBarrel;
            var first = (ammo: FirstAmmoSet.ammoTypes.Last().ammo, count: Second.CompPropsAmmo.magazineSize);
            var other = (ammo: props.ammoSet.ammoTypes.Select(link => link.ammo).LastOrDefault(ammo => ammo != first.ammo) ?? first.ammo,
                count: props.magazineSize == first.count && first.count > 1 ? first.count - 1 : props.magazineSize);
            load = second ? other : first;
            (Second.mainGunLoadedAmmo, Second.mainGunMagCount) = first;
            (Second.UnderBarrelLoadedAmmo, Second.UnderBarrelMagCount) = other;
        }
        Ammo.CurrentAmmo = Ammo.SelectedAmmo = load.ammo;
        Ammo.CurMagCount = load.count;
    }

    /// <summary>Returns why the weapon cannot be fired like an ordinary one, or null.</summary>
    private static string Unsupported()
    {
        if (Verb.GetType() != typeof(Verb_ShootCE))
            return $"it uses {Verb.GetType().Name}, for example a one-use launcher, a flare or a thrown weapon";
        if (weapon.def.Verbs.Count(verb => !verb.IsMeleeAttack) != 1)
            return "it has more than one firing verb";
        if (HasSecond && !SecondHasMagazine)
            return "its second side has no magazine with CE ammunition";
        return HasMagazine ? null : "it has no magazine with CE ammunition";
    }

    /// <summary>Reloads and fires each side. A side must use its own ammunition and leave that of the other alone.</summary>
    private static string ReloadAndFire()
    {
        if (!HasSecond)
            return Reload() + Fire();
        string problems = "";
        foreach (bool second in new[] { false, true })
        {
            Fill(second);
            string other = AmmoState(!second), problem = Labeled("before firing", CheckSide()) + Reload() + Fire();
            if (!SharesMagazine && AmmoState(!second) != other)
                problem += $"changed the other side from {other} to {AmmoState(!second)}. ";
            problems += Labeled(second ? "second side" : "first side", problem);
        }
        Fill();
        return problems;
    }

    private static string Reload()
    {
        AmmoDef ammo = Ammo.Props.ammoSet.ammoTypes[0].ammo;
        pawn.inventory.DestroyAll();
        Thing rounds = ThingMaker.MakeThing(ammo);
        rounds.stackCount = Math.Min(ammo.stackLimit, Ammo.Props.magazineSize * 2);
        pawn.inventory.innerContainer.TryAdd(rounds);
        Ammo.CurMagCount = 0;
        Ammo.SelectedAmmo = ammo;
        Idle();
        Ammo.TryStartReload();
        bool full = TickUntil(() => Ammo.CurMagCount >= Ammo.Props.magazineSize && Ammo.CurrentAmmo == ammo, 5000);
        Idle();
        return full ? "" : $"did not reload, it has {AmmoState(UsesSecond)} of {Ammo.Props.magazineSize}. ";
    }

    /// <summary>Fires at a wall and waits for the loaded projectile and the end of the burst.</summary>
    private static string Fire()
    {
        Map map = pawn.Map;
        ThingDef expected = Ammo.CurAmmoProjectile;
        bool instant = expected.projectile is ProjectilePropertiesCE { isInstant: true };
        int distance = (int)Mathf.Max(Verb.verbProps.minRange + 1, Mathf.Min(12, Verb.verbProps.range - 2));
        IntVec3 target = pawn.Position + new IntVec3(distance, 0, 0);
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(target, 4, true))
            Clear(map, cell);
        foreach (Thing old in map.listerThings.ThingsInGroup(ThingRequestGroup.Projectile).ToList())
            old.Destroy();
        Thing wall = GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.Plasteel), target, map);
        int rounds = Ammo.CurMagCount;
        bool launched = false;
        Job job = JobMaker.MakeJob(JobDefOf.AttackStatic, wall);
        job.verbToUse = Verb;
        job.playerForced = true;
        Idle();
        pawn.jobs.TryTakeOrderedJob(job);
        bool fired = TickUntil(() =>
        {
            // An instant beam leaves no projectile, so look for its damage.
            launched |= instant ? wall.Destroyed || wall.HitPoints < wall.MaxHitPoints
                : map.listerThings.ThingsOfDef(expected).Count > 0;
            return launched && Ammo.CurMagCount < rounds && Verb.state != VerbState.Bursting;
        }, 2500);
        string pawnState = $"job {pawn.CurJobDef?.defName}, downed {pawn.Downed}, can hit the target {Verb.CanHitTarget(wall)}";
        Idle();
        // Let the projectiles land before the next step.
        TickUntil(() => false, 60);
        if (!wall.Destroyed)
            wall.Destroy();
        foreach (Thing fire in map.listerThings.ThingsOfDef(ThingDefOf.Fire).ToList())
            fire.Destroy();
        return fired ? "" : $"no complete shot of {expected.defName}: projectile {launched}, rounds {rounds} to {Ammo.CurMagCount}, {pawnState}. ";
    }

    /// <summary>Every shown stat, and the public fields of the verb and of CE's components.</summary>
    private static Dictionary<string, string> Values()
    {
        var values = new Dictionary<string, string>();
        StatRequest request = StatRequest.For(weapon);
        foreach (StatDef stat in DefDatabase<StatDef>.AllDefs.Where(stat => stat.Worker.ShouldShowFor(request)))
            values[stat.defName] = Text(weapon.GetStatValue(stat));
        AddFields(values, "verb", Verb.verbProps);
        AddFields(values, "ammunition", Ammo?.Props);
        AddFields(values, "fire modes", weapon.TryGetComp<CompFireModes>()?.Props);
        AddFields(values, "bipod", weapon.TryGetComp<BipodComp>()?.Props);
        AddFields(values, "second barrel ammunition", Second?.Props.propsUnderBarrel);
        AddFields(values, "second barrel verb", Second?.Props.verbPropsUnderBarrel);
        if (weapon.TryGetComp<CompFireModes>() is { } modes)
            values["modes"] = Modes(modes);
        values["melee"] = string.Join(" ", Slots.Tools.Select(tool => $"{tool.label}={Text(tool.power)}"));
        return values;
    }

    private static void AddFields(Dictionary<string, string> values, string name, object source)
    {
        foreach (var field in source?.GetType().GetFields() ?? [])
            if (!field.IsStatic)
                values[$"{name}.{field.Name}"] = Text(field.GetValue(source));
    }

    private static string Modes(CompFireModes modes) =>
        string.Join(" ", modes.AvailableFireModes) + " " + string.Join(" ", modes.AvailableAimModes);

    private static string Text(object value) => value switch
    {
        null => "none",
        Def def => def.defName,
        float number => number.ToString("0.####", CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    private static string Difference(Dictionary<string, string> before, Dictionary<string, string> after) =>
        string.Join(", ", before.Keys.Union(after.Keys)
            .Select(key => (key, old: before.GetValueOrDefault(key, "absent"), now: after.GetValueOrDefault(key, "absent")))
            .Where(value => value.old != value.now).Take(4).Select(value => $"{value.key} {value.old} became {value.now}"));
}
