using PKHeX.Core;
using System.Collections.Generic;
using System.Linq;
using static PKHeX.Core.Species;
using static PoGoEncTool.Core.PogoBallRestriction;
using static PoGoEncTool.Core.PogoShiny;
using static PoGoEncTool.Core.PogoType;

// ReSharper disable RedundantEmptyObjectOrCollectionInitializer
// ReSharper disable CollectionNeverUpdated.Local

namespace PoGoEncTool.Core;

#if DEBUG
public static class BulkActions
{
    public static BossType Type { get; set; } = BossType.Raid;
    public static string Season { get; set; } = "Daydream Destinations";
    public static PogoDate SeasonEnd { get; set; } = new(2027, 03, 02);

    public static void AddBossEncounters(PogoEncounterList list)
    {
        var bosses = new List<(ushort Species, byte Form, PogoShiny Shiny, byte Tier)>
        {
            ((int)Bulbasaur, 0, Random, 1),
        };

        foreach (var enc in bosses)
        {
            var pk = list.GetDetails(enc.Species, enc.Form);
            var boss = Type switch
            {
                BossType.Raid => "Raid Boss",
                BossType.ShadowRaid => "Shadow Raid Boss",
                BossType.MaxBattleDynamax or BossType.MaxBattleGigantamax => "Power Spot Boss",
                _ => throw new System.ArgumentOutOfRangeException(nameof(Type)),
            };

            var type = Type switch
            {
                BossType.Raid => Raid,
                BossType.ShadowRaid => RaidShadow,
                BossType.MaxBattleDynamax => MaxBattle,
                _ => throw new System.ArgumentOutOfRangeException(nameof(Type)),
            };

            var tier = Type switch
            {
                BossType.Raid or BossType.ShadowRaid => enc.Tier,
                BossType.MaxBattleDynamax => GetPowerSpotTier(enc.Species, enc.Form),
                BossType.MaxBattleGigantamax => (byte)6,
                _ => throw new System.ArgumentOutOfRangeException(nameof(Type)),
            };

            if (type is Raid or RaidShadow or MaxBattle && SpeciesCategory.IsMythical(enc.Species))
                type++;

            byte iv = type switch
            {
                Raid or RaidShadow or MaxBattle => 1,
                RaidMythical or MaxBattleMythical => 10,
                RaidShadowMythical => 8,
                _ => throw new System.ArgumentOutOfRangeException(nameof(type)),
            };

            var stars = GetRaidBossTier(tier);
            var eventName = "";
            var descriptor = eventName is "" ? "" : $" ({eventName})";
            var comment = $"{stars}-Star {boss}{descriptor}";

            var entry = new PogoEntry
            {
                Start = new PogoDate(),
                End   = new PogoDate(),
                Type = type,
                LocalizedStart = true,
                HasEndTolerance = true,
                Comment = comment,
                Shiny = enc.Shiny,
                MinIV = iv,
                MinLevel = 20,
                BallRestriction = OnlyPremier,
                IsGigantamax = Type == BossType.MaxBattleGigantamax,
                IsFeaturedGOWildArea = false,
                IsAlwaysSpecialTrade = false,
            };

            // set species as available if this encounter is its debut
            if (!pk.Available)
                pk.Available = true;

            // set its evolutions as available as well
            var evos = EvoUtil.GetEvoSpecForms(enc.Species, enc.Form)
                .Where(z => EvoUtil.IsAllowedEvolution(enc.Species, enc.Form, z.Species, z.Form)).ToArray();

            foreach ((ushort s, byte f) in evos)
            {
                var parent = list.GetDetails(s, f);
                if (!parent.Available)
                    parent.Available = true;
            }

            pk.Add(entry); // add the entry!
        }
    }

    private static string GetRaidBossTier(byte tier) => tier switch
    {
        1 => "One",
        2 => "Two",
        3 => "Three",
        4 => "Four",
        5 => "Five",
        6 => "Six",
        _ => throw new System.ArgumentOutOfRangeException(nameof(tier)),
    };

    private static byte GetUnownForm(char form) => form switch
    {
        '!' => 26,
        '?' => 27,
        _ when char.IsLetter(form) => (byte)(char.ToUpper(form) - 65),
        _ => throw new System.ArgumentOutOfRangeException(nameof(form)),
    };

    public static void AddMonthlyRaidBosses(PogoEncounterList list)
    {
        var bosses = new List<(ushort Species, byte Form, PogoShiny Shiny, PogoDate Start, PogoDate End, MegaType Mega)>
        {
            // Five-Star
            ((int)Bulbasaur, 0, Random, new(), new(), MegaType.None),

            // Mega
            ((int)Bulbasaur, 0, Random, new(), new(), MegaType.Normal),
        };

        foreach (var enc in bosses)
        {
            bool mega = enc.Mega != MegaType.None;
            var pk = list.GetDetails(enc.Species, enc.Form);
            var comment = mega ? "Mega Raid Boss" : "Five-Star Raid Boss";

            // specify which Mega-Evolved form it is
            if (mega && enc.Mega != MegaType.Normal)
                comment += $" (Mega {(Species)enc.Species} {enc.Mega})";

            var type = enc.Species switch
            {
                (int)Meltan or (int)Melmetal => Raid, // unlike other Mythical Pokémon, Meltan and Melmetal can be traded
                _ when SpeciesCategory.IsMythical(enc.Species) => RaidMythical,
                _ => Raid,
            };

            var iv = type is RaidMythical ? (byte)10 : (byte)1;
            var entry = new PogoEntry
            {
                Start = enc.Start,
                End = enc.End,
                Type = type,
                LocalizedStart = true,
                HasEndTolerance = true,
                Comment = comment,
                Shiny = enc.Shiny,
                MinIV = iv,
                MinLevel = 20,
                BallRestriction = OnlyPremier,
            };

            // set species as available if this encounter is its debut
            if (!pk.Available)
                pk.Available = true;

            pk.Add(entry); // add the raid entry!
        }
    }

