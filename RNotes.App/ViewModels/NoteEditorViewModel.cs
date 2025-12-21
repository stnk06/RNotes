using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RNotes.Core.Interfaces;
using RNotes.Core.Models;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Threading;
using RNotes.App.Helpers;

namespace RNotes.App.ViewModels
{
    public partial class NoteEditorViewModel : ObservableObject
    {
        private readonly IDatabaseService _dbService;
        private readonly Lazy<MainViewModel> _mainViewModel;
        private Note? _cleanNote;
        private readonly DispatcherTimer _autoSaveTimer;
        private readonly IAutoClassificationService _classificationService;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsDirty))]
        [NotifyPropertyChangedFor(nameof(CanSave))]
        [NotifyCanExecuteChangedFor(nameof(SaveNoteCommand))]
        private string? _title;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsDirty))]
        [NotifyPropertyChangedFor(nameof(CanSave))]
        [NotifyCanExecuteChangedFor(nameof(SaveNoteCommand))]
        private string? _content;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsDirty))]
        [NotifyPropertyChangedFor(nameof(CanSave))]
        [NotifyCanExecuteChangedFor(nameof(SaveNoteCommand))]
        private int? _categoryId;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsDirty))]
        [NotifyPropertyChangedFor(nameof(CanSave))]
        [NotifyCanExecuteChangedFor(nameof(SaveNoteCommand))]
        private string _tagsText = string.Empty;

        [ObservableProperty]
        private bool _isEditing;

        public NoteEditorViewModel(
            IDatabaseService dbService,
            Lazy<MainViewModel> mainViewModel,
            IAutoClassificationService classificationService)
        {
            _dbService = dbService;
            _mainViewModel = mainViewModel;
            _classificationService = classificationService;
            _isEditing = false;

            _autoSaveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30)
            };
            _autoSaveTimer.Tick += AutoSaveTimer_Tick;
        }

        public ObservableCollection<Category> Categories => _mainViewModel.Value.FlatCategories;

        public bool IsDirty
        {
            get
            {
                if (_cleanNote == null) return false;

                string cleanTags = string.Join(", ", _cleanNote.Tags.OrderBy(t => t));

                var currentTags = ParseTags(TagsText);
                string currentTagsString = string.Join(", ", currentTags.OrderBy(t => t));

                return _cleanNote.Title != Title ||
                       _cleanNote.Content != Content ||
                       _cleanNote.CategoryId != CategoryId ||
                       cleanTags != currentTagsString;
            }
        }

        public bool CanSave => IsDirty && IsEditing;

        public async Task LoadNote(Note note)
        {
            if (note == null)
            {
                ClearEditor();
                return;
            }

            List<string> tags;
            try
            {
                tags = await _dbService.GetTagsForNoteAsync(note.Id);
            }
            catch (Exception ex)
            {
                tags = new List<string>();
                System.Windows.MessageBox.Show($"Не удалось загрузить теги: {ex.Message}", "Ошибка");
            }

            _cleanNote = new Note
            {
                Id = note.Id,
                Title = note.Title,
                Content = note.Content,
                CategoryId = note.CategoryId,
                CreatedDate = note.CreatedDate,
                ModifiedDate = note.ModifiedDate,
                Tags = tags
            };

            Title = _cleanNote.Title;
            Content = _cleanNote.Content;
            CategoryId = _cleanNote.CategoryId;
            TagsText = string.Join(", ", _cleanNote.Tags);
            IsEditing = true;

            OnPropertyChanged(nameof(IsDirty));
            OnPropertyChanged(nameof(CanSave));

            _autoSaveTimer.Start();
        }

        public void ClearEditor()
        {
            _cleanNote = null;
            Title = string.Empty;
            Content = string.Empty;
            CategoryId = null;
            TagsText = string.Empty;
            IsEditing = false;
            OnPropertyChanged(nameof(IsDirty));
            OnPropertyChanged(nameof(CanSave));

            _autoSaveTimer.Stop();
        }

        [RelayCommand(CanExecute = nameof(CanSave))]
        private async Task SaveNoteAsync()
        {
            Note? noteToSave = _cleanNote;

            if (noteToSave == null || !CanSave)
            {
                return;
            }

            try
            {
                noteToSave.Title = Title ?? string.Empty;
                noteToSave.Content = Content ?? string.Empty;

                int? categoryIdToSave = CategoryId;
                if (categoryIdToSave < 1)
                {
                    categoryIdToSave = null;
                }
                noteToSave.CategoryId = categoryIdToSave;

                noteToSave.ModifiedDate = DateTime.Now;

                await _dbService.UpdateNoteAsync(noteToSave);

                var tagsToSave = ParseTags(TagsText);
                noteToSave.Tags = tagsToSave;

                try
                {
                    await _dbService.UpdateTagsForNoteAsync(noteToSave.Id, tagsToSave);
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Не удалось сохранить теги: {ex.Message}", "Ошибка");
                }

                _mainViewModel.Value.UpdateNoteInList(noteToSave);

                await LoadNote(noteToSave);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Не удалось сохранить заметку: {ex.Message}",
                                                "Критическая ошибка сохранения",
                                                System.Windows.MessageBoxButton.OK,
                                                System.Windows.MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void SuggestTags()
        {
            if (string.IsNullOrEmpty(Content))
            {
                return;
            }

            string plainText = RichTextBoxHelper.RtfToPlainText(Content);

            if (string.IsNullOrWhiteSpace(plainText))
            {
                return;
            }

            var suggestions = _classificationService.SuggestTags(plainText);

            if (!suggestions.Any())
            {
                return;
            }

            var currentTags = ParseTags(TagsText);

            var finalTags = currentTags
                .Union(suggestions, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            TagsText = string.Join(", ", finalTags);
        }

        private List<string> ParseTags(string tagsText)
        {
            return tagsText
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .ToList();
        }

        private void AutoSaveTimer_Tick(object? sender, EventArgs e)
        {
            if (IsEditing && IsDirty && CanSave)
            {
                _ = SaveNoteCommand.ExecuteAsync(null);
            }
        }
    }
}