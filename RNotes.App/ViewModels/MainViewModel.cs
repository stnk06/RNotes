using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RNotes.Core.Interfaces;
using RNotes.Core.Models;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Collections.Generic;
using System.Linq;
using System;
using RNotes.App.Views;
using Microsoft.Extensions.DependencyInjection;

namespace RNotes.App.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly IDatabaseService _dbService;
        private readonly NoteEditorViewModel _noteEditorViewModel;
        private bool _isLoadingNotes = false;

        public NoteEditorViewModel NoteEditor { get; }

        [ObservableProperty]
        private ObservableCollection<Note> _notes = new();

        [ObservableProperty]
        private ObservableCollection<CategoryTreeItemViewModel> _hierarchicalCategories = new();

        [ObservableProperty]
        private ObservableCollection<Category> _flatCategories = new();

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteNoteCommand))]
        private Note? _selectedNote;

        [ObservableProperty]
        private Category? _selectedCategory;

        [ObservableProperty]
        private string _searchText = string.Empty;

        public MainViewModel(
            IDatabaseService dbService,
            NoteEditorViewModel noteEditorViewModel)
        {
            _dbService = dbService;
            _noteEditorViewModel = noteEditorViewModel;
            NoteEditor = noteEditorViewModel;
        }

        [RelayCommand]
        private async Task LoadDataAsync()
        {
            await LoadCategoriesAsync();

            if (FlatCategories.Count > 0)
            {
                SelectedCategory = FlatCategories[0];
            }
        }

        private async Task LoadCategoriesAsync()
        {
            var expandedIds = new List<int>();
            SaveExpandedState(HierarchicalCategories, expandedIds);

            FlatCategories.Clear();
            HierarchicalCategories.Clear();

            var allNotesCategory = new Category { Id = -1, Name = "Все заметки" };
            var uncategorizedCategory = new Category { Id = 0, Name = "Без категории" };

            HierarchicalCategories.Add(new CategoryTreeItemViewModel(allNotesCategory));
            HierarchicalCategories.Add(new CategoryTreeItemViewModel(uncategorizedCategory));


            FlatCategories.Add(new Category { Id = -1, Name = "Все заметки" });
            FlatCategories.Add(new Category { Id = 0, Name = "Без категории" });

            var categoriesFromDb = await _dbService.GetCategoriesAsync();
            foreach (var cat in categoriesFromDb)
            {
                FlatCategories.Add(cat);
            }

            var treeVms = BuildCategoryTree(categoriesFromDb);
            foreach (var vm in treeVms)
            {
                HierarchicalCategories.Add(vm);
            }

            RestoreExpandedState(HierarchicalCategories, expandedIds);
        }

        private void SaveExpandedState(ObservableCollection<CategoryTreeItemViewModel> categories, List<int> expandedIds)
        {
            foreach (var vm in categories)
            {
                if (vm.IsExpanded && vm.Children.Any())
                {
                    expandedIds.Add(vm.Id);
                    SaveExpandedState(vm.Children, expandedIds);
                }
            }
        }

        private void RestoreExpandedState(ObservableCollection<CategoryTreeItemViewModel> categories, List<int> expandedIds)
        {
            foreach (var vm in categories)
            {
                if (expandedIds.Contains(vm.Id))
                {
                    vm.IsExpanded = true;
                    RestoreExpandedState(vm.Children, expandedIds);
                }
                else
                {
                    if (vm.Model.ParentId != null)
                    {
                        vm.IsExpanded = false;
                    }
                }
            }
        }

        private List<CategoryTreeItemViewModel> BuildCategoryTree(List<Category> allCategories, int? parentId = null)
        {
            var children = allCategories
                .Where(c => c.ParentId == parentId)
                .Select(c => new CategoryTreeItemViewModel(c))
                .ToList();

            foreach (var childVm in children)
            {
                var grandchildren = BuildCategoryTree(allCategories, childVm.Id);
                foreach (var gc in grandchildren)
                {
                    childVm.Children.Add(gc);
                }
            }
            return children;
        }

        [RelayCommand]
        private async Task LoadNotesAsync()
        {
            if (_isLoadingNotes) return;
            _isLoadingNotes = true;

            Notes.Clear();
            _noteEditorViewModel.ClearEditor();

            int? categoryId = SelectedCategory?.Id;
            if (categoryId == -1)
            {
                categoryId = null;
            }

            var notesFromDb = await _dbService.GetNotesAsync(categoryId, SearchText);
            foreach (var note in notesFromDb)
            {
                Notes.Add(note);
            }

            _isLoadingNotes = false;
        }

        [RelayCommand]
        private async Task AddNewNoteAsync()
        {
            int? categoryId = (SelectedCategory?.Id > 0) ? SelectedCategory.Id : null;

            var newNote = new Note
            {
                Title = "Новая заметка",
                Content = string.Empty,
                CategoryId = categoryId
            };

            try
            {
                var createdNote = await _dbService.CreateNoteAsync(newNote);

                int? currentFilterId = (SelectedCategory?.Id == -1) ? null : SelectedCategory?.Id;

                bool matchesFilter = false;

                if (currentFilterId == null)
                {
                    matchesFilter = true;
                }
                else if (currentFilterId == 0 && createdNote.CategoryId == null)
                {
                    matchesFilter = true;
                }
                else if (currentFilterId > 0 && createdNote.CategoryId == currentFilterId)
                {
                    matchesFilter = true;
                }

                if (matchesFilter)
                {
                    if (!string.IsNullOrEmpty(SearchText))
                    {
                        SearchText = string.Empty;
                        await LoadNotesAsync();
                    }
                    else
                    {
                        Notes.Insert(0, createdNote);
                    }
                }

                SelectedNote = createdNote;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось создать заметку: {ex.Message}", "Ошибка");
            }
        }

        [RelayCommand(CanExecute = nameof(CanDeleteNote))]
        private async Task DeleteNoteAsync()
        {
            if (SelectedNote == null) return;

            var result = MessageBox.Show($"Вы уверены, что хотите удалить '{SelectedNote.Title}'?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _dbService.DeleteNoteAsync(SelectedNote.Id);
                    Notes.Remove(SelectedNote);
                    _noteEditorViewModel.ClearEditor();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось удалить заметку: {ex.Message}", "Ошибка");
                }
            }
        }

        private bool CanDeleteNote()
        {
            return SelectedNote != null;
        }

        [RelayCommand]
        private async Task AddCategoryAsync(CategoryTreeItemViewModel? parentVm)
        {
            var dialog = new InputDialog("Новая категория", "Введите имя новой категории:");

            if (dialog.ShowDialog() == true)
            {
                int? parentId = (parentVm?.Id > 0) ? parentVm.Id : null;

                var newCategory = new Category
                {
                    Name = dialog.ResultText,
                    ParentId = parentId
                };

                try
                {
                    var createdCategory = await _dbService.CreateCategoryAsync(newCategory);

                    FlatCategories.Add(createdCategory);

                    var newVm = new CategoryTreeItemViewModel(createdCategory);

                    if (parentVm != null && parentVm.Id > 0)
                    {
                        parentVm.Children.Add(newVm);
                        parentVm.IsExpanded = true;
                    }
                    else
                    {
                        HierarchicalCategories.Add(newVm);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось создать категорию: {ex.Message}", "Ошибка");
                }
            }
        }

        [RelayCommand(CanExecute = nameof(CanModifyCategory))]
        private async Task RenameCategoryAsync(CategoryTreeItemViewModel? vmToRename)
        {
            if (vmToRename == null) return;

            var dialog = new InputDialog("Переименовать", "Введите новое имя:", vmToRename.Name);

            if (dialog.ShowDialog() == true)
            {
                vmToRename.Model.Name = dialog.ResultText;

                try
                {
                    await _dbService.UpdateCategoryAsync(vmToRename.Model);

                    vmToRename.Name = dialog.ResultText;

                    var catInFlatList = FlatCategories.FirstOrDefault(c => c.Id == vmToRename.Id);
                    if (catInFlatList != null)
                    {
                        catInFlatList.Name = dialog.ResultText;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось переименовать категорию: {ex.Message}", "Ошибка");
                }
            }
        }

        [RelayCommand(CanExecute = nameof(CanModifyCategory))]
        private async Task DeleteCategoryAsync(CategoryTreeItemViewModel? vmToDelete)
        {
            if (vmToDelete == null) return;

            var result = MessageBox.Show(
                $"Вы уверены, что хотите удалить категорию '{vmToDelete.Name}'?\n\n(Все дочерние категории и заметки в ней станут 'Без категории')",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _dbService.DeleteCategoryAsync(vmToDelete.Id);

                    await LoadCategoriesAsync();

                    if (SelectedCategory?.Id == vmToDelete.Id)
                    {
                        SelectedCategory = FlatCategories.FirstOrDefault(c => c.Id == -1);
                    }
                    else
                    {
                        await LoadNotesAsync();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось удалить категорию: {ex.Message}", "Ошибка");
                }
            }
        }

        private bool CanModifyCategory(CategoryTreeItemViewModel? vm)
        {
            return vm != null && vm.Id > 0;
        }

        async partial void OnSelectedNoteChanged(Note? oldValue, Note? newValue)
        {
            bool wasDirty = _noteEditorViewModel.IsDirty;

            if (wasDirty && oldValue != null && oldValue.Id != newValue?.Id)
            {
                var result = MessageBox.Show(
                    $"У вас есть несохраненные изменения в заметке '{oldValue.Title}'.\n\nХотите сохранить их?",
                    "Несохраненные изменения",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Cancel)
                {
                    SetProperty(ref _selectedNote, oldValue, nameof(SelectedNote));
                    return;
                }
                else if (result == MessageBoxResult.Yes)
                {
                    await _noteEditorViewModel.SaveNoteCommand.ExecuteAsync(null);
                }
            }

            if (newValue != null)
            {
                await _noteEditorViewModel.LoadNote(newValue);
            }
            else
            {
                _noteEditorViewModel.ClearEditor();
            }
        }

        private bool SetTreeViewSelection(ObservableCollection<CategoryTreeItemViewModel> categories, int? categoryId)
        {
            bool itemFound = false;
            foreach (var vm in categories)
            {
                bool shouldBeSelected = (categoryId.HasValue && vm.Id == categoryId.Value);

                if (vm.IsSelected != shouldBeSelected)
                {
                    vm.IsSelected = shouldBeSelected;
                }

                if (shouldBeSelected)
                {
                    itemFound = true;
                }

                if (SetTreeViewSelection(vm.Children, categoryId))
                {
                    itemFound = true;
                    vm.IsExpanded = true;
                }
            }
            return itemFound;
        }

        partial void OnSelectedCategoryChanged(Category? value)
        {
            SetTreeViewSelection(HierarchicalCategories, value?.Id);

            if (value != null)
            {
                _ = LoadNotesAsync();
            }
        }

        public void UpdateNoteInList(Note updatedNote)
        {
            var noteInList = Notes.FirstOrDefault(n => n.Id == updatedNote.Id);

            var newCategory = FlatCategories.FirstOrDefault(c => c.Id == (updatedNote.CategoryId ?? 0));

            if (SelectedCategory != null &&
                SelectedCategory.Id != -1 &&
                SelectedCategory.Id != newCategory?.Id)
            {
                SelectedCategory = newCategory;
            }
            else
            {
                if (noteInList != null)
                {
                    Notes.Remove(noteInList);
                }

                if (noteInList != null)
                {
                    var oldNote = Notes.FirstOrDefault(n => n.Id == updatedNote.Id);
                    if (oldNote != null)
                    {
                        Notes.Remove(oldNote);
                    }
                }
                Notes.Insert(0, updatedNote);
                SelectedNote = updatedNote;
            }
        }

        [RelayCommand]
        private void OpenSettings()
        {
            var settingsWindow = App.ServiceProvider.GetRequiredService<SettingsWindow>();
            settingsWindow.Owner = Application.Current.MainWindow;
            settingsWindow.ShowDialog();
        }
    }
}