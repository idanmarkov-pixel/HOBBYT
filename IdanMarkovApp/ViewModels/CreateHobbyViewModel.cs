using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IdanMarkovApp.Model;
using IdanMarkovApp.Service;
using IdanMarkovApp.Service.DBService;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace IdanMarkovApp.ViewModels
{
    public partial class CreateHobbyViewModel : ObservableObject, IQueryAttributable
    {
        private readonly IHobbyRepository _hobbyRepository;
        private readonly IPublicHobbyRepository _publicHobbyRepository;
        private readonly IAlertService _alertService;
        private readonly INotificationService _notificationService;

        private Hobby? _editingHobby;
        private bool _wasPublic;
        private bool _updatingEveryDay;

        [ObservableProperty] private string _hobbyName = string.Empty;
        [ObservableProperty] private string _description = string.Empty;
        [ObservableProperty] private string _goalDuration = "30";
        [ObservableProperty] private TimeSpan _newTime = new TimeSpan(9, 0, 0);
        [ObservableProperty] private ObservableCollection<string> _scheduleTimes = new();
        public bool HasScheduleTimes => ScheduleTimes.Count > 0;
        [ObservableProperty] private bool _isPublic;
        [ObservableProperty] private bool _isBusy;
        [ObservableProperty] private string _pageTitle = "New Hobby";
        [ObservableProperty] private bool _isDeleteVisible;
        [ObservableProperty] private bool _isTemplateMode;
        [ObservableProperty] private bool _errorMessageIsVisible;
        [ObservableProperty] private string _errorMessage = string.Empty;
        [ObservableProperty] private string _notifyMinutesBefore = string.Empty; // empty = use global default
        [ObservableProperty] private string? _category;

        public List<string> Categories { get; } = new()
        {
            "Sports", "Music", "Art", "Technology", "Learning", "Wellness", "Social", "Other"
        };

        [ObservableProperty] private bool _isEveryDay;
        [ObservableProperty] private bool _isSunday;
        [ObservableProperty] private bool _isMonday;
        [ObservableProperty] private bool _isTuesday;
        [ObservableProperty] private bool _isWednesday;
        [ObservableProperty] private bool _isThursday;
        [ObservableProperty] private bool _isFriday;
        [ObservableProperty] private bool _isSaturday;

        // Computed bindings for template mode restrictions
        public bool IsNameEditable => !IsTemplateMode;
        public bool IsPublicToggleVisible => !IsTemplateMode;

        public CreateHobbyViewModel(IHobbyRepository hobbyRepository, IPublicHobbyRepository publicHobbyRepository, IAlertService alertService, INotificationService notificationService)
        {
            _hobbyRepository = hobbyRepository;
            _publicHobbyRepository = publicHobbyRepository;
            _alertService = alertService;
            _notificationService = notificationService;
            _scheduleTimes.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasScheduleTimes));
        }

        partial void OnIsTemplateModeChanged(bool value)
        {
            OnPropertyChanged(nameof(IsNameEditable));
            OnPropertyChanged(nameof(IsPublicToggleVisible));
        }

        // "Every day" toggle — sets or clears all days
        partial void OnIsEveryDayChanged(bool value)
        {
            if (_updatingEveryDay) return;
            _updatingEveryDay = true;
            IsSunday = IsMonday = IsTuesday = IsWednesday = IsThursday = IsFriday = IsSaturday = value;
            _updatingEveryDay = false;
        }

        // When any individual day changes, sync the "Every day" checkbox
        partial void OnIsSundayChanged(bool value)    => SyncEveryDay();
        partial void OnIsMondayChanged(bool value)    => SyncEveryDay();
        partial void OnIsTuesdayChanged(bool value)   => SyncEveryDay();
        partial void OnIsWednesdayChanged(bool value) => SyncEveryDay();
        partial void OnIsThursdayChanged(bool value)  => SyncEveryDay();
        partial void OnIsFridayChanged(bool value)    => SyncEveryDay();
        partial void OnIsSaturdayChanged(bool value)  => SyncEveryDay();

        private void SyncEveryDay()
        {
            if (_updatingEveryDay) return; // don't re-enter while batch-setting all days
            _updatingEveryDay = true;
            IsEveryDay = IsSunday && IsMonday && IsTuesday && IsWednesday && IsThursday && IsFriday && IsSaturday;
            _updatingEveryDay = false;
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.ContainsKey("editHobby"))
            {
                _editingHobby = (Hobby)query["editHobby"];
                _wasPublic = _editingHobby.IsPublic;
                IsTemplateMode = false;
                PageTitle = "Edit Hobby";
                IsDeleteVisible = true;
                LoadForEdit(_editingHobby);
            }
            else if (query.ContainsKey("templateHobby"))
            {
                _editingHobby = null;
                IsTemplateMode = true;
                PageTitle = "Customize Hobby";
                IsDeleteVisible = false;
                LoadFromTemplate((Hobby)query["templateHobby"]);
            }
            else
            {
                _editingHobby = null;
                IsTemplateMode = false;
                PageTitle = "New Hobby";
                IsDeleteVisible = false;
                ResetForm();
            }
        }

        private void LoadForEdit(Hobby hobby)
        {
            HobbyName = hobby.Name;
            Description = hobby.Description ?? string.Empty;
            GoalDuration = hobby.GoalDurationMinutes.ToString();
            IsPublic = hobby.IsPublic;
            Category = hobby.Category;
            NotifyMinutesBefore = hobby.NotifyMinutesBefore >= 0 ? hobby.NotifyMinutesBefore.ToString() : string.Empty;
            LoadTimes(hobby.ScheduleTime);
            LoadDays(hobby.ScheduleDays);
        }

        private void LoadFromTemplate(Hobby template)
        {
            HobbyName = template.Name;
            Description = template.Description ?? string.Empty;
            GoalDuration = template.GoalDurationMinutes.ToString();
            IsPublic = false;
            Category = template.Category;
            LoadTimes(template.ScheduleTime);
            LoadDays(template.ScheduleDays);
        }

        private void LoadTimes(string? scheduleTimes)
        {
            ScheduleTimes.Clear();
            if (string.IsNullOrEmpty(scheduleTimes)) return;
            foreach (var t in scheduleTimes.Split(','))
                if (!string.IsNullOrWhiteSpace(t))
                    ScheduleTimes.Add(t.Trim());
        }

        private void LoadDays(string? scheduleDays)
        {
            IsSunday = IsMonday = IsTuesday = IsWednesday = IsThursday = IsFriday = IsSaturday = false;
            if (string.IsNullOrEmpty(scheduleDays)) return;
            var days = scheduleDays.Split(',');
            IsSunday    = days.Contains("Sun");
            IsMonday    = days.Contains("Mon");
            IsTuesday   = days.Contains("Tue");
            IsWednesday = days.Contains("Wed");
            IsThursday  = days.Contains("Thu");
            IsFriday    = days.Contains("Fri");
            IsSaturday  = days.Contains("Sat");
        }

        private void ResetForm()
        {
            HobbyName = string.Empty;
            Description = string.Empty;
            GoalDuration = "30";
            Category = null;
            NewTime = new TimeSpan(9, 0, 0);
            ScheduleTimes.Clear();
            IsPublic = false;
            IsEveryDay = false;
            IsSunday = IsMonday = IsTuesday = IsWednesday = IsThursday = IsFriday = IsSaturday = false;
            NotifyMinutesBefore = string.Empty;
            ErrorMessageIsVisible = false;
        }

        [RelayCommand]
        private void AddTime()
        {
            string formatted = NewTime.ToString(@"hh\:mm");
            if (!ScheduleTimes.Contains(formatted))
                ScheduleTimes.Add(formatted);
        }

        [RelayCommand]
        private void RemoveTime(string time)
        {
            ScheduleTimes.Remove(time);
        }

        [RelayCommand]
        private async Task Save()
        {
            ErrorMessageIsVisible = false;
            if (!Validate()) return;

            if (_editingHobby == null && !IsTemplateMode && !await PassesSimilarityCheckAsync())
                return;

            var currentUser = (App.Current as App)!.CurrentUser!;
            var days = BuildScheduleDays();
            var times = string.Join(",", ScheduleTimes);
            int minutes = int.Parse(GoalDuration);

            IsBusy = true;
            try
            {
                int notifyMin = int.TryParse(NotifyMinutesBefore, out int nm) && nm >= 0 ? nm : -1;

                if (_editingHobby != null)
                {
                    _editingHobby.Name = HobbyName.Trim();
                    _editingHobby.Description = Description.Trim();
                    _editingHobby.ScheduleDays = days;
                    _editingHobby.ScheduleTime = times;
                    _editingHobby.GoalDurationMinutes = minutes;
                    _editingHobby.IsPublic = IsPublic;
                    _editingHobby.Category = Category;
                    _editingHobby.NotifyMinutesBefore = notifyMin;
                    _editingHobby.CreatorName = $"{currentUser.FirstName} {currentUser.LastName}";
                    _editingHobby.CreatorId = currentUser.Id;

                    await _hobbyRepository.UpdateAsync(_editingHobby);
                    await SyncPublicHobbyOnEditAsync(_editingHobby);
                    try { await _notificationService.ScheduleForHobbyAsync(_editingHobby); } catch { }
                }
                else
                {
                    var hobby = new Hobby
                    {
                        UserId = currentUser.Id,
                        Name = HobbyName.Trim(),
                        Description = Description.Trim(),
                        ScheduleDays = days,
                        ScheduleTime = times,
                        GoalDurationMinutes = minutes,
                        NotifyMinutesBefore = notifyMin,
                        Category = Category,
                        CreatedDate = DateTime.Now.ToString("yyyy-MM-dd"),
                        IsActive = true,
                        IsPublic = IsPublic,
                        CreatorName = $"{currentUser.FirstName} {currentUser.LastName}",
                        CreatorId = currentUser.Id
                    };

                    await _hobbyRepository.CreateAsync(hobby);
                    if (IsPublic)
                        await _publicHobbyRepository.CreateAsync(hobby);
                    try { await _notificationService.ScheduleForHobbyAsync(hobby); } catch { }
                }

                IsBusy = false;
                // Editing: go back; new/template: return to main page
                await Shell.Current.GoToAsync(_editingHobby != null ? ".." : "//MainPage");
            }
            catch (Exception ex)
            {
                IsBusy = false;
                await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
            }
        }

        private async Task SyncPublicHobbyOnEditAsync(Hobby hobby)
        {
            if (_wasPublic && IsPublic)        await _publicHobbyRepository.UpdateAsync(hobby);
            else if (_wasPublic && !IsPublic)  await _publicHobbyRepository.DeleteAsync(hobby.Id);
            else if (!_wasPublic && IsPublic)  await _publicHobbyRepository.CreateAsync(hobby);
        }

        // Returns true = proceed with save, false = cancel or pre-fill from template
        private async Task<bool> PassesSimilarityCheckAsync()
        {
            var publicHobbies = await _publicHobbyRepository.GetAllAsync();
            var nameLower = HobbyName.Trim().ToLower();
            var descLower = Description.Trim().ToLower();

            var similar = publicHobbies.FirstOrDefault(h =>
            {
                bool nameSimilar = h.Name.ToLower().Contains(nameLower) || nameLower.Contains(h.Name.ToLower());
                bool descSimilar = !string.IsNullOrEmpty(descLower) &&
                                   !string.IsNullOrEmpty(h.Description) &&
                                   (h.Description.ToLower().Contains(descLower) || descLower.Contains(h.Description.ToLower()));
                return nameSimilar || descSimilar;
            });

            if (similar == null) return true;

            string creator = similar.CreatorName ?? "someone";
            string answer = await Shell.Current.DisplayActionSheet(
                "A similar hobby already exists",
                "Cancel",
                null,
                $"Use \"{similar.Name}\" by {creator} as template",
                "Create my own anyway");

            if (answer == null || answer == "Cancel") return false;

            if (answer.StartsWith("Use"))
            {
                LoadFromTemplate(similar);
                return false; // let user review pre-filled form, then save again
            }

            return true;
        }

        [RelayCommand]
        private async Task Delete()
        {
            if (_editingHobby == null) return;

            string? action = await Shell.Current.DisplayActionSheet(
                $"\"{_editingHobby.Name}\"",
                "Cancel",
                null,
                "Archive  (hide from list, keep history)",
                "Delete permanently");

            if (action == null || action == "Cancel") return;

            IsBusy = true;
            try
            {
                if (action.StartsWith("Archive"))
                {
                    // Soft-delete: mark inactive, remove from public, cancel notifications
                    _editingHobby.IsActive = false;
                    _editingHobby.IsPublic = false;
                    await _hobbyRepository.UpdateAsync(_editingHobby);
                    if (_wasPublic) await _publicHobbyRepository.DeleteAsync(_editingHobby.Id);
                    await _notificationService.CancelForHobbyAsync(_editingHobby);
                }
                else
                {
                    // Hard-delete
                    await _hobbyRepository.DeleteAsync(_editingHobby.UserId, _editingHobby.Id);
                    if (_editingHobby.IsPublic)
                        await _publicHobbyRepository.DeleteAsync(_editingHobby.Id);
                    await _notificationService.CancelForHobbyAsync(_editingHobby);
                }

                IsBusy = false;
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex)
            {
                IsBusy = false;
                await _alertService.ShowAlertAsync("HOBBYT", ex.Message, "OK");
            }
        }

        private string BuildScheduleDays()
        {
            var days = new List<string>();
            if (IsSunday)    days.Add("Sun");
            if (IsMonday)    days.Add("Mon");
            if (IsTuesday)   days.Add("Tue");
            if (IsWednesday) days.Add("Wed");
            if (IsThursday)  days.Add("Thu");
            if (IsFriday)    days.Add("Fri");
            if (IsSaturday)  days.Add("Sat");
            return string.Join(",", days);
        }

        private bool Validate()
        {
            if (string.IsNullOrWhiteSpace(HobbyName) || HobbyName.Trim().Length < 2)
            {
                ErrorMessage = "Hobby name must be at least 2 characters.";
                ErrorMessageIsVisible = true;
                return false;
            }
            if (!int.TryParse(GoalDuration, out int minutes) || minutes <= 0)
            {
                ErrorMessage = "Goal duration must be a positive number of minutes.";
                ErrorMessageIsVisible = true;
                return false;
            }
            return true;
        }
    }
}
