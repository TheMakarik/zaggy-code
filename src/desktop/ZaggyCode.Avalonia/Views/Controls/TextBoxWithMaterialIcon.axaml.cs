using Material.Icons;

namespace ZaggyCode.Avalonia.Views.Controls;

public partial class TextBoxWithMaterialIcon : UserControl
{
    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<TextBoxWithMaterialIcon, string>(nameof(Text), string.Empty);

    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<TextBoxWithMaterialIcon, string?>(nameof(PlaceholderText));

    public static readonly StyledProperty<MaterialIconKind> IconKindProperty =
        AvaloniaProperty.Register<TextBoxWithMaterialIcon, MaterialIconKind>(nameof(IconKind));

    public static readonly StyledProperty<IBrush?> TextBoxBackgroundProperty =
        AvaloniaProperty.Register<TextBoxWithMaterialIcon, IBrush?>(nameof(TextBoxBackground));

    public static readonly StyledProperty<string?> SuffixProperty =
        AvaloniaProperty.Register<TextBoxWithMaterialIcon, string?>(nameof(Suffix));

    public static readonly DirectProperty<TextBoxWithMaterialIcon, bool> HasSuffixProperty =
        AvaloniaProperty.RegisterDirect<TextBoxWithMaterialIcon, bool>(nameof(HasSuffix), control => control.HasSuffix);

    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public MaterialIconKind IconKind
    {
        get => GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    public IBrush? TextBoxBackground
    {
        get => GetValue(TextBoxBackgroundProperty);
        set => SetValue(TextBoxBackgroundProperty, value);
    }

    public string? Suffix
    {
        get => GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    public bool HasSuffix { get; private set; }

    public TextBoxWithMaterialIcon()
    {
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SuffixProperty)
        {
            var hadSuffix = HasSuffix;
            HasSuffix = !string.IsNullOrEmpty(Suffix);

            if (hadSuffix != HasSuffix)
                RaisePropertyChanged(HasSuffixProperty, hadSuffix, HasSuffix);
        }
    }
}
