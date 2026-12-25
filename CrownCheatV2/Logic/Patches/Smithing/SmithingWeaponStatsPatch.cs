using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;
using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Patches.Smithing
{
    internal static class SmithingWeaponStatsPatch
    {
        private const string SaveKey = "CrownCheatV2_SmithingWeaponBonuses_v1";

        private static readonly string[] SettingKeys =
        {
            CheatKeys.SmithingSwingSpeed,
            CheatKeys.SmithingThrustSpeed,
            CheatKeys.SmithingSwingDamage,
            CheatKeys.SmithingThrustDamage,
            CheatKeys.SmithingHandling,
            CheatKeys.SmithingMissileSpeed,
            CheatKeys.SmithingMissileDamage
        };

        // Индексы соответствуют первым шести ключам настроек.
        // Метательный урон хранится в ThrustDamage метательного режима.
        private static readonly string[] StatNames =
        {
            nameof(WeaponComponentData.SwingSpeed),
            nameof(WeaponComponentData.ThrustSpeed),
            nameof(WeaponComponentData.SwingDamage),
            nameof(WeaponComponentData.ThrustDamage),
            nameof(WeaponComponentData.Handling),
            nameof(WeaponComponentData.MissileSpeed)
        };

        private static PropertyInfo[] _stats;
        private static FieldInfo _craftedItemsField;

        // Данные изолированы по экземпляру ванильного поведения кампании.
        // В сохранении хранится только строка, не пользовательские типы.
        private sealed class Record
        {
            internal readonly string Design;
            internal readonly int[] Bonuses;

            internal Record(string design, int[] bonuses)
            {
                Design = design;
                Bonuses = bonuses;
            }
        }

        private sealed class State
        {
            internal readonly Dictionary<string, Record> Records =
                new Dictionary<string, Record>(StringComparer.Ordinal);

            // Метки относятся к конкретным экземплярам режимов оружия.
            // При штатном восстановлении из чертежа создаются новые режимы.
            internal readonly ConditionalWeakTable<WeaponComponentData, object>
                Applied = new ConditionalWeakTable<WeaponComponentData, object>();
        }

        private sealed class Change
        {
            internal readonly WeaponComponentData Weapon;
            internal readonly PropertyInfo Property;
            internal readonly int Before;
            internal readonly int After;

            internal Change(WeaponComponentData weapon, PropertyInfo property,
                int before, int after)
            {
                Weapon = weapon;
                Property = property;
                Before = before;
                After = after;
            }

            internal void Write(int value)
            {
                Property.SetValue(Weapon, value, null);
            }
        }

        private static readonly ConditionalWeakTable<CraftingCampaignBehavior, State>
            States = new ConditionalWeakTable<CraftingCampaignBehavior, State>();

        private static State GetState(CraftingCampaignBehavior behavior)
        {
            return States.GetValue(behavior, _ => new State());
        }

        internal static void Install(Harmony harmony)
        {
            Type behavior = typeof(CraftingCampaignBehavior);

            MethodInfo create = RequireMethod(
                behavior, "CreateCraftedWeaponInFreeBuildMode",
                typeof(Hero), typeof(WeaponDesign), typeof(ItemModifier));

            MethodInfo sync = RequireMethod(behavior, "SyncData", typeof(IDataStore));
            MethodInfo restore = RequireMethod(behavior, "InitializeCraftedItemData");

            MethodInfo loaded = RequireNamedMethod(behavior, "OnGameLoaded");

            if (create.ReturnType != typeof(ItemObject) ||
                sync.ReturnType != typeof(void) ||
                restore.ReturnType != typeof(void) ||
                loaded.ReturnType != typeof(void))
                throw new InvalidOperationException("Unexpected smithing method signatures.");

            FieldInfo items = AccessTools.DeclaredField(behavior, "_craftedItemDictionary");

            if (items == null || !typeof(IDictionary).IsAssignableFrom(items.FieldType) ||
                !items.FieldType.IsGenericType ||
                items.FieldType.GetGenericArguments()[0] != typeof(ItemObject))
                throw new MissingFieldException(behavior.FullName, "_craftedItemDictionary");

            // Проверяем все свойства заранее. Не патчим глобальные геттеры.
            var stats = new PropertyInfo[StatNames.Length];

            for (int i = 0; i < stats.Length; i++)
            {
                PropertyInfo property = AccessTools.DeclaredProperty(
                    typeof(WeaponComponentData), StatNames[i]);

                if (property == null || property.PropertyType != typeof(int) ||
                    property.GetGetMethod(true) == null ||
                    property.GetSetMethod(true) == null)
                    throw new MissingMemberException(
                        typeof(WeaponComponentData).FullName, StatNames[i]);

                stats[i] = property;
            }

            _stats = stats;
            _craftedItemsField = items;

            Type patch = typeof(SmithingWeaponStatsPatch);

            harmony.Patch(create,
                postfix: CreatePatch(patch, nameof(CreatePostfix)));

            harmony.Patch(sync,
                postfix: CreatePatch(patch, nameof(SyncPostfix)));

            harmony.Patch(restore,
                postfix: CreatePatch(patch, nameof(RestorePostfix)));

            // Резервная попытка после загрузки. Метки исключают повторное
            // применение к тем же экземплярам WeaponComponentData.
            harmony.Patch(loaded,
                postfix: CreatePatch(patch, nameof(RestorePostfix)));
        }

        // Только свободная ручная ковка. Ванильный метод уже начислил опыт,
        // потратил материалы, определил качество и зарегистрировал изделие.
        private static void CreatePostfix(
            CraftingCampaignBehavior __instance, Hero __0, ItemObject __result)
        {
            if (!PatchManager.IsSmithingWeaponStatsAvailable ||
                Campaign.Current == null || __0 == null || __result == null ||
                !(GameStateManager.Current?.ActiveState is CraftingState))
                return;

            try
            {
                if (__0 != Hero.MainHero &&
                    (Clan.PlayerClan == null || __0.Clan != Clan.PlayerClan ||
                     __0.PartyBelongedTo != MobileParty.MainParty))
                    return;

                if (!__result.IsCraftedByPlayer ||
                    string.IsNullOrEmpty(__result.StringId))
                    return;

                int[] bonuses = new int[SettingKeys.Length];
                bool any = false;

                for (int i = 0; i < bonuses.Length; i++)
                {
                    bonuses[i] = Math.Max(0, CheatSettings.GetInt(SettingKeys[i]));
                    any |= bonuses[i] > 0;
                }

                if (!any)
                    return;

                string design = GetDesignIdentity(__result);
                if (design == null)
                    return;

                State state = GetState(__instance);

                // Не переписываем уже выданные изделия.
                if (state.Records.ContainsKey(__result.StringId))
                    return;

                // Ваниль уже внесла именно этот объект в словарь оружия.
                var items = _craftedItemsField.GetValue(__instance) as IDictionary;

                if (items == null || !items.Contains(__result))
                    return;

                if (Apply(state, __result, bonuses))
                {
                    state.Records.Add(__result.StringId, new Record(design, bonuses));
                    CheatLogger.Info("Бонусы кузницы применены: " + __result.StringId);
                }
            }
            catch (Exception exception)
            {
                CheatLogger.Error("Не удалось улучшить выкованное оружие.", exception);
            }
        }

        private static void SyncPostfix(CraftingCampaignBehavior __instance, IDataStore __0)
        {
            if (!PatchManager.IsSmithingWeaponStatsAvailable || __0 == null)
                return;

            try
            {
                State state = GetState(__instance);
                string data = __0.IsLoading ? string.Empty : Serialize(state);
                __0.SyncData(SaveKey, ref data);

                if (__0.IsLoading)
                {
                    Deserialize(state, data);
                    if (state.Records.Count > 0)
                        CheatLogger.Info("Загружены записи бонусов кузницы: " +
                            state.Records.Count.ToString(CultureInfo.InvariantCulture));
                }
            }
            catch (Exception exception)
            {
                CheatLogger.Error("Ошибка сохранения бонусов кузницы.", exception);
            }
        }

        // Восстанавливаем только зарегистрированные ранее изделия, а не
        // текущее содержимое инвентаря: оружие может лежать где угодно.
        private static void RestorePostfix(CraftingCampaignBehavior __instance)
        {
            if (!PatchManager.IsSmithingWeaponStatsAvailable)
                return;

            try
            {
                State state = GetState(__instance);
                if (state.Records.Count == 0)
                    return;

                var items = _craftedItemsField.GetValue(__instance) as IDictionary;

                if (items == null)
                    return;

                int restored = 0;

                foreach (DictionaryEntry entry in items)
                {
                    ItemObject item = entry.Key as ItemObject;

                    if (item == null || !item.IsCraftedByPlayer ||
                        string.IsNullOrEmpty(item.StringId) ||
                        !state.Records.TryGetValue(item.StringId, out Record record))
                        continue;

                    try
                    {
                        if (string.Equals(record.Design, GetDesignIdentity(item),
                            StringComparison.Ordinal) && Apply(state, item, record.Bonuses))
                            restored++;
                    }
                    catch (Exception exception)
                    {
                        CheatLogger.Error("Ошибка восстановления бонусов изделия: " +
                            item.StringId, exception);
                    }
                }

                if (restored > 0)
                    CheatLogger.Info("Восстановлены бонусы изделий: " +
                        restored.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception exception)
            {
                CheatLogger.Error("Ошибка восстановления бонусов кузницы.", exception);
            }
        }

        // Не используем имена предметов: переименование не должно сбрасывать бонусы.
        // Шаблон, детали и масштаб защищают от ошибочного совпадения ID.
        private static string GetDesignIdentity(ItemObject item)
        {
            WeaponDesign design = item.WeaponDesign;
            if (design == null || design.Template == null || design.UsedPieces == null)
                return null;

            var result = new StringBuilder();
            AppendIdentity(result, design.Template.StringId);

            foreach (WeaponDesignElement element in design.UsedPieces)
            {
                if (element == null || !element.IsValid || element.CraftingPiece == null)
                {
                    AppendIdentity(result, string.Empty);
                    AppendIdentity(result, string.Empty);
                    continue;
                }

                AppendIdentity(result, element.CraftingPiece.StringId);
                AppendIdentity(result, element.ScalePercentage.ToString(
                    CultureInfo.InvariantCulture));
            }

            return result.ToString();
        }

        private static void AppendIdentity(StringBuilder builder, string value)
        {
            value = value ?? string.Empty;
            builder.Append(value.Length.ToString(CultureInfo.InvariantCulture));
            builder.Append(':');
            builder.Append(value);
        }

        private static bool IsThrowingUsage(WeaponComponentData weapon)
        {
            switch (weapon.WeaponClass)
            {
                case WeaponClass.ThrowingAxe:
                case WeaponClass.ThrowingKnife:
                case WeaponClass.Javelin:
                case WeaponClass.Stone:
                    return true;

                default:
                    return false;
            }
        }

        // Сначала полностью готовим список изменений, затем записываем.
        // Нулевые/неприменимые поля никогда не меняются.
        private static bool Apply(State state, ItemObject item, int[] bonuses)
        {
            if (item.WeaponComponent == null || item.Weapons == null)
                return false;

            var changes = new List<Change>();
            var modified = new HashSet<WeaponComponentData>();

            foreach (WeaponComponentData weapon in item.Weapons)
            {
                if (weapon == null || state.Applied.TryGetValue(weapon, out _) ||
                    modified.Contains(weapon))
                    continue;

                int count = changes.Count;

                if (weapon.IsRangedWeapon && IsThrowingUsage(weapon))
                {
                    AddChange(changes, weapon, 5, bonuses[5]); // MissileSpeed
                    AddChange(changes, weapon, 3, bonuses[6]); // MissileDamage = ThrustDamage
                }
                else if (weapon.IsMeleeWeapon)
                {
                    if (weapon.SwingDamage > 0)
                    {
                        AddChange(changes, weapon, 0, bonuses[0]);
                        AddChange(changes, weapon, 2, bonuses[2]);
                    }

                    if (weapon.ThrustDamage > 0)
                    {
                        AddChange(changes, weapon, 1, bonuses[1]);
                        AddChange(changes, weapon, 3, bonuses[3]);
                    }

                    AddChange(changes, weapon, 4, bonuses[4]);
                }

                if (changes.Count != count)
                    modified.Add(weapon);
            }

            if (changes.Count == 0)
                return false;

            int written = 0;

            try
            {
                foreach (Change change in changes)
                {
                    // Учитываем и текущую запись на случай исключения в setter.
                    written++;
                    change.Write(change.After);
                }

                foreach (WeaponComponentData weapon in modified)
                    state.Applied.Add(weapon, new object());

                return true;
            }
            catch
            {
                // Возвращаем исходные значения полностью, не оставляя
                // частично изменённое изделие при ошибке.
                for (int i = written - 1; i >= 0; i--)
                {
                    try { changes[i].Write(changes[i].Before); }
                    catch (Exception rollbackError)
                    {
                        CheatLogger.Error("Ошибка отката характеристик оружия.", rollbackError);
                    }
                }

                foreach (WeaponComponentData weapon in modified)
                    state.Applied.Remove(weapon);

                throw;
            }
        }

        private static void AddChange(List<Change> changes, WeaponComponentData weapon,
            int statIndex, int percent)
        {
            if (percent <= 0)
                return;

            PropertyInfo property = _stats[statIndex];
            int before = (int)property.GetValue(weapon, null);

            // Не превращаем отсутствующий урон или скорость в боевой параметр.
            if (before <= 0)
                return;

            // Считаем в long, исключая переполнение и округление вниз до нуля.
            // Ограничение самого ползунка находится в CheatRegistry.
            long after = ((long)before * (100L + percent) + 50L) / 100L;

            if (after > int.MaxValue || after < before)
                throw new OverflowException("Invalid crafted weapon stat: " + property.Name);

            if (after != before)
                changes.Add(new Change(weapon, property, before, (int)after));
        }

        // Формат: ID и чертёж в Base64 + семь неотрицательных целых процентов.
        // Не сохраняем ItemObject, WeaponComponentData или собственные классы.
        private static string Serialize(State state)
        {
            var result = new StringBuilder();

            foreach (KeyValuePair<string, Record> pair in state.Records)
            {
                result.Append(Encode(pair.Key));
                result.Append('|');
                result.Append(Encode(pair.Value.Design));

                foreach (int value in pair.Value.Bonuses)
                {
                    result.Append('|');
                    result.Append(value.ToString(CultureInfo.InvariantCulture));
                }

                result.Append('\n');
            }

            return result.ToString();
        }

        private static void Deserialize(State state, string data)
        {
            state.Records.Clear();

            if (string.IsNullOrEmpty(data))
                return;

            foreach (string line in data.Split(new[] { '\n' },
                StringSplitOptions.RemoveEmptyEntries))
            {
                try
                {
                    string[] parts = line.Split('|');

                    if (parts.Length != 2 + SettingKeys.Length)
                        continue;

                    string id = Decode(parts[0]);
                    string design = Decode(parts[1]);

                    if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(design))
                        continue;

                    var bonuses = new int[SettingKeys.Length];
                    bool valid = true;
                    bool any = false;

                    for (int i = 0; i < bonuses.Length; i++)
                    {
                        if (!int.TryParse(parts[i + 2], NumberStyles.None,
                            CultureInfo.InvariantCulture, out bonuses[i]) ||
                            bonuses[i] < 0)
                        {
                            valid = false;
                            break;
                        }

                        any |= bonuses[i] > 0;
                    }

                    if (valid && any)
                        state.Records[id] = new Record(design, bonuses);
                }
                catch (FormatException)
                {
                    // Повреждённая запись не должна препятствовать загрузке игры.
                }
            }
        }

        private static string Encode(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
        }

        private static string Decode(string value)
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(value));
        }
    }
}