    public static void AddLegendaryEncountersGBL(PogoEncounterList list)
    {
        var legendaries = new List<(ushort Species, byte Form, PogoShiny Shiny)>
        {
            ((int)Articuno, 0, Random),
        };

        foreach (var enc in legendaries)
        {
            var pk = list.GetDetails(enc.Species, enc.Form);
            if (pk.Data.Any(z => IsRevertFormOnTransfer(enc.Species) || IsLessRestrictiveEncounter(z.Type) && z.Shiny == enc.Shiny && z.End == null))
                continue;
            var type = SpeciesCategory.IsMythical(enc.Species) ? GBLMythical : GBL;
            var iv = type is GBLMythical ? (byte)10 : (byte)1;
            var entry = new PogoEntry
            {
                Start = new PogoDate(),
                End = SeasonEnd,
                Type = type,
                LocalizedStart = true,
                HasEndTolerance = true,
                Comment = $"Reward Encounter (GO Battle League: {Season})",
                Shiny = enc.Shiny,
                MinIV = iv,
                MinLevel = 20,
                BallRestriction = StandardMaster,
            };

            // set species as available if this encounter is its debut
            if (!pk.Available)
                pk.Available = true;

            pk.Add(entry); // add the GBL entry!
        }

        static bool IsRevertFormOnTransfer(ushort species) => species is (ushort)Giratina or (ushort)Genesect;

        static bool IsLessRestrictiveEncounter(PogoType type) => type is Wild or ResearchBreakthrough or SpecialResearch or TimedResearch or CollectionChallenge;
    }

    public static void AddNewShadows(PogoEncounterList list)
    {
        var removed = new List<(ushort Species, byte Form)>
        {
            ((int)Bulbasaur, 0),
        };

        var added = new List<(ushort Species, byte Form, PogoShiny Shiny)>
        {
            ((int)Bulbasaur, 0, Random),
        };

        // add end dates for Shadows that have been removed
        foreach (var (s, f) in removed)
        {
            var pk = list.GetDetails(s, f);
            var entries = pk.Data;

            foreach (var entry in entries)
            {
                if (entry is { Type: Shadow, End: null })
                    entry.End = new PogoDate();
            }
        }

        // add new Shadows
        foreach (var (s, f, shiny) in added)
        {
            var pk = list.GetDetails(s, f);
            var entry = new PogoEntry
            {
                Start = new PogoDate(),
                Shiny = shiny,
                Type = Shadow,
                LocalizedStart = true,
                HasEndTolerance = true,
                Comment = "Team GO Rocket Grunt",
                MinIV = 1,
                MinLevel = 8,
                BallRestriction = OnlyPremier,
            };

            pk.Add(entry);
        }
    }

    private static byte GetPowerSpotTier(ushort species, byte form)
    {
        if (SpeciesCategory.IsSpecialPokemon(species))
            return 5;

        return (Species)species switch
        {
            Bulbasaur => 1,
            Charmander => 1,
            Squirtle => 1,
            Caterpie => 1,
            Pikachu => 1,
            Sandshrew when form == 1 => 1, // verify
            Growlithe when form == 0 => 1,
            Abra => 1,
            Machop => 2,
            Slowpoke when form == 0 => 1, // verify
            Gastly => 1,
            Krabby => 1,
            Hitmonlee => 3,
            Hitmonchan => 3,
            Rhyhorn => 1,
            Chansey => 3,
            Electabuzz => 3,
            Magmar => 3,
            Magikarp => 1,
            Eevee => 2,
            Omanyte => 1,
            Kabuto => 1,
            Hoothoot => 1,
            Shuckle => 2,
            Sneasel when form == 0 => 2,
            Hitmontop => 3,
            Ralts => 1,
            Sableye => 3,
            Wailmer => 2,
            Trapinch => 1,
            Feebas => 2,
            Spheal => 1,
            Beldum => 3,
            Combee => 1,
            Pidove => 1,
            Roggenrola => 1,
            Woobat => 1,
            Drilbur => 1,
            Cottonee => 1,
            Darumaka when form == 0 => 2,
            Trubbish => 1,
            Cryogonal => 3,
            Deino => 3,
            Espurr => 2,
            Inkay => 1,
            Mareanie => 1, // verify
            Bounsweet => 1,
            Passimian => 3,
            Drampa => 3,
            Grookey => 1,
            Scorbunny => 1,
            Sobble => 1,
            Skwovet => 1,
            Rookidee => 1,
            Wooloo => 1,
            Toxtricity => 4,
            Sizzlipede => 1,
            Hatenna => 1,
            Falinks => 3,
            Duraludon => 4,
            _ => throw new System.Exception("Pokémon has not yet been released as a Dynamax Pokémon."),
        };
    }

    public enum BossType : byte
    {
        Raid = 0,
        ShadowRaid = 1,
        MaxBattleDynamax = 2,
        MaxBattleGigantamax = 3,
    }

    public enum MegaType : byte
    {
        None = 0,
        Normal = 1,
        X = 2,
        Y = 3,
        Z = 4,
    }
}
#endif
