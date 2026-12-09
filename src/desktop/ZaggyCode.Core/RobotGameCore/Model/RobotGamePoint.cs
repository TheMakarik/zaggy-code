namespace ZaggyCode.Core.RobotGameCore.Model;

//Я удалил Opacity потому что в hex цветах можно настраивать альфа канал.
[XmlRoot("point")]
public class RobotGamePoint : INotifyPropertyChanged
{
    [XmlAttribute("x")]
    public required int X { get; init; }

    [XmlAttribute("y")]
    public required int Y { get; init; }
    
    [XmlAttribute("require-draw")]
    [DefaultValue(false)]
    public bool RequireDraw { get; set => SetField(ref field, value); }

    [XmlAttribute("spawn")]
    [DefaultValue(false)]
    public bool IsSpawn { get; set => SetField(ref field, value); }

    [XmlAttribute("coin")]
    [DefaultValue(false)]
    public bool HasCoin { get; set => SetField(ref field, value); }

    [XmlAttribute("goal")]
    [DefaultValue(false)]
    public bool IsGoal { get; set => SetField(ref field, value); }

    #region Goal
    
    [XmlAttribute("color1-hex", Namespace = "goal")]
    [DefaultValue(null)]
    public string? CustomGoalFirstColorHex { get; set => SetField(ref field, value); }
    
    [XmlAttribute("color2-hex", Namespace = "goal")]
    [DefaultValue(null)]
    public string? CustomGoalSecondColorHex { get; set => SetField(ref field, value); }

    #endregion

    #region Core

    [XmlAttribute("point-background-hex", Namespace = "core")]
    [DefaultValue(null)]
    public string? CustomCoreBackgroundHex { get; set => SetField(ref field, value); }
    

    #endregion

    #region Require draw mark

    [XmlAttribute("size", Namespace = "want-draw")]
    [DefaultValue(null)]
    public double? RequireDrawMarkSize { get; set => SetField(ref field, value); }

    [XmlAttribute("thickness", Namespace = "want-draw")]
    [DefaultValue(null)]
    public double? RequireDrawMarkThickness { get; set => SetField(ref field, value); }
    
    [XmlAttribute("drew-background-hex", Namespace = "want-draw")]
    [DefaultValue(null)]
    public string? CustomCoreDrewPointHex { get; set => SetField(ref field, value); }
    
    #endregion

    #region Core border

    [XmlAttribute("border.hex", Namespace = "core")]
    [DefaultValue(null)]
    public string? CustomBorderHex { get; set => SetField(ref field, value); }
    
    [XmlAttribute("border.is_visible", Namespace = "core")]
    [DefaultValue(true)]
    public bool CustomBorderVisible { get; set => SetField(ref field, value); } = true;
    
    [XmlAttribute("border.radius-left-top", Namespace = "core")]
    [DefaultValue(null)]
    public int? CustomBorderRadiusLeftTop { get; set => SetField(ref field, value); }
    
    [XmlAttribute("border.radius-left-bottom", Namespace = "core")]
    [DefaultValue(null)]
    public int? CustomBorderRadiusLeftBottom { get; set => SetField(ref field, value); }
    
    [XmlAttribute("border.radius-right-top", Namespace = "core")]
    [DefaultValue(null)]
    public int? CustomBorderRadiusRightTop { get; set => SetField(ref field, value); }
    
    [XmlAttribute("border.radius-right-bottom", Namespace = "core")]
    [DefaultValue(null)]
    public int? CustomBorderRadiusRightBottom { get; set => SetField(ref field, value); }

    
    [XmlAttribute("border.margin-top", Namespace = "core")]
    [DefaultValue(null)]
    public int? CustomBorderMarginTop { get; set => SetField(ref field, value); }
    
    [XmlAttribute("border.margin-bottom", Namespace = "core")]
    [DefaultValue(null)]
    public int? CustomBorderMarginBottom { get; set => SetField(ref field, value); }
    
    [XmlAttribute("border.margin-right", Namespace = "core")]
    [DefaultValue(null)]
    public int? CustomBorderMarginRight { get; set => SetField(ref field, value); }
    
    [XmlAttribute("border.margin-left", Namespace = "core")]
    [DefaultValue(null)]
    public int? CustomBorderMarginLeft { get; set => SetField(ref field, value); }

    #endregion

    #region Wall

    [XmlAttribute("type", Namespace = "wall")]
    public RobotWallType WallType { get; set => SetField(ref field, value); }
    
    [XmlAttribute("hex", Namespace = "wall")]
    [DefaultValue(null)]
    public string? CustomWallOnPointHex { get; set => SetField(ref field, value); }
    
    [XmlAttribute("border-hex", Namespace = "wall")]
    [DefaultValue(null)]
    public string? CustomWallBorderOnPointHex { get; set => SetField(ref field, value); }
    
    #endregion
    
    

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    public static explicit operator System.Drawing.Point(RobotGamePoint robotGamePoint)
    {
        return new System.Drawing.Point(robotGamePoint.X, robotGamePoint.Y);
    }
}
