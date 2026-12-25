using CommunityToolkit.Mvvm.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace WinUI.TableView.SampleApp;

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public partial class ExampleModel : ObservableObject
{
    [ObservableProperty]
    public partial int Id { get; set; }

    [ObservableProperty]
    [Display(ShortName = "First Name")]
    [NotifyPropertyChangedFor(nameof(FullName))]
    public partial string? FirstName { get; set; }

    [ObservableProperty]
    [Display(ShortName = "Last Name")]
    [NotifyPropertyChangedFor(nameof(FullName))]
    public partial string? LastName { get; set; }

    [Display(AutoGenerateField = false)]
    public string FullName => $"{FirstName} {LastName}".Trim();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EmailLink))]
    public partial string? Email { get; set; }

    [ObservableProperty]
    public partial string? Gender { get; set; }

    [ObservableProperty]
    public partial DateOnly Dob { get; set; }

    [ObservableProperty]
    [Display(ShortName = "Active At")]
    public partial TimeOnly ActiveAt { get; set; }

    [ObservableProperty]
    [Display(ShortName = "Is Active")]
    public partial bool IsActive { get; set; }

    [ObservableProperty]
    public partial string? Department { get; set; }

    [ObservableProperty]
    public partial string? Designation { get; set; }

    [ObservableProperty]
    public partial string? Address { get; set; }

    [Display(AutoGenerateField = false)]
    public Uri EmailLink => new($"mailto:{Email}");
}
