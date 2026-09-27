using System;
using System.Collections.Generic;

namespace TE2Archipelago
{
    public enum ApStat
    {
        Strength,
        Stamina,   // "Cardio" / Vitesse dans le jeu
        Intellect,
    }

    /// <summary>
    /// Reproduit la logique de rules.py (get_items_required_for_stat_value) :
    /// la stat démarre à 30, chaque objet "Progressive X" relève le plafond de `step` points.
    /// L'entraînement fait progresser une valeur "virtuelle" qui déclenche les checks "X Stat: N".
    /// </summary>
    public static class StatRules
    {
        public const float BaseStat = 30f;
        public const float MaxStat = 100f;

        public static string LocationPrefix(ApStat stat)
        {
            switch (stat)
            {
                case ApStat.Strength: return "Strength Stat: ";
                case ApStat.Stamina: return "Stamina Stat: ";
                default: return "Intellect Stat: ";
            }
        }

        /// <summary>Plafond actuel. step == 0 : option désactivée, le joueur a le maximum.</summary>
        public static float Cap(int step, int progressiveCount)
        {
            if (step <= 0)
            {
                return MaxStat;
            }
            return Math.Min(MaxStat, BaseStat + progressiveCount * (float)step);
        }

        /// <summary>Locations de stat atteintes pour une valeur d'entraînement donnée.</summary>
        public static IEnumerable<string> ReachedLocations(ApStat stat, int step, float trainedValue)
        {
            if (step <= 0)
            {
                yield break;
            }
            string prefix = LocationPrefix(stat);
            for (int value = (int)BaseStat; value < (int)MaxStat; value += step)
            {
                if (trainedValue + 0.001f >= value)
                {
                    yield return prefix + value;
                }
            }
            if (trainedValue + 0.001f >= MaxStat)
            {
                yield return prefix + "Max";
            }
        }
    }
}
