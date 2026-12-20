using System;
using System.Collections.Generic;
using System.Linq;
using PKHeX.Core;

namespace PoGoEncTool.Core;

[Serializable]
public class PogoPoke : IComparable, ISpeciesForm
{
    public ushort Species { get; set; }
    public byte Form { get; set; }
    public bool Available { get; set; }
    public List<PogoEntry> Data { get; set; } = [];

    public PogoEntry this[int index]  { get => Data[index]; set => Data[index] = value; }
    public void Add(PogoEntry entry) => Data.Add(entry);

    public static PogoPoke CreateNew(ushort species, byte form) => new()
    {
        Species = species,
        Form = form,
    };

    public bool IsMatch(ushort species, byte form) => Species == species && Form == form;

    public void Clean()
    {
        Data.RemoveAll(z => z.Type == 0);
        Data.Sort((x, y) => x.CompareTo(y));
    }

    public int CompareTo(PogoPoke p)
    {
        if (Species < p.Species)
            return -1;
        if (Species > p.Species)
            return 1;
        if (Form < p.Form)
            return -1;
        if (Form > p.Form)
            return 1;
        throw new Exception("Invalid sort index -- duplicate object detected"); // Shouldn't ever hit this.
    }

    public int CompareTo(object? obj)
    {
        if (obj is not PogoPoke p)
            return 1;
        return CompareTo(p);
    }

    public void ModifyAll(Func<PogoEntry, bool> condition, Action<PogoEntry> action)
    {
        foreach (var appear in Data)
        {
            if (condition(appear))
                action(appear);
        }
    }

    public IEnumerable<string> SanityCheck()
    {
        for (var i = 0; i < Data.Count; i++)
        {
            var app = Data[i];
            if (app.Comment.Any(char.IsWhiteSpace))
                app.Comment = app.Comment.Trim();

            if (app.Start == null)
            {
                yield return Fail("No Start Date");
                continue;
            }

            // date checks
            if (app.End?.CompareTo(app.Start) < 0)
                yield return Fail("End Date before Start Date");
            if (app.Start?.CompareTo(new PogoDate(2016, 7, 6)) < 0)
                yield return Fail("Start Date is before Pokémon GO's release");

            // comment checks
            if (app.Comment.Length == 0)
                yield return Fail("Comment is missing");
            if (app.Comment.StartsWith("-Star"))
                yield return Fail("Comment does not denote tier for Raid Boss or Power Spot Boss");

            // property checks
            if (app.MinIV is < 0 or > 15)
                yield return Fail("Min IV is out of range [0-15]");
            if (app.MinLevel is < 1 or > 50)
                yield return Fail("Min Level is out of range [1-50]");
            if (app.BallRestriction == PogoBallRestriction.None)
                yield return Fail("Invalid BallRestriction value");
            continue;

            string Fail(string msg) => $"{msg}: {(Species) Species}-{Form} -- appear[{i}] {app}";
        }
    }
}
