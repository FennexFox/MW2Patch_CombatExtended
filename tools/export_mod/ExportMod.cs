using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MW2CE.Export;

/// <summary>
/// Writes the weapons named in export-request.txt to export.xml in the save folder and closes the game.
/// Each weapon is recorded after all patches, after inheritance and after startup.
/// </summary>
public class ExportMod : Mod
{
    private static readonly List<Weapon> Weapons = new();
    private static bool finished;

    private class Weapon
    {
        public string Name;
        public XmlNode Node;
        public int Count;
        public string Patched, Inherited, SourceMod, SourceFile;
        public List<(XmlNode node, XmlNode parent)> Variants = new();
    }

    // The game creates mod classes before it applies patches, so both XML moments can still be hooked here.
    public ExportMod(ModContentPack content) : base(content)
    {
        string request = Path.Combine(GenFilePaths.SaveDataFolderPath, "export-request.txt");
        Weapons.AddRange(File.ReadAllLines(request).Where(line => line.Length > 0).Select(line => new Weapon { Name = line }));
        var harmony = new Harmony("mw2ce.tools.export");
        harmony.Patch(AccessTools.Method(typeof(LoadedModManager), nameof(LoadedModManager.ParseAndProcessXML)),
            prefix: new HarmonyMethod(typeof(ExportMod), nameof(AfterPatches)),
            postfix: new HarmonyMethod(typeof(ExportMod), nameof(AfterInheritance)));
        harmony.Patch(AccessTools.Method(typeof(Root_Entry), nameof(Root_Entry.Update)),
            postfix: new HarmonyMethod(typeof(ExportMod), nameof(AfterStartup)));
    }

    private static void AfterPatches(XmlDocument xmlDoc, Dictionary<XmlNode, LoadableXmlAsset> assetlookup)
    {
        foreach (XmlNode node in xmlDoc.DocumentElement.ChildNodes)
        {
            Weapon weapon = node.Name == "ThingDef" ? Weapons.Find(w => w.Name == node["defName"]?.InnerText.Trim()) : null;
            if (weapon == null)
                continue;
            // The definition that loads last wins.
            weapon.Node = node;
            weapon.Count++;
            weapon.Patched = node.OuterXml;
            LoadableXmlAsset asset = assetlookup.TryGetValue(node);
            weapon.SourceMod = asset?.mod?.PackageId;
            weapon.SourceFile = asset?.name;
        }
    }

    // The game clears its inheritance data soon after this, and a loaded definition does not name its parent.
    private static void AfterInheritance()
    {
        var resolved = (IDictionary)AccessTools.Field(typeof(XmlInheritance), "resolvedNodes").GetValue(null);
        foreach (Weapon weapon in Weapons.Where(w => w.Node != null))
        {
            weapon.Inherited = XmlInheritance.GetResolvedNodeFor(weapon.Node).OuterXml;
            if (resolved.Contains(weapon.Node))
                CollectVariants(resolved[weapon.Node], weapon);
        }
    }

    private static void CollectVariants(object parent, Weapon weapon)
    {
        Traverse node = Traverse.Create(parent);
        foreach (object child in node.Field("children").GetValue<IEnumerable>())
        {
            weapon.Variants.Add((Traverse.Create(child).Field("xmlNode").GetValue<XmlNode>(), node.Field("xmlNode").GetValue<XmlNode>()));
            CollectVariants(child, weapon);
        }
    }

