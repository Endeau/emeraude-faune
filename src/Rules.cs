// Règles d'Emeraude Faune sans dépendance à Unity, testées dans tests/.
using System;
using System.Collections.Generic;

namespace EmeraudeFaune
{
    public static class Rules
    {
        public const float TwoStarChance = 0.01f;
        public const float OneStarChance = 0.05f;

        // CharacterDrop tire Random.Range(int min, int max) : le max est exclu, on écrit donc le max voulu + 1.
        public static int AmountMax(int inclusiveMax) => inclusiveMax + 1;

        // Quantité la plus haute vraiment donnée par une entrée CharacterDrop (pour le journal).
        public static int DisplayMax(int amountMin, int amountMax) => amountMax > amountMin ? amountMax - 1 : amountMin;

        // Cage de Fish Attractor : avec baitOnly, tout poisson qui mord à l'appât compte comme déjà pêché (le mod
        // l'accepte alors dans tous les biomes). Renvoie un nouvel ensemble, celui du mod n'est pas touché.
        public static HashSet<string> TrapKnownFish(HashSet<string> known, IEnumerable<string> baitFish, bool baitOnly)
        {
            if (!baitOnly) return known;
            var all = known == null ? new HashSet<string>(StringComparer.Ordinal) : new HashSet<string>(known, StringComparer.Ordinal);
            all.UnionWith(baitFish);
            return all;
        }

        // Valeur à mettre dans Procreation.m_minOffspringLevel au moment de la naissance. Le jeu donne au petit
        // Max(m_minOffspringLevel, niveau de la mère) : une mère étoilée (niveau 2 ou plus) garde la règle vanilla.
        // roll est un tirage uniforme dans [0, 1].
        public static int OffspringMinLevel(int motherLevel, float roll, int vanillaMin)
        {
            if (motherLevel > 1) return vanillaMin;
            int rolled = roll < TwoStarChance ? 3 : roll < TwoStarChance + OneStarChance ? 2 : vanillaMin;
            return Math.Max(rolled, vanillaMin);
        }
    }
}
