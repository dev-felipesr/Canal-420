using System;
using System.Collections.Generic;
using UnityEngine;

namespace Canal420.Core
{
    public sealed class InventoryItemDef
    {
        public string id;
        public string displayName;
        public string subtitleHint;
        public string inspectTargetName;
        public string description;
        public bool isKeyItem;
        public int dayAcquired;

        public InventoryItemDef Clone(int overrideDayAcquired = -1)
        {
            return new InventoryItemDef
            {
                id = id,
                displayName = displayName,
                subtitleHint = subtitleHint,
                inspectTargetName = inspectTargetName,
                description = description,
                isKeyItem = isKeyItem,
                dayAcquired = overrideDayAcquired > 0 ? overrideDayAcquired : dayAcquired
            };
        }
    }

    public static class InventoryState
    {
        public const string SafeCorridorKeyId = "chave_porta_corredor";
        public const string Day3CorridorPowerItemId = "energia_corredor_ativa";

        public static bool HasDay3CorridorPower { get; private set; }

        private static readonly HashSet<string> heldItems = new HashSet<string>();
        private static readonly List<string> acquisitionOrder = new List<string>();
        private static readonly Dictionary<string, int> acquiredDays = new Dictionary<string, int>();

        private static readonly Dictionary<string, InventoryItemDef> itemCatalog =
            new Dictionary<string, InventoryItemDef>
            {
                {
                    "chave_escritorio",
                    new InventoryItemDef
                    {
                        id = "chave_escritorio",
                        displayName = "Chave do Escritório",
                        subtitleHint = "Chave pequena com fita azul desbotada.",
                        inspectTargetName = "Chave_Escritorio_Mesh",
                        description = "Chave simples presa a um pedaço de fita adesiva azul. Abre a porta do escritório no corredor.",
                        isKeyItem = true,
                        dayAcquired = 1
                    }
                },
                {
                    "pilhas_controle",
                    new InventoryItemDef
                    {
                        id = "pilhas_controle",
                        displayName = "Pilhas AA",
                        subtitleHint = "Par de pilhas alcalinas para o controle da TV.",
                        inspectTargetName = "Pilhas_AA_Visual",
                        description = "Duas pilhas AA gastas na carcaça, mas ainda com carga suficiente para o controle remoto da sala.",
                        isKeyItem = true,
                        dayAcquired = 1
                    }
                },
                {
                    "fita_secretaria",
                    new InventoryItemDef
                    {
                        id = "fita_secretaria",
                        displayName = "Microfita Cassete",
                        subtitleHint = "Fita da secretária eletrônica encontrada no banheiro.",
                        inspectTargetName = "Fita_Cassete_Mesh",
                        description = "Microcassete sem etiqueta com a fita magnética parcialmente frouxa. Encaixa na secretária eletrônica do corredor.",
                        isKeyItem = true,
                        dayAcquired = 2
                    }
                },
                {
                    "lanterna_dia3",
                    new InventoryItemDef
                    {
                        id = "lanterna_dia3",
                        displayName = "Lanterna de Mão",
                        subtitleHint = "Lanterna pesada de emergência. [F] Ligar  |  [V] Foco.",
                        inspectTargetName = "Lanterna_Sem_Tampa",
                        description = "Lanterna metálica antiga guardada na gaveta da cozinha. O filamento falha perto de interferências elétricas.",
                        isKeyItem = true,
                        dayAcquired = 3
                    }
                },
                {
                    "fusivel_reserva",
                    new InventoryItemDef
                    {
                        id = "fusivel_reserva",
                        displayName = "Fusível de Louça",
                        subtitleHint = "Fusível cerâmico intacto de 20A.",
                        inspectTargetName = "Fusivel_Ceramico_D3",
                        description = "Fusível reserva de porcelana encontrado na caixa de ferramentas do banheiro. Compatível com o quadro de força da cozinha.",
                        isKeyItem = true,
                        dayAcquired = 3
                    }
                },
                {
                    "energia_corredor_ativa",
                    new InventoryItemDef
                    {
                        id = "energia_corredor_ativa",
                        displayName = "Circuito do Corredor Religado",
                        subtitleHint = "Energia restaurada no circuito Leste.",
                        inspectTargetName = "",
                        description = "Estado elétrico do sobrado: o fusível novo restabeleceu energia parcial para a tomada do cofre no corredor.",
                        isKeyItem = false,
                        dayAcquired = 3
                    }
                },
                {
                    "chave_arquivo_pessoal",
                    new InventoryItemDef
                    {
                        id = "chave_arquivo_pessoal",
                        displayName = "Chave do Arquivo",
                        subtitleHint = "Chave pequena achada no bolso do casaco cinza.",
                        inspectTargetName = "Chaveiro_Portao",
                        description = "Chave prateada de gaveteiro metálico escondida no forro do casaco de lã cinza de Margaret.",
                        isKeyItem = true,
                        dayAcquired = 3
                    }
                },
                {
                    SafeCorridorKeyId,
                    new InventoryItemDef
                    {
                        id = SafeCorridorKeyId,
                        displayName = "Chave de Latão",
                        subtitleHint = "Chave pesada guardada dentro do cofre CR-90.",
                        inspectTargetName = "Chave_Latao_Detalhada",
                        description = "Chave de latão fria e pesada. Abre a porta trancada no fim do corredor leste.",
                        isKeyItem = true,
                        dayAcquired = 3
                    }
                }
            };

