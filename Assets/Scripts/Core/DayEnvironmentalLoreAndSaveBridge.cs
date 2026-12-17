using System;
using System.Collections.Generic;
using UnityEngine;
using Canal420.Audio;
using Canal420.Core.Persistence;
using Canal420.Interaction;

namespace Canal420.Core
{
    /// <summary>
    /// Helper extracted from DayManager to keep DayManager below the 4,000-LOC decomposition threshold
    /// while centralizing save-flag hydration and fixed environmental lore configuration.
    /// </summary>
    internal static class DayEnvironmentalLoreAndSaveBridge
    {
        public static List<string> ExportCompletedFlags(
            HashSet<string> day1Tasks,
            HashSet<string> day2Events,
            HashSet<string> day3Clues)
        {
            var flags = new List<string>();
            if (day1Tasks != null)
            {
                foreach (string t in day1Tasks)
                    if (!string.IsNullOrEmpty(t)) flags.Add("d1:" + t);
            }
            if (day2Events != null)
            {
                foreach (string e in day2Events)
                    if (!string.IsNullOrEmpty(e)) flags.Add("d2:" + e);
            }
            if (day3Clues != null)
            {
                foreach (string c in day3Clues)
                    if (!string.IsNullOrEmpty(c)) flags.Add("d3:" + c);
            }
            return flags;
        }

        public static void RestoreFromSaveSlot(DayManager dm, SaveSlotData slot)
        {
            if (dm == null || slot == null)
                return;

            if (slot.completedFlags != null)
            {
                for (int i = 0; i < slot.completedFlags.Count; i++)
                {
                    string f = slot.completedFlags[i];
                    if (string.IsNullOrEmpty(f)) continue;
                    if (f.StartsWith("d1:", StringComparison.Ordinal))
                        dm.CompletedDay1TasksRef.Add(f.Substring(3));
                    else if (f.StartsWith("d2:", StringComparison.Ordinal))
                        dm.CompletedDay2LinearEventsRef.Add(f.Substring(3));
                    else if (f.StartsWith("d3:", StringComparison.Ordinal))
                        dm.CompletedDay3CluesRef.Add(f.Substring(3));
                }
            }

            if (slot.carryOverItemIds != null && slot.carryOverItemIds.Count > 0)
            {
                InventoryState.HydrateFromSave(slot.carryOverItemIds);
                if (dm.CurrentDay == GameDay.Day3 && InventoryState.HasItem("lanterna_dia3"))
                {
                    dm.EnsureFlashlightControllerInternal();
                    if (dm.FlashlightControllerRef != null)
                    {
                        dm.FlashlightControllerRef.SetEquipped(true, turnOnImmediately: false, playSound: false);
                    }
                    dm.SetKitchenDrawerFlashlightVisualVisibleInternal(false);
                }
            }
        }

        public static void SyncKitchenOvenForDay(DayManager dm, GameDay day)
        {
            if (dm == null) return;
            dm.EnsureEnvironmentalLoreInspectablesInternal();
            bool readMargaretNote = day == GameDay.Day3 && dm.CompletedDay3CluesRef.Contains("bilhete_margaret_dia3_opc");

            InspectableObject ovenPlateInspectable = dm.OvenPlateInspectableRef;
            if (ovenPlateInspectable != null)
            {
                if (readMargaretNote)
                {
                    ovenPlateInspectable.ConfigureTask(
                        id: "prato_forno_opc",
                        prompt: "Olhar o prato guardado no forno",
                        subtitle: "Ela realmente deixou o jantar... tá intocado desde setembro.",
                        repeatSubtitle: "Secou no prato faz mais de um ano.",
                        linear: false,
                        sound: FoleySoundId.GlassInspect
                    );
                }
                else if (day == GameDay.Day3)
                {
                    ovenPlateInspectable.ConfigureTask(
                        id: "prato_forno_opc",
                        prompt: "Olhar o prato no forno",
                        subtitle: "Comida tampada no forno desligado... faz tempo que tá aqui.",
                        repeatSubtitle: "Tá frio.",
                        linear: false,
                        sound: FoleySoundId.GlassInspect
                    );
                }
                else
                {
                    ovenPlateInspectable.ConfigureTask(
                        id: "prato_forno_opc",
                        prompt: "Olhar o prato no forno",
                        subtitle: "Um prato fundo tampado... nem lembro quando guardei comida aqui.",
                        repeatSubtitle: "Tá gelado.",
                        linear: false,
                        sound: FoleySoundId.GlassInspect
                    );
                }
                ovenPlateInspectable.SetInteractableState(day != GameDay.Day4_Prelude, resetUsedState: true);
            }

            InspectableObject stoveTopInspectable = dm.StoveTopInspectableRef;
            if (stoveTopInspectable != null)
            {
                if (ovenPlateInspectable == null && readMargaretNote)
                {
                    stoveTopInspectable.ConfigureTask(
                        id: "fogao_opc",
                        prompt: "Olhar o prato guardado no forno",
                        subtitle: "Ela realmente deixou o jantar... tá intocado desde setembro.",
                        repeatSubtitle: "Secou no prato faz mais de um ano.",
                        linear: false,
                        sound: FoleySoundId.GlassInspect
                    );
                }
                else
                {
                    stoveTopInspectable.ConfigureTask(
                        id: "fogao_opc",
                        prompt: "Olhar o fogão",
                        subtitle: "Só tenho usado uma boca pra esquentar água do café.",
                        repeatSubtitle: "Tá frio.",
                        linear: false,
                        sound: FoleySoundId.MetalInspect
                    );
                }
                stoveTopInspectable.SetInteractableState(day != GameDay.Day4_Prelude, resetUsedState: readMargaretNote);
            }
        }