    private static void AfterStartup()
    {
        if (finished || LongEventHandler.AnyEventNowOrWaiting)
            return;
        finished = true;
        string folder = GenFilePaths.SaveDataFolderPath;
        try
        {
            string partial = Path.Combine(folder, "export.partial.xml");
            using (XmlWriter writer = XmlWriter.Create(partial, new XmlWriterSettings { Indent = true, CheckCharacters = false }))
                WriteExport(writer);
            // An interrupted export must not look like a finished one.
            File.Move(partial, Path.Combine(folder, "export.xml"));
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(folder, "export-error.txt"), e.ToString());
        }
        Application.Quit();
    }

    private static void WriteExport(XmlWriter writer)
    {
        writer.WriteStartElement("export");
        writer.WriteAttributeString("game", VersionControl.CurrentVersionStringWithRev);
        writer.WriteStartElement("mods");
        foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading)
        {
            writer.WriteStartElement("mod");
            writer.WriteAttributeString("id", mod.PackageId);
            writer.WriteAttributeString("version", mod.ModMetaData.ModVersion);
            writer.WriteAttributeString("path", mod.RootDir);
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
        writer.WriteStartElement("errors");
        if (Log.Messages.Count() >= 1000)
            throw new InvalidOperationException("The game's log is full, so the first messages are lost.");
        foreach (LogMessage message in Log.Messages.Where(m => m.type == LogMessageType.Error))
            writer.WriteElementString("li", message.text);
        writer.WriteEndElement();
        foreach (Weapon weapon in Weapons)
            WriteWeapon(writer, weapon);
        writer.WriteEndElement();
    }

    private static void WriteWeapon(XmlWriter writer, Weapon weapon)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(weapon.Name);
        writer.WriteStartElement("weapon");
        writer.WriteAttributeString("defName", weapon.Name);
        if (weapon.Node == null || def == null)
        {
            writer.WriteAttributeString("missing", weapon.Node == null ? "no definition" : "not loaded");
            writer.WriteEndElement();
            return;
        }
        writer.WriteAttributeString("mod", weapon.SourceMod);
        writer.WriteAttributeString("file", weapon.SourceFile);
        writer.WriteAttributeString("definitions", weapon.Count.ToString());
        writer.WriteStartElement("variants");
        foreach ((XmlNode node, XmlNode parent) in weapon.Variants)
        {
            string name = node["defName"]?.InnerText.Trim();
            writer.WriteStartElement("li");
            writer.WriteAttributeString("defName", name);
            writer.WriteAttributeString("name", node.Attributes["Name"]?.Value);
            writer.WriteAttributeString("abstract", node.Attributes["Abstract"]?.Value);
            writer.WriteAttributeString("parent", parent["defName"]?.InnerText.Trim() ?? parent.Attributes["Name"]?.Value);
            // What the variant's own XML does with the component list of its parent.
            writer.WriteAttributeString("ownComps", node["comps"] == null ? "none"
                : node["comps"].GetAttribute("Inherit").ToLowerInvariant() == "false" ? "replaces" : "adds");
            ThingDef variant = name == null ? null : DefDatabase<ThingDef>.GetNamedSilentFail(name);
            if (variant?.graphicData != null)
                writer.WriteAttributeString("drawSize", Text(variant.graphicData.drawSize));
            if (variant?.comps != null)
                writer.WriteAttributeString("comps", string.Join(" ", variant.comps.Select(comp => comp.compClass?.FullName)));
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
        // The XML of the first two moments, and the values that the loaded definition holds.
        writer.WriteStartElement("patched");
        writer.WriteRaw(weapon.Patched);
        writer.WriteEndElement();
        writer.WriteStartElement("inherited");
        writer.WriteRaw(weapon.Inherited);
        writer.WriteEndElement();
        writer.WriteStartElement("loaded");
        Write(writer, "label", def.label, 0);
        Write(writer, "graphicData", def.graphicData, 0);
        Write(writer, "equippedAngleOffset", def.equippedAngleOffset, 0);
        Write(writer, "stackLimit", def.stackLimit, 0);
        Write(writer, "weaponTags", def.weaponTags, 0);
        Write(writer, "verbs", def.Verbs, 0);
        Write(writer, "comps", def.comps, 0);
        Write(writer, "modExtensions", def.modExtensions, 0);
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static string Text(object value) => value switch
    {
        Def def => def.defName,
        Type type => type.FullName,
        Vector2 v => FormattableString.Invariant($"({v.x},{v.y})"),
        Vector3 v => FormattableString.Invariant($"({v.x},{v.y},{v.z})"),
        string or bool or Enum => value.ToString(),
        IFormattable number when value.GetType().IsPrimitive => number.ToString(null, CultureInfo.InvariantCulture),
        _ => null,
    };

    /// <summary>Writes a value and the public fields below it. Works for components of any mod.</summary>
    private static void Write(XmlWriter writer, string name, object value, int depth)
    {
        if (value == null || value is Delegate || depth > 5)
            return;
        string text = Text(value);
        if (text != null)
        {
            writer.WriteElementString(name, text);
            return;
        }
        writer.WriteStartElement(name);
        if (value is IEnumerable list)
        {
            foreach (object item in list)
                Write(writer, "li", item, depth + 1);
        }
        else
        {
            writer.WriteAttributeString("Class", value.GetType().FullName);
            foreach (FieldInfo field in value.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                Write(writer, XmlConvert.EncodeLocalName(field.Name), field.GetValue(value), depth + 1);
        }
        writer.WriteEndElement();
    }
}
