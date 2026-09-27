using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace TE2Archipelago
{
    /// <summary>
    /// Sauvegarde locale propre à un slot (seed + joueur) : ce qui ne peut pas être
    /// reconstruit à partir des données du serveur Archipelago.
    /// Format texte clé=valeur pour ne pas dépendre de Newtonsoft (le jeu embarque sa propre copie).
    /// </summary>
    public sealed class SlotSave
    {
        /// <summary>Nombre d'objets reçus déjà traités (les objets consommables ne sont livrés qu'une fois).</summary>
        public int ProcessedItemCount;

        /// <summary>Progression d'entraînement "virtuelle", partagée entre toutes les prisons.</summary>
        public float TrainedStrength = StatRules.BaseStat;
        public float TrainedStamina = StatRules.BaseStat;
        public float TrainedIntellect = StatRules.BaseStat;

        /// <summary>Objets et pièges reçus mais pas encore livrés (le joueur n'était pas dans une prison).</summary>
        public readonly List<PendingDelivery> PendingDeliveries = new List<PendingDelivery>();

        /// <summary>Locations validées hors connexion, envoyées à la reconnexion.</summary>
        public readonly List<string> PendingChecks = new List<string>();

        public bool GoalSent;

        private string m_Path;

        public struct PendingDelivery
        {
            public string ItemName;
            public string Sender;
        }

        public static SlotSave Load(string path)
        {
            SlotSave save = new SlotSave { m_Path = path };
            if (!File.Exists(path))
            {
                return save;
            }
            try
            {
                foreach (string rawLine in File.ReadAllLines(path))
                {
                    int sep = rawLine.IndexOf('=');
                    if (sep <= 0)
                    {
                        continue;
                    }
                    string key = rawLine.Substring(0, sep);
                    string value = rawLine.Substring(sep + 1);
                    switch (key)
                    {
                        case "processed": save.ProcessedItemCount = int.Parse(value, CultureInfo.InvariantCulture); break;
                        case "trained_strength": save.TrainedStrength = ParseFloat(value); break;
                        case "trained_stamina": save.TrainedStamina = ParseFloat(value); break;
                        case "trained_intellect": save.TrainedIntellect = ParseFloat(value); break;
                        case "goal_sent": save.GoalSent = value == "1"; break;
                        case "pending_check": save.PendingChecks.Add(Unescape(value)); break;
                        case "pending_item":
                        {
                            int tab = value.IndexOf('\t');
                            save.PendingDeliveries.Add(new PendingDelivery
                            {
                                ItemName = Unescape(tab < 0 ? value : value.Substring(0, tab)),
                                Sender = tab < 0 ? string.Empty : Unescape(value.Substring(tab + 1)),
                            });
                            break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Lecture de la sauvegarde impossible (" + path + ") : " + e);
            }
            return save;
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(m_Path))
            {
                return;
            }
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("processed=").Append(ProcessedItemCount.ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("trained_strength=").Append(TrainedStrength.ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("trained_stamina=").Append(TrainedStamina.ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("trained_intellect=").Append(TrainedIntellect.ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("goal_sent=").Append(GoalSent ? "1" : "0").Append('\n');
                foreach (string check in PendingChecks)
                {
                    sb.Append("pending_check=").Append(Escape(check)).Append('\n');
                }
                foreach (PendingDelivery item in PendingDeliveries)
                {
                    sb.Append("pending_item=").Append(Escape(item.ItemName)).Append('\t').Append(Escape(item.Sender)).Append('\n');
                }
                Directory.CreateDirectory(Path.GetDirectoryName(m_Path));
                string tmp = m_Path + ".tmp";
                File.WriteAllText(tmp, sb.ToString());
                if (File.Exists(m_Path))
                {
                    File.Delete(m_Path);
                }
                File.Move(tmp, m_Path);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Écriture de la sauvegarde impossible (" + m_Path + ") : " + e);
            }
        }

        private static float ParseFloat(string value)
        {
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        private static string Unescape(string value)
        {
            StringBuilder sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '\\' && i + 1 < value.Length)
                {
                    char n = value[++i];
                    sb.Append(n == 'n' ? '\n' : n == 't' ? '\t' : n);
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }
}
