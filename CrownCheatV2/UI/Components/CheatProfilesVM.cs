using System;
using System.Linq;
using System.Collections.Generic;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class CheatProfilesVM : ItemVM
    {
        private Dictionary<
            string,
            Dictionary<string, string>> _profiles;

        private readonly SettingsManagerVM _settingsManager;

        private readonly Action _refreshCounts;

        private int _selectedProfileIndex = -1;

        private string _profileName = string.Empty;
        private string _profileStatusText;
        private string _confirmationText;

        private bool _storageAvailable;
        private bool _refreshing;

        private Action _pendingOperation;

        // ==========================================
        // КОНСТРУКТОР
        // ==========================================

        public CheatProfilesVM(
            SettingsManagerVM settingsManager)
        {
            _settingsManager = settingsManager;

            _refreshCounts =
                settingsManager.RefreshCounts;

            _settingsManager.ActiveConfigurationChanged +=
                OnActiveConfigurationChanged;

            ProfileOptions =
                new MBBindingList<DropdownOptionVM>();

            _profiles =
                new Dictionary<
                    string,
                    Dictionary<string, string>>(
                        CheatProfileStorage.NameComparer);

            try
            {
                _profiles =
                    CheatProfileStorage.LoadAll();

                _storageAvailable = true;

                RefreshProfiles(null);
            }
            catch (Exception ex)
            {
                _storageAvailable = false;

                CheatLogger.Error(
                    "Ошибка загрузки конфигураций.",
                    ex);

                SetStatus(
                    "Не удалось прочитать конфигурации. " +
                    "Исходный файл не изменён.");
            }
        }

        // ==========================================
        // ТИП ЭЛЕМЕНТА
        // ==========================================

        [DataSourceProperty]
        public override bool IsProfileManager => true;

        // ==========================================
        // ТЕКУЩАЯ КОНФИГУРАЦИЯ
        // ==========================================

        [DataSourceProperty]
        public string ActiveConfigurationText =>
            _settingsManager.ActiveConfigurationText;

        private void OnActiveConfigurationChanged()
        {
            OnPropertyChanged(
                nameof(ActiveConfigurationText));
        }

        // ==========================================
        // ВЫПАДАЮЩИЙ СПИСОК
        // ==========================================

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM>
            ProfileOptions
        {
            get;
        }

        [DataSourceProperty]
        public bool HasProfiles =>
            ProfileOptions.Count > 0;

        [DataSourceProperty]
        public float ProfileDropdownHeight =>
            Math.Max(
                1,
                Math.Min(
                    ProfileOptions.Count,
                    3)) * 32f;

        [DataSourceProperty]
        public int SelectedProfileIndex
        {
            get => _selectedProfileIndex;

            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= ProfileOptions.Count ||
                    value == _selectedProfileIndex)
                {
                    return;
                }

                _selectedProfileIndex = value;

                ProfileName =
                    ProfileOptions[value].Name;

                OnPropertyChanged(
                    nameof(SelectedProfileIndex));

                OnPropertyChanged(
                    nameof(SelectedProfileName));
            }
        }

        [DataSourceProperty]
        public string SelectedProfileName =>
            HasSelectedProfile()
                ? ProfileOptions[
                    _selectedProfileIndex].Name
                : "Нет конфигураций";

        // ==========================================
        // НАЗВАНИЕ КОНФИГУРАЦИИ
        // ==========================================

        [DataSourceProperty]
        public string ProfileName
        {
            get => _profileName;

            set
            {
                value = value ?? string.Empty;

                if (_profileName == value)
                    return;

                _profileName = value;

                OnPropertyChanged(
                    nameof(ProfileName));
            }
        }

        // ==========================================
        // СОСТОЯНИЕ ИНТЕРФЕЙСА
        // ==========================================

        [DataSourceProperty]
        public bool IsProfileConfirming =>
            _pendingOperation != null;

        [DataSourceProperty]
        public bool ShowProfileControls =>
            _storageAvailable &&
            !IsProfileConfirming;

        [DataSourceProperty]
        public string ConfirmationText =>
            _confirmationText;

        [DataSourceProperty]
        public string ProfileStatusText =>
            _profileStatusText;

        [DataSourceProperty]
        public bool HasProfileStatus =>
            !string.IsNullOrEmpty(
                _profileStatusText);

        // ==========================================
        // ПРОВЕРКА ВЫБРАННОЙ КОНФИГУРАЦИИ
        // ==========================================

        private bool HasSelectedProfile()
        {
            return _selectedProfileIndex >= 0 &&
                   _selectedProfileIndex <
                       ProfileOptions.Count;
        }

        private string GetSelectedProfile()
        {
            if (!HasSelectedProfile())
            {
                throw new InvalidOperationException(
                    "Выберите конфигурацию.");
            }

            return ProfileOptions[
                _selectedProfileIndex].Name;
        }

        // ==========================================
        // ОБНОВЛЕНИЕ СПИСКА
        // ==========================================

        private void RefreshProfiles(
            string preferredName)
        {
            _refreshing = true;

            try
            {
                _selectedProfileIndex = -1;

                ProfileOptions.Clear();

                foreach (string name in _profiles.Keys.OrderBy(
                    value => value,
                    CheatProfileStorage.NameComparer))
                {
                    ProfileOptions.Add(
                        new DropdownOptionVM(name));
                }

                if (ProfileOptions.Count > 0)
                {
                    _selectedProfileIndex = 0;

                    if (!string.IsNullOrEmpty(preferredName))
                    {
                        for (int i = 0;
                             i < ProfileOptions.Count;
                             i++)
                        {
                            if (CheatProfileStorage.NameComparer.Equals(
                                    ProfileOptions[i].Name,
                                    preferredName))
                            {
                                _selectedProfileIndex = i;

                                break;
                            }
                        }
                    }

                    ProfileName =
                        ProfileOptions[
                            _selectedProfileIndex].Name;
                }
                else
                {
                    ProfileName = string.Empty;
                }
            }
            finally
            {
                _refreshing = false;
            }

            OnPropertyChanged(
                nameof(HasProfiles));

            OnPropertyChanged(
                nameof(SelectedProfileIndex));

            OnPropertyChanged(
                nameof(SelectedProfileName));

            OnPropertyChanged(
                nameof(ProfileDropdownHeight));
        }

        // ==========================================
        // КОПИЯ СПИСКА КОНФИГУРАЦИЙ
        // ==========================================

        private Dictionary<
            string,
            Dictionary<string, string>> CopyProfiles()
        {
            return new Dictionary<
                string,
                Dictionary<string, string>>(
                    _profiles,
                    CheatProfileStorage.NameComparer);
        }

        // ==========================================
        // СОХРАНЕНИЕ И ОБНОВЛЕНИЕ
        // ==========================================

        private void CommitProfiles(
            Dictionary<
                string,
                Dictionary<string, string>> nextProfiles,
            string preferredName)
        {
            // Сначала сохраняем новый файл.
            // Только после успешной записи
            // обновляем интерфейс.

            CheatProfileStorage.SaveAll(
                nextProfiles);

            _profiles = nextProfiles;

            RefreshProfiles(preferredName);

            // Обновляем счётчики и название
            // действующей конфигурации.

            _refreshCounts?.Invoke();
        }

        // ==========================================
        // СООБЩЕНИЕ
        // ==========================================

        private void SetStatus(string text)
        {
            _profileStatusText = text;

            OnPropertyChanged(
                nameof(ProfileStatusText));

            OnPropertyChanged(
                nameof(HasProfileStatus));
        }

        // ==========================================
        // ПОДТВЕРЖДЕНИЕ ОПЕРАЦИИ
        // ==========================================

        private void SetConfirmation(
            string text,
            Action operation)
        {
            _confirmationText = text;
            _pendingOperation = operation;

            OnPropertyChanged(
                nameof(ConfirmationText));

            OnPropertyChanged(
                nameof(IsProfileConfirming));

            OnPropertyChanged(
                nameof(ShowProfileControls));
        }

        public void ExecuteCancelProfileOperation()
        {
            SetConfirmation(
                null,
                null);
        }

        public void ExecuteConfirmProfileOperation()
        {
            Action operation =
                _pendingOperation;

            if (operation == null)
                return;

            SetConfirmation(
                null,
                null);

            RunOperation(operation);
        }

        // ==========================================
        // БЕЗОПАСНОЕ ВЫПОЛНЕНИЕ
        // ==========================================

        private void RunOperation(Action operation)
        {
            if (!_storageAvailable)
                return;

            try
            {
                operation();
            }
            catch (ArgumentException ex)
            {
                SetStatus(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                SetStatus(ex.Message);
            }
            catch (Exception ex)
            {
                CheatLogger.Error(
                    "Ошибка операции с конфигурацией.",
                    ex);

                SetStatus(
                    "Не удалось выполнить операцию. " +
                    "Проверьте журнал мода.");
            }
        }

        // ==========================================
        // СОХРАНЕНИЕ КОНФИГУРАЦИИ
        // ==========================================

        public void ExecuteSaveProfile()
        {
            if (IsProfileConfirming)
                return;

            RunOperation(() =>
            {
                string name =
                    CheatProfileStorage.NormalizeName(
                        ProfileName);

                var snapshot =
                    CheatSettings.GetSnapshot();

                string existingName =
                    _profiles.Keys.FirstOrDefault(
                        value =>
                            CheatProfileStorage.NameComparer.Equals(
                                value,
                                name));

                if (existingName != null)
                {
                    SetStatus(null);

                    SetConfirmation(
                        "Перезаписать конфигурацию «" +
                        existingName + "»?",
                        () => SaveProfile(
                            existingName,
                            snapshot));

                    return;
                }

                SaveProfile(
                    name,
                    snapshot);
            });
        }

        private void SaveProfile(
            string name,
            Dictionary<string, string> configuration)
        {
            var nextProfiles =
                CopyProfiles();

            nextProfiles[name] =
                configuration;

            CommitProfiles(
                nextProfiles,
                name);

            SetStatus(
                "Конфигурация «" +
                name +
                "» сохранена.");
        }

        // ==========================================
        // ЗАГРУЗКА КОНФИГУРАЦИИ
        // ==========================================

        public void ExecuteLoadProfile()
        {
            if (IsProfileConfirming)
                return;

            RunOperation(() =>
            {
                string name =
                    GetSelectedProfile();

                SetStatus(null);

                SetConfirmation(
                    "Загрузить конфигурацию «" +
                    name +
                    "»? Текущие настройки будут заменены.",
                    () =>
                    {
                        bool saved;

                        try
                        {
                            saved =
                                CheatSettings.ApplyConfiguration(
                                    _profiles[name]);
                        }
                        finally
                        {
                            _refreshCounts?.Invoke();
                        }

                        SetStatus(
                            saved
                                ? "Конфигурация «" +
                                  name + "» загружена."
                                : "Конфигурация применена, " +
                                  "но файл настроек пока не сохранён.");
                    });
            });
        }

        // ==========================================
        // ПЕРЕИМЕНОВАНИЕ КОНФИГУРАЦИИ
        // ==========================================

        public void ExecuteRenameProfile()
        {
            if (IsProfileConfirming)
                return;

            RunOperation(() =>
            {
                string oldName =
                    GetSelectedProfile();

                string newName =
                    CheatProfileStorage.NormalizeName(
                        ProfileName);

                if (oldName == newName)
                {
                    SetStatus(
                        "Введите новое название.");

                    return;
                }

                if (_profiles.ContainsKey(newName) &&
                    !CheatProfileStorage.NameComparer.Equals(
                        oldName,
                        newName))
                {
                    SetStatus(
                        "Конфигурация с таким названием " +
                        "уже существует.");

                    return;
                }

                var nextProfiles =
                    CopyProfiles();

                var configuration =
                    nextProfiles[oldName];

                nextProfiles.Remove(oldName);

                nextProfiles.Add(
                    newName,
                    configuration);

                CommitProfiles(
                    nextProfiles,
                    newName);

                SetStatus(
                    "Конфигурация переименована: " +
                    newName);
            });
        }

        // ==========================================
        // УДАЛЕНИЕ КОНФИГУРАЦИИ
        // ==========================================

        public void ExecuteDeleteProfile()
        {
            if (IsProfileConfirming)
                return;

            RunOperation(() =>
            {
                string name =
                    GetSelectedProfile();

                SetStatus(null);

                SetConfirmation(
                    "Удалить конфигурацию «" +
                    name + "»?",
                    () =>
                    {
                        var nextProfiles =
                            CopyProfiles();

                        nextProfiles.Remove(name);

                        CommitProfiles(
                            nextProfiles,
                            null);

                        SetStatus(
                            "Конфигурация «" +
                            name +
                            "» удалена.");
                    });
            });
        }
    }
}