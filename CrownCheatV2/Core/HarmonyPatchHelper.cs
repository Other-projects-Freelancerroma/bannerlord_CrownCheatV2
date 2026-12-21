using System;
using System.Reflection;

using HarmonyLib;

namespace CrownCheatV2.Core
{
    internal static class HarmonyPatchHelper
    {
        // ==========================================
        // ПОИСК МЕТОДА ПО ТОЧНОЙ СИГНАТУРЕ
        // ==========================================

        internal static MethodInfo RequireMethod(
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

        // ==========================================
        // ПОИСК МЕТОДА ПО ИМЕНИ
        // ==========================================

        internal static MethodInfo RequireNamedMethod(
            Type type,
            string name)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(
                    type,
                    name);

            if (method == null)
            {
                throw new MissingMethodException(
                    type.FullName,
                    name);
            }

            return method;
        }

        // ==========================================
        // ПОИСК ЕДИНСТВЕННОГО КОНСТРУКТОРА
        // ==========================================

        internal static ConstructorInfo RequireConstructor(
            Type type)
        {
            ConstructorInfo[] constructors =
                type.GetConstructors(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            if (constructors.Length != 1)
            {
                throw new InvalidOperationException(
                    "Unexpected constructor count: " +
                    type.FullName);
            }

            return constructors[0];
        }

        // ==========================================
        // СОЗДАНИЕ HARMONY-ПАТЧА
        // ==========================================

        internal static HarmonyMethod CreatePatch(
            Type patchType,
            string name)
        {
            return new HarmonyMethod(
                RequireNamedMethod(
                    patchType,
                    name));
        }
    }
}