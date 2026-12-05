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

        // Cage de Fish Attractor : délai entre deux tentatives. Le mod donne 900 s au niveau 0 de Pêche et descend
        // jusqu'à 600 s au niveau 100 ; on garde cette baisse d'un tiers, à partir du délai voulu au niveau 0.
        public static double TrapInterval(double originalSeconds, double minutesAtZero)
            => originalSeconds * Math.Max(0.5, minutesAtZero) * 60.0 / 900.0;

        // Cage de Fish Attractor : heure de la tentative suivante une fois la prise ramassée. Elle part de l'heure
        // prévue de la précédente (rattrapage des tentatives manquées), jamais plus tard que maintenant + délai.
        public static double TrapNextDue(double previousDue, double interval, double now)
            => previousDue <= 0 ? now + interval : Math.Min(previousDue + interval, now + interval);

        // Cage de Fish Attractor : chance de perdre l'appât sans prise, l'inverse de la chance de prise voulue.
        public static double TrapLoss(double catchPercent) => 1.0 - Math.Max(0.0, Math.Min(100.0, catchPercent)) / 100.0;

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
