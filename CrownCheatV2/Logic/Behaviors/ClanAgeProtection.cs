using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Behaviors
{
    internal static class ClanAgeProtection
    {
        private const int NoAging = 1;
        private const int NoOldAgeDeath = 2;

        private static Campaign _campaign;
        private static string _path;

        private static readonly Dictionary<string, int> Flags =
            new Dictionary<string, int>(StringComparer.Ordinal);

        private static readonly Dictionary<Hero, CampaignTime> FrozenAges =
            new Dictionary<Hero, CampaignTime>();

        internal static bool IsAvailable =>
            Campaign.Current != null &&
            Campaign.Current == _campaign &&
            !string.IsNullOrEmpty(_path);

        internal static void Initialize()
        {
            _campaign = Campaign.Current;
            _path = null;
            Flags.Clear();
            FrozenAges.Clear();

            if (_campaign == null ||
                string.IsNullOrWhiteSpace(_campaign.UniqueGameId))
                return;

            try
            {
                string key;

                using (SHA256 sha = SHA256.Create())
                {
                    key = BitConverter.ToString(
                        sha.ComputeHash(Encoding.UTF8.GetBytes(
                            _campaign.UniqueGameId)))
                        .Replace("-", "");
                }

                _path = Path.Combine(
                    Path.GetDirectoryName(SettingsStorage.ConfigPath),
                    "ClanAgeProtection",
                    key + ".txt");

                if (!File.Exists(_path))
                    return;

                foreach (string line in File.ReadAllLines(_path))
                {
                    string[] parts = line.Split('\t');

                    if (parts.Length != 2 ||
                        !int.TryParse(parts[1], out int flags) ||
                        flags < 1 || flags > 3)
                        continue;

                    string id = Encoding.UTF8.GetString(
                        Convert.FromBase64String(parts[0]));

                    if (!string.IsNullOrEmpty(id))
                        Flags[id] = flags;
                }
            }
            catch (Exception ex)
            {
                Flags.Clear();
                _path = null;
                CheatLogger.Error(
                    "Не удалось загрузить защиту членов клана.", ex);
            }
        }

        private static int GetFlags(Hero hero)
        {
            if (!IsAvailable || hero == null ||
                string.IsNullOrEmpty(hero.StringId) ||
                !Flags.TryGetValue(hero.StringId, out int flags))
                return 0;

            return IsEligible(hero) ? flags : 0;
        }

        private static bool IsEligible(Hero hero)
        {
            return ClanHeroAction.IsEligible(hero, true) ||
                   ClanHeroAction.IsEligible(hero, false);
        }

        internal static bool IsNoAging(Hero hero) =>
            (GetFlags(hero) & NoAging) != 0;

        internal static bool IsNoOldAgeDeath(Hero hero) =>
            (GetFlags(hero) & NoOldAgeDeath) != 0;

        internal static int CountFor(Hero hero)
        {
            int flags = GetFlags(hero);
            return ((flags & NoAging) != 0 ? 1 : 0) +
                   ((flags & NoOldAgeDeath) != 0 ? 1 : 0);
        }

        internal static int ActiveCount =>
            IsAvailable ? ClanHeroAction.GetHeroes(false)
                .Concat(ClanHeroAction.GetHeroes(true))
                .Sum(CountFor) : 0;

        internal static int TotalCount =>
            IsAvailable ? 2 * (ClanHeroAction.GetHeroes(false).Count +
                               ClanHeroAction.GetHeroes(true).Count) : 0;

        internal static int UnavailableCount =>
            PatchManager.IsPlayerIllnessAvailable || !IsAvailable
                ? 0
                : ClanHeroAction.GetHeroes(false)
                    .Concat(ClanHeroAction.GetHeroes(true))
                    .Count(IsNoOldAgeDeath);

        internal static bool SetNoAging(Hero hero, bool enabled)
        {
            return Set(hero, NoAging, enabled);
        }

        internal static bool SetNoOldAgeDeath(Hero hero, bool enabled)
        {
            return Set(hero, NoOldAgeDeath, enabled);
        }

        private static bool Set(Hero hero, int flag, bool enabled)
        {
            if (!IsAvailable || !IsEligible(hero) ||
                !(GameStateManager.Current?.ActiveState is MapState))
                return false;

            if (flag == NoOldAgeDeath && enabled &&
                !PatchManager.IsPlayerIllnessAvailable)
                return false;

            int oldFlags = GetFlags(hero);
            int nextFlags = enabled ? oldFlags | flag : oldFlags & ~flag;

            if (nextFlags == oldFlags)
                return true;

            if (flag == NoAging)
                RefreshAge(hero);

            if (nextFlags == 0)
                Flags.Remove(hero.StringId);
            else
                Flags[hero.StringId] = nextFlags;

            if (flag == NoAging)
            {
                FrozenAges.Remove(hero);
                if (enabled)
                    RefreshAge(hero);
            }

            return Save();
        }

        internal static void RecaptureAge(Hero hero)
        {
            if (!IsNoAging(hero))
                return;

            FrozenAges.Remove(hero);
            RefreshAge(hero);
        }

        internal static void RefreshAge(Hero hero)
        {
            if (hero == null)
                return;

            if (!IsNoAging(hero) ||
                CampaignOptions.IsLifeDeathCycleDisabled)
            {
                FrozenAges.Remove(hero);
                return;
            }

            CampaignTime now = CampaignTime.Now;

            if (!FrozenAges.TryGetValue(hero, out CampaignTime age))
            {
                age = now - hero.BirthDay;
                FrozenAges[hero] = age;
            }

            CampaignTime birthday = now - age;

            if (hero.BirthDay != birthday)
                hero.SetBirthDay(birthday);
        }

        internal static void RefreshAll()
        {
            if (!IsAvailable || Clan.PlayerClan == null ||
                Hero.MainHero == null)
                return;

            if (Flags.Count == 0 && FrozenAges.Count == 0)
                return;

            var heroes = ClanHeroAction.GetHeroes(false)
                .Concat(ClanHeroAction.GetHeroes(true)).ToList();

            var ids = new HashSet<string>(
                heroes.Select(h => h.StringId), StringComparer.Ordinal);

            bool changed = false;

            foreach (string id in Flags.Keys.ToList())
            {
                if (!ids.Contains(id))
                {
                    Flags.Remove(id);
                    changed = true;
                }
            }

            foreach (Hero hero in FrozenAges.Keys.ToList())
            {
                if (!IsNoAging(hero))
                    FrozenAges.Remove(hero);
            }

            foreach (Hero hero in heroes)
                if (IsNoAging(hero))
                    RefreshAge(hero);

            if (changed)
                Save();
        }

        internal static bool ResetGroup(bool companions)
        {
            if (!IsAvailable ||
                !(GameStateManager.Current?.ActiveState is MapState))
                return false;

            foreach (Hero hero in ClanHeroAction.GetHeroes(companions))
            {
                RefreshAge(hero);
                Flags.Remove(hero.StringId);
                FrozenAges.Remove(hero);
            }

            return Save();
        }

        internal static bool ResetAll()
        {
            if (!IsAvailable)
                return true;

            RefreshAll();
            Flags.Clear();
            FrozenAges.Clear();

            return Save();
        }

        private static bool Save()
        {
            if (!IsAvailable)
                return false;

            string temporary = _path + ".tmp";

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));

                File.WriteAllLines(
                    temporary,
                    Flags.OrderBy(p => p.Key, StringComparer.Ordinal)
                        .Select(p => Convert.ToBase64String(
                            Encoding.UTF8.GetBytes(p.Key)) + "\t" + p.Value),
                    Encoding.UTF8);

                if (File.Exists(_path))
                    File.Replace(temporary, _path, null);
                else
                    File.Move(temporary, _path);

                return true;
            }
            catch (Exception ex)
            {
                CheatLogger.Error(
                    "Не удалось сохранить защиту членов клана.", ex);
                return false;
            }
            finally
            {
                try
                {
                    if (File.Exists(temporary))
                        File.Delete(temporary);
                }
                catch { }
            }
        }
    }
}