        public static void SyncFridgeNotesDocument(DayManager dm)
        {
            if (dm == null) return;
            dm.EnsureEnvironmentalLoreInspectablesInternal();
            InspectableObject fridgeNotesInspectable = dm.FridgeNotesInspectableRef;
            if (fridgeNotesInspectable == null) return;

            fridgeNotesInspectable.ConfigureDocument(
                id: "geladeira_bilhetes_opc",
                prompt: "Ler os papéis na geladeira",
                docTitle: "PAPÉIS NA PORTA DA GELADEIRA",
                docBody:
                    "LISTA DA SEMANA\n" +
                    "- Leite\n" +
                    "- Maçã\n" +
                    "- Sabonete inf.\n" +
                    "- Pão de forma\n" +
                    "- Café\n\n" +
                    "------------------------------\n" +
                    "AVISO DE DÉBITO — CONTA LUZ / ÁGUA\n" +
                    "SITUAÇÃO: VENCIDA\n" +
                    "Rua das Acácias, 420 — Santos/SP",
                afterReadThought: "Um monte de conta vencida... e a lista de mercado dela no ímã. Nunca tirei.",
                repeatThought: "A tinta já tá quase apagando.",
                linear: false,
                style: DocumentStyle.HandwrittenNote,
                extraSound: FoleySoundId.PaperRustle
            );
            fridgeNotesInspectable.SetInteractableState(dm.CurrentDay != GameDay.Day4_Prelude, resetUsedState: true);
        }

        public static void SyncMantleClockInspectable(DayManager dm, GameDay day)
        {
            if (dm == null) return;
            dm.EnsureEnvironmentalLoreInspectablesInternal();
            InspectableObject mantleClockInspectable = dm.MantleClockInspectableRef;
            if (mantleClockInspectable == null) return;

            if (day == GameDay.Day3)
            {
                mantleClockInspectable.ConfigureTask(
                    id: "relogio_estante_parado_opc",
                    prompt: "Olhar o relógio parado",
                    subtitle: "Parado em vinte e três e quarenta... dezoito segundos. Dois minutos antes daquele plantão.",
                    repeatSubtitle: "Onze e quarenta. Dois minutos antes das onze e quarenta e dois.",
                    linear: false,
                    sound: FoleySoundId.MetalInspect
                );
            }
            else if (day == GameDay.Day2)
            {
                mantleClockInspectable.ConfigureTask(
                    id: "relogio_estante_parado_opc",
                    prompt: "Olhar o relógio parado",
                    subtitle: "Parado em onze e quarenta e dezoito segundos. A pilha deve ter acabado faz tempo.",
                    repeatSubtitle: "Os ponteiros não saem das onze e quarenta.",
                    linear: false,
                    sound: FoleySoundId.MetalInspect
                );
            }
            else
            {
                mantleClockInspectable.ConfigureTask(
                    id: "relogio_estante_parado_opc",
                    prompt: "Olhar o relógio parado",
                    subtitle: "Parado em vinte e três e quarenta... faz tempo que eu não dou corda nisso.",
                    repeatSubtitle: "Os ponteiros não saem das onze e quarenta.",
                    linear: false,
                    sound: FoleySoundId.MetalInspect
                );
            }
            mantleClockInspectable.SetInteractableState(day != GameDay.Day4_Prelude, resetUsedState: true);
        }
    }
}
