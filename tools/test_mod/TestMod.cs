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
            }
        }
        Current = "";
        string id = pawn.ThingID;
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
                return State() != before.state ? $"{before.state} became {State()}" : Difference(before.values, Values());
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
                return Unsupported() == null ? Fire() : "";
            });
            foreach (object frame in LateEffects())
                yield return frame;
        }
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
        if (Second?.Props.propsUnderBarrel != null)
            Write("not covered", name, "second barrel or magazine", "it is only fired. Its values with parts, and saving while it is selected, are not checked");
        var problems = new List<string>();
        Fill();
        Dictionary<string, string> bare = Values();
        int slots = Slots.MountAdapters.Count;
        for (int i = 0; i < slots; i++)
            TestSlot(Slots.MountAdapters[i], bare, problems);
        string unsupported = Unsupported();
        if (unsupported != null)
            Write("not covered", name, "firing", unsupported);
        else
            problems.Add(Labeled("without parts", Reload() + Fire()));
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
        {
            problems.Add(Labeled("with a part in each slot", Reload() + Fire()));
            if (Second?.Props.propsUnderBarrel != null)
            {
                Second.SwitchToUB();
                problems.Add(Labeled("second barrel", Reload() + Fire()));
                Second.SwithToB();
            }
        }
        Fill();
        return string.Join("; ", problems.Where(problem => problem != ""));
    }

    private static string Labeled(string label, string problem) => problem == "" ? "" : $"{label}: {problem}";

    private static void TestSlot(MountAdapterClass mount, Dictionary<string, string> bare, List<string> problems)
    {
        List<ModularPartsDef> parts = mount.GetAttatchableParts().Where(part => part != null).ToList();
        if (parts.Count == 0)
            problems.Add($"{mount.mountDef.defName} accepts no part");
        foreach (ModularPartsDef part in parts)
        {
            string ammo = AmmoState(), problem = "";
            Attach(mount, part);
            var launcher = part.GetModExtension<MW2PartsExtension_CEUnderbarrel>();
            var bipod = part.GetModExtension<MW2PartsExtension_CEBipod>();
            if (Parts != part.defName)
                problem = $"was not attached, the weapon has {Parts}";
            else if (Difference(bare, Values()) == "")
                problem = "changes no value";
            else if (launcher != null && Second?.Props != launcher.underBarrelProps)
                problem = "does not give the weapon its launcher";
            else if (bipod != null && weapon.TryGetComp<BipodComp>()?.Props.catDef != bipod.categoryDef)
                problem = "does not give the weapon its bipod";
            // Another caliber empties the magazine, and a smaller magazine drops rounds.
            bool keepsAmmo = Ammo == null || part.GetModExtension<MW2PartsExtension_CEAmmoUser>() == null;
            Attach(mount, null);
            if (problem == "" && Parts != "")
                problem = $"was not removed, the weapon has {Parts}";
            if (problem == "" && keepsAmmo && AmmoState() != ammo)
                problem = $"changed the ammunition from {ammo} to {AmmoState()}";
            // Ammunition has weight, so compare with the same rounds as before.
            Fill();
            if (problem == "")
                problem = Labeled("after removal", Difference(bare, Values()));
            if (problem != "")
                problems.Add($"{part.defName} {problem}");
        }
    }

    private static void Attach(MountAdapterClass mount, ModularPartsDef part)
    {
        Slots.SetPart(mount.GenerateHelper(part));
        Slots.BufferCurrent(true);
    }

    private static string AmmoState() => $"{Ammo?.CurrentAmmo?.defName ?? "none"} x{Ammo?.CurMagCount ?? 0}";

    private static string State() => $"{Parts} with {AmmoState()} at {weapon.HitPoints} hit points";

    private static void Fill()
    {
        if (!HasMagazine)
            return;
        Ammo.CurrentAmmo = Ammo.SelectedAmmo = Ammo.Props.ammoSet.ammoTypes[0].ammo;
        Ammo.CurMagCount = Ammo.Props.magazineSize;
    }

    /// <summary>Returns why the weapon cannot be fired like an ordinary one, or null.</summary>
    private static string Unsupported()
    {
        if (Verb.GetType() != typeof(Verb_ShootCE))
            return $"it uses {Verb.GetType().Name}, for example a one-use launcher, a flare or a thrown weapon";
        if (weapon.def.Verbs.Count(verb => !verb.IsMeleeAttack) != 1)
            return "it has more than one firing verb";
        return HasMagazine ? null : "it has no magazine with CE ammunition";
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
        return full ? "" : $"did not reload, it has {AmmoState()} of {Ammo.Props.magazineSize}. ";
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
        void AddFields(string name, object source)
        {
            foreach (var field in source?.GetType().GetFields() ?? [])
                if (!field.IsStatic)
                    values[$"{name}.{field.Name}"] = Text(field.GetValue(source));
        }
        AddFields("verb", Verb.verbProps);
        AddFields("ammunition", Ammo?.Props);
        AddFields("fire modes", weapon.TryGetComp<CompFireModes>()?.Props);
        AddFields("bipod", weapon.TryGetComp<BipodComp>()?.Props);
        AddFields("second barrel ammunition", Second?.Props.propsUnderBarrel);
        AddFields("second barrel verb", Second?.Props.verbPropsUnderBarrel);
        if (weapon.TryGetComp<CompFireModes>() is { } modes)
            values["modes"] = string.Join(" ", modes.AvailableFireModes) + " " + string.Join(" ", modes.AvailableAimModes);
        values["melee"] = string.Join(" ", Slots.Tools.Select(tool => $"{tool.label}={Text(tool.power)}"));
        return values;
    }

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