        public static event Action<string> OnItemAdded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ClearAll();
            OnItemAdded = null;
        }

        private static string Normalize(string id)
        {
            if (string.IsNullOrEmpty(id))
                return string.Empty;

            int len = id.Length;
            if (char.IsWhiteSpace(id[0]) || char.IsWhiteSpace(id[len - 1]))
                return id.Trim().ToLowerInvariant();

            for (int i = 0; i < len; i++)
            {
                if (char.IsUpper(id[i]))
                    return id.Trim().ToLowerInvariant();
            }

            return id;
        }

        public static void ClearAll()
        {
            heldItems.Clear();
            acquisitionOrder.Clear();
            acquiredDays.Clear();
            HasDay3CorridorPower = false;
        }

        public static bool IsCatalogItem(string itemId) => itemCatalog.ContainsKey(Normalize(itemId));

        public static void AddItem(string itemId)
        {
            string norm = Normalize(itemId);
            // Clues and object task IDs belong to the journal, never to the pickup bus.
            if (!itemCatalog.TryGetValue(norm, out InventoryItemDef catalogDef))
                return;

            if (heldItems.Add(norm))
            {
                if (!acquisitionOrder.Contains(norm))
                {
                    acquisitionOrder.Add(norm);
                }

                int day = 1;
                if (DayManager.Instance != null)
                {
                    day = (int)DayManager.Instance.CurrentDay;
                }
                else if (catalogDef.dayAcquired > 0)
                {
                    day = catalogDef.dayAcquired;
                }
                acquiredDays[norm] = day;
                if (norm == Day3CorridorPowerItemId)
                    HasDay3CorridorPower = true;

                OnItemAdded?.Invoke(norm);
            }
        }

        public static bool RemoveItem(string itemId)
        {
            string norm = Normalize(itemId);
            if (string.IsNullOrEmpty(norm))
                return false;

            bool removed = heldItems.Remove(norm);
            if (removed)
            {
                acquisitionOrder.Remove(norm);
                acquiredDays.Remove(norm);
                if (norm == Day3CorridorPowerItemId)
                    HasDay3CorridorPower = false;
            }
            return removed;
        }

        public static bool HasItem(string itemId)
        {
            string norm = Normalize(itemId);
            return !string.IsNullOrEmpty(norm) && heldItems.Contains(norm);
        }

        public static InventoryItemDef GetItemDefinition(string id)
        {
            string norm = Normalize(id);
            if (string.IsNullOrEmpty(norm))
                return null;

            int trackedDay = acquiredDays.TryGetValue(norm, out int d) ? d : 0;
            if (itemCatalog.TryGetValue(norm, out InventoryItemDef def))
            {
                return def.Clone(trackedDay > 0 ? trackedDay : def.dayAcquired);
            }

            return new InventoryItemDef
            {
                id = norm,
                displayName = norm,
                subtitleHint = string.Empty,
                inspectTargetName = string.Empty,
                description = string.Empty,
                isKeyItem = true,
                dayAcquired = trackedDay > 0 ? trackedDay : 1
            };
        }

        public static List<InventoryItemDef> GetOwnedItems(bool includeStateFlags = false)
        {
            var result = new List<InventoryItemDef>(acquisitionOrder.Count);
            for (int i = 0; i < acquisitionOrder.Count; i++)
            {
                string id = acquisitionOrder[i];
                if (!heldItems.Contains(id))
                    continue;

                InventoryItemDef def = GetItemDefinition(id);
                if (def == null)
                    continue;

                if (!includeStateFlags && !def.isKeyItem)
                    continue;

                result.Add(def);
            }
            return result;
        }

        public static List<string> ExportOwnedItemIds()
        {
            var result = new List<string>(acquisitionOrder.Count);
            for (int i = 0; i < acquisitionOrder.Count; i++)
            {
                string id = acquisitionOrder[i];
                if (!string.IsNullOrEmpty(id) && heldItems.Contains(id) && !result.Contains(id))
                    result.Add(id);
            }
            return result;
        }

        public static void HydrateFromSave(IEnumerable<string> itemIds)
        {
            if (itemIds == null)
                return;

            foreach (string rawId in itemIds)
            {
                string norm = Normalize(rawId);
                if (string.IsNullOrEmpty(norm) || !itemCatalog.ContainsKey(norm))
                    continue;

                if (heldItems.Add(norm))
                {
                    acquisitionOrder.Add(norm);
                    InventoryItemDef catalogDef = itemCatalog[norm];
                    int day = DayManager.Instance != null ? Mathf.Max(1, (int)DayManager.Instance.CurrentDay) : catalogDef.dayAcquired;
                    if (catalogDef.dayAcquired > 0)
                        day = catalogDef.dayAcquired;
                    acquiredDays[norm] = day;
                    if (norm == Day3CorridorPowerItemId)
                        HasDay3CorridorPower = true;
                }
            }
        }
    }
}
