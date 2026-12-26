using System;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    internal static class CheatControlBuilder
    {
        // ==========================================
        // ПРОВЕРКА ДОСТУПНОСТИ
        // ==========================================

        internal static bool IsAvailable(
            string settingKey)
        {
            if (!CheatRegistry.TryGet(
                    settingKey,
                    out CheatDefinition definition))
            {
                CheatLogger.Warning(
                    "Неизвестный чит интерфейса: " +
                    settingKey);

                return false;
            }

            return definition.IsAvailable;
        }

        // ==========================================
        // СОЗДАНИЕ СТАНДАРТНОГО ЭЛЕМЕНТА
        // ==========================================

        internal static void Add(
            FavoriteItemBuilder items,
            string settingKey,
            string description,
            string unavailableText = null)
        {
            if (!items.Wants(settingKey))
                return;

            if (!TryResolve(
                    items,
                    settingKey,
                    unavailableText,
                    out CheatDefinition definition))
            {
                return;
            }

            if (definition.IsSlider)
            {
                items.AddControl(settingKey,
                    () => new SliderVM(
                        definition.Name,
                        description,
                        definition.Key));
            }
            else
            {
                items.AddControl(settingKey,
                    () => new OptionVM(
                        definition.Name,
                        description,
                        definition.Key));
            }
        }

        // ==========================================
        // СОЗДАНИЕ СПЕЦИАЛЬНОГО ЭЛЕМЕНТА
        // ==========================================

        internal static void AddCustom(
            FavoriteItemBuilder items,
            string settingKey,
            Func<string, ItemVM> factory,
            string unavailableText = null)
        {
            if (factory == null)
            {
                throw new ArgumentNullException(
                    nameof(factory));
            }

            if (!items.Wants(settingKey))
                return;

            if (!TryResolve(
                    items,
                    settingKey,
                    unavailableText,
                    out CheatDefinition definition))
            {
                return;
            }

            ItemVM item =
                factory(definition.Name);

            if (item != null)
            {
                items.AddControl(settingKey, () => item);
            }
        }

        // ==========================================
        // ПОЛУЧЕНИЕ ОПИСАНИЯ НАСТРОЙКИ
        // ==========================================

        private static bool TryResolve(
            FavoriteItemBuilder items,
            string settingKey,
            string unavailableText,
            out CheatDefinition definition)
        {
            if (!CheatRegistry.TryGet(
                    settingKey,
                    out definition))
            {
                CheatLogger.Error(
                    "Неизвестный чит интерфейса: " +
                    settingKey);

                items.AddUnavailable(settingKey,
                    new HeaderVM(
                        unavailableText ??
                        "Настройка недоступна: " +
                        settingKey));

                return false;
            }

            if (!definition.IsAvailable)
            {
                items.AddUnavailable(settingKey,
                    new HeaderVM(
                        unavailableText ??
                        definition.Name +
                        " — недоступно"));

                return false;
            }

            return true;
        }
    }
}