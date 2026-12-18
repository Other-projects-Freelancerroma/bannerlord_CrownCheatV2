using System;

namespace CrownCheatV2.UI.Components
{
    internal static class DropdownLayout
    {
        private const float RowHeight = 32f;

        private const int MaxVisibleRows = 9;

        internal static float GetHeight(int itemCount)
        {
            int rows = Math.Max(
                1,
                Math.Min(itemCount, MaxVisibleRows));

            return rows * RowHeight;
        }
    }
}