using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using SandBox.View.Map;
using SandBox.View.Map.Visuals;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Patches.World
{
    internal static class MapTeleportPatch
    {
        public const string SettingKey =
            CheatKeys.GlobalMapTeleport;

        internal static void Install(Harmony harmony)
        {
            MethodInfo original =
                HarmonyPatchHelper.RequireMethod(
                    typeof(MapScreen),
                    "HandleLeftMouseButtonClick",
                    typeof(MapEntityVisual),
                    typeof(CampaignVec2),
                    typeof(PathFaceRecord),
                    typeof(bool));

            harmony.Patch(
                original,
                transpiler:
                    HarmonyPatchHelper.CreatePatch(
                        typeof(MapTeleportPatch),
                        nameof(TeleportTranspiler)));
        }

        // ==========================================
        // РАЗРЕШЕНИЕ ШТАТНОЙ ТЕЛЕПОРТАЦИИ
        // ==========================================

        private static bool IsTeleportAllowed(
            bool vanillaCheatMode)
        {
            return vanillaCheatMode ||
                   CheatSettings.Get(SettingKey);
        }

        // ==========================================
        // ПЕРЕХВАТ ПРОВЕРКИ РЕЖИМА ЧИТОВ
        // ==========================================

        private static IEnumerable<CodeInstruction>
            TeleportTranspiler(
                IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo cheatModeGetter =
                AccessTools.PropertyGetter(
                    typeof(Game),
                    "CheatMode");

            MethodInfo teleportCheck =
                HarmonyPatchHelper.RequireMethod(
                    typeof(MapTeleportPatch),
                    nameof(IsTeleportAllowed),
                    typeof(bool));

            if (cheatModeGetter == null ||
                cheatModeGetter.ReturnType != typeof(bool))
            {
                throw new InvalidOperationException(
                    "Map teleport: CheatMode getter not found.");
            }

            var codes =
                new List<CodeInstruction>(instructions);

            int targetIndex = -1;
            int matchCount = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                CodeInstruction instruction = codes[i];

                bool isCall =
                    instruction.opcode == OpCodes.Call ||
                    instruction.opcode == OpCodes.Callvirt;

                if (!isCall)
                    continue;

                if (!Equals(
                    instruction.operand,
                    cheatModeGetter))
                {
                    continue;
                }

                targetIndex = i;
                matchCount++;
            }

            // В проверенной версии игры должна
            // существовать ровно одна такая проверка.
            //
            // При изменении метода после обновления
            // игры патч не будет установлен.

            if (matchCount != 1)
            {
                throw new InvalidOperationException(
                    "Map teleport: unexpected CheatMode " +
                    "check count: " + matchCount);
            }

            // Оригинальная проверка сохраняется.
            // Её результат дополнительно учитывает
            // состояние нашего переключателя.
            //
            // Остальная логика метода, включая
            // проверку Ctrl, не изменяется.

            codes.Insert(
                targetIndex + 1,
                new CodeInstruction(
                    OpCodes.Call,
                    teleportCheck));

            return codes;
        }
    }
}