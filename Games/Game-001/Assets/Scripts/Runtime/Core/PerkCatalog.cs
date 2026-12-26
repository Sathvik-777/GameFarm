using System;
using UnityEngine;

namespace ProjectGF.PrismRicochet
{
    public readonly struct PerkDefinition
    {
        public readonly PerkId Id;
        public readonly string Key;
        public readonly string Badge;
        public readonly string Title;
        public readonly string Description;
        public readonly Color AccentColor;

        public PerkDefinition(PerkId id, string key, string badge, string title, string description, Color accentColor)
        {
            Id = id;
            Key = key;
            Badge = badge;
            Title = title;
            Description = description;
            AccentColor = accentColor;
        }
    }

    public static class PerkCatalog
    {
        public const int Count = 6;

        private static readonly PerkDefinition[] AllPerks =
        {
            new PerkDefinition(
                PerkId.ChainLightning,
                "lightning",
                "LTN",
                "Chain Lightning",
                "Hits arc electric bolts to 2 nearby blocks (+1 bonus dmg per stack).",
                new Color(0.22f, 0.74f, 0.97f, 1f)),
            new PerkDefinition(
                PerkId.NovaResonance,
                "nova",
                "NVA",
                "Nova Resonance",
                "Shattered blocks explode, damaging adjacent crystals (+1 splash/stack).",
                new Color(0.98f, 0.44f, 0.52f, 1f)),
            new PerkDefinition(
                PerkId.PlasmaCore,
                "plasma",
                "PLS",
                "Plasma Core",
                "Every orb deals +1 direct damage per hit (stacks linearly across swarm).",
                new Color(0.98f, 0.75f, 0.14f, 1f)),
            new PerkDefinition(
                PerkId.PrismVolley,
                "volley",
                "VLY",
                "Prism Volley",
                "Immediately add +3 permanent orbs to your launch swarm.",
                new Color(0.20f, 0.83f, 0.60f, 1f)),
            new PerkDefinition(
                PerkId.CryoShatter,
                "cryo",
                "CRY",
                "Cryo Shatter",
                "Every wave weakens the lowest crystal row by 20% HP.",
                new Color(0.40f, 0.91f, 0.98f, 1f)),
            new PerkDefinition(
                PerkId.RicochetSplit,
                "split",
                "SPL",
                "Ricochet Split",
                "First wall bounce of every 4th orb spawns a temporary ghost orb.",
                new Color(0.75f, 0.52f, 0.99f, 1f))
        };

        public static PerkDefinition Get(PerkId id)
        {
            return AllPerks[(int)id];
        }

        /// <summary>
        /// Zero-allocation Fisher-Yates 3-card draft sampler using a caller-owned scratch buffer.
        /// </summary>
        public static void SampleThreeChoices(System.Random rng, PerkId[] scratchSix, PerkId[] outThree)
        {
            for (int i = 0; i < Count; i++)
            {
                scratchSix[i] = (PerkId)i;
            }

            for (int i = Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                PerkId tmp = scratchSix[i];
                scratchSix[i] = scratchSix[j];
                scratchSix[j] = tmp;
            }

            outThree[0] = scratchSix[0];
            outThree[1] = scratchSix[1];
            outThree[2] = scratchSix[2];
        }
    }
}
