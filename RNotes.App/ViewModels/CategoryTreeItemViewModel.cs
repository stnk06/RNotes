using CommunityToolkit.Mvvm.ComponentModel;
using RNotes.Core.Models;
using System.Collections.ObjectModel;

namespace RNotes.App.ViewModels
{
    public partial class CategoryTreeItemViewModel : ObservableObject
    {
        public Category Model { get; }

        [ObservableProperty]
        private ObservableCollection<CategoryTreeItemViewModel> _children;

        public int Id => Model.Id;

        [ObservableProperty]
        private string _name;

        [ObservableProperty]
        private bool _isSelected;

        [ObservableProperty]
        private bool _isExpanded = true;

        public CategoryTreeItemViewModel(Category category)
        {
            Model = category;
            _children = new ObservableCollection<CategoryTreeItemViewModel>();
            _name = Model.Name;
        }

        public bool CanModify => Model.Id > 0;

        public bool CanAddSubcategory => Model.Id >= 0;
    }
}