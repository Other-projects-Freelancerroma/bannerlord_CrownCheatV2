using CrownCheatV2.Settings;
using HarmonyLib;
using SandBox.Missions.AgentBehaviors;
using SandBox.Missions.MissionLogics;
using System;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace CrownCheatV2.Logic.Patches.Battle
{
    internal static class BattleStealthPatch
    {
        public const string SettingKey =
            CheatKeys.PlayerStealthMode;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            Type alarmType =
                typeof(AlarmedBehaviorGroup);

            Type disguiseType =
                typeof(DisguiseMissionLogic);

            // ======================================
            // ВИЗУАЛЬНОЕ ОБНАРУЖЕНИЕ
            // ======================================

            MethodInfo visualFactor = RequireMethod(
                alarmType,
                "GetVisualFactor",
                typeof(Vec3),
                typeof(Agent),
                typeof(MBReadOnlyList<GameEntity>),
                typeof(bool).MakeByRefType(),
                typeof(bool).MakeByRefType());

            // ======================================
            // ОБНАРУЖЕНИЕ ПО ШУМУ ДВИЖЕНИЯ
            // ======================================

            MethodInfo soundFactor = RequireMethod(
                alarmType,
                "GetSoundFactor",
                typeof(Agent),
                typeof(float));

            // ======================================
            // ЗВУКОВЫЕ СОБЫТИЯ
            // ======================================

            MethodInfo soundAlarm = RequireMethod(
                alarmType,
                "OnAddSoundAlarmFactor",
                typeof(Agent),
                typeof(Vec3).MakeByRefType(),
                typeof(float));

            // ======================================
            // ТРЕВОГА ОТ СНАРЯДОВ
            // ======================================

            MethodInfo agentAlarm = RequireMethod(
                alarmType,
                "AddAlarmFactor",
                typeof(float),
                typeof(Agent));

            // ======================================
            // ПОДОЗРЕНИЕ ПРИ МАСКИРОВКЕ
            // ======================================

            MethodInfo suspiciousFactor = RequireMethod(
                disguiseType,
                "GetPlayerSuspiciousFactor",
                typeof(float));

            // ======================================
            // УСТАНОВКА ПАТЧЕЙ
            // ======================================

            harmony.Patch(
                visualFactor,
                prefix: GetPatch(
                    nameof(VisualFactorPrefix)));

            harmony.Patch(
                soundFactor,
                prefix: GetPatch(
                    nameof(SoundFactorPrefix)));

            harmony.Patch(
                soundAlarm,
                prefix: GetPatch(
                    nameof(SoundAlarmPrefix)));

            harmony.Patch(
                agentAlarm,
                prefix: GetPatch(
                    nameof(AgentAlarmPrefix)));

            harmony.Patch(
                suspiciousFactor,
                prefix: GetPatch(
                    nameof(SuspiciousFactorPrefix)));
        }

        // ==========================================
        // ПРОВЕРКА ГЛАВНОГО ГЕРОЯ
        // ==========================================

        private static bool IsPlayerAgent(
            Agent agent)
        {
            if (agent == null)
                return false;

            // Если герой находится верхом,
            // шум его скакуна также не выдаёт его.

            if (agent.IsMount)
            {
                agent = agent.RiderAgent;
            }

            if (agent == null ||
                !agent.IsHuman ||
                !agent.IsActive())
            {
                return false;
            }

            CharacterObject playerCharacter =
                CharacterObject.PlayerCharacter;

            return playerCharacter != null &&
                   agent.Character == playerCharacter;
        }

        // ==========================================
        // ПРОВЕРКА РЕЖИМА МИССИИ
        // ==========================================

        private static bool IsSupportedMission(
            Mission mission)
        {
            if (Campaign.Current == null ||
                GameNetwork.IsSessionActive)
            {
                return false;
            }

            if (mission == null ||
                mission != Mission.Current ||
                mission.MissionEnded)
            {
                return false;
            }

            if (mission.CurrentState !=
                Mission.State.Continuing)
            {
                return false;
            }

            // Обычные сражения не изменяем.

            if (mission.Mode == MissionMode.Battle)
                return false;

            // Штатные миссии скрытности.

            if (mission.Mode == MissionMode.Stealth)
                return true;

            // Проникновение в поселение
            // с использованием маскировки.

            return mission.GetMissionBehavior
                <DisguiseMissionLogic>() != null;
        }

        // ==========================================
        // ПРОВЕРКА НЕОБХОДИМОСТИ СКРЫТНОСТИ
        // ==========================================

        private static bool ShouldIgnorePlayer(
            Agent observer,
            Agent target)
        {
            if (!IsPlayerAgent(target))
                return false;

            if (!CheatSettings.Get(SettingKey))
                return false;

            if (observer == null ||
                observer == target ||
                !observer.IsHuman ||
                !observer.IsAIControlled ||
                !observer.IsActive())
            {
                return false;
            }

            if (target.Mission != observer.Mission)
                return false;

            return IsSupportedMission(
                observer.Mission);
        }

        // ==========================================
        // ВИЗУАЛЬНОЕ ОБНАРУЖЕНИЕ
        // ==========================================

        private static bool VisualFactorPrefix(
            AlarmedBehaviorGroup __instance,
            Agent currentAgent,
            ref float __result)
        {
            if (!ShouldIgnorePlayer(
                    __instance.OwnerAgent,
                    currentAgent))
            {
                return true;
            }

            // Нулевой вклад видимости ГГ.
            //
            // Остальные параметры обнаружения
            // не изменяются.

            __result = 0f;

            return false;
        }

        // ==========================================
        // ШУМ ШАГОВ И ДВИЖЕНИЯ
        // ==========================================

        private static bool SoundFactorPrefix(
            AlarmedBehaviorGroup __instance,
            Agent currentAgent,
            ref float __result)
        {
            if (!ShouldIgnorePlayer(
                    __instance.OwnerAgent,
                    currentAgent))
            {
                return true;
            }

            __result = 0f;

            return false;
        }

        // ==========================================
        // ЗВУКОВЫЕ СОБЫТИЯ ГЛАВНОГО ГЕРОЯ
        // ==========================================

        private static bool SoundAlarmPrefix(
            AlarmedBehaviorGroup __instance,
            Agent alarmCreatorAgent)
        {
            // Игнорируем исключительно звуковые
            // события с известным источником — ГГ.

            // Звуки окружения, других агентов
            // и сценарные события сохраняются.

            return !ShouldIgnorePlayer(
                __instance.OwnerAgent,
                alarmCreatorAgent);
        }

        // ==========================================
        // ДОПОЛНИТЕЛЬНАЯ ТРЕВОГА ОТ АГЕНТА
        // ==========================================

        private static bool AgentAlarmPrefix(
            AlarmedBehaviorGroup __instance,
            float addedAlarmFactor,
            Agent suspiciousAgent)
        {
            // Не мешаем естественному
            // уменьшению тревоги.

            if (addedAlarmFactor <= 0f)
                return true;

            // Подавляем только повышение тревоги,
            // источником которого является ГГ.

            return !ShouldIgnorePlayer(
                __instance.OwnerAgent,
                suspiciousAgent);
        }

        // ==========================================
        // МАСКИРОВКА В ПОСЕЛЕНИЯХ
        // ==========================================

        private static bool SuspiciousFactorPrefix(
            DisguiseMissionLogic __instance,
            ref float __result)
        {
            if (!CheatSettings.Get(SettingKey))
                return true;

            if (!IsSupportedMission(
                    __instance.Mission))
            {
                return true;
            }

            if (!IsPlayerAgent(Agent.Main))
                return true;

            // Подозрение не накапливается.
            //
            // Уже накопленное подозрение
            // постепенно уменьшается средствами
            // штатной игровой логики.

            __result = -0.1f;

            return false;
        }

        // ==========================================
        // ПОИСК ИГРОВЫХ МЕТОДОВ
        // ==========================================

        private static MethodInfo RequireMethod(
            Type type,
            string name,
            params Type[] parameters)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(
                    type,
                    name,
                    parameters);

            if (method == null)
            {
                throw new MissingMethodException(
                    type.FullName,
                    name);
            }

            return method;
        }

        private static HarmonyMethod GetPatch(
            string name)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(
                    typeof(BattleStealthPatch),
                    name);

            if (method == null)
            {
                throw new MissingMethodException(
                    typeof(BattleStealthPatch).FullName,
                    name);
            }

            return new HarmonyMethod(method);
        }
    }
}