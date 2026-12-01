using MudBlazor;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>
/// Uygulama teması: işlem terminali düzeni. Nötr zemin, tek vurgu rengi (mavi), piyasa yeşili/kırmızısı yalnız fiyat yönü için,
/// gölge yerine ince çizgi, sistem yazı tipi ve hizalı rakamlar. Açık ve koyu palet aynı rolleri taşır.
/// </summary>
public static class BitsTema
{
    private static readonly string[] Yazi = ["Inter", "Segoe UI", "Roboto", "Helvetica Neue", "Arial", "sans-serif"];

    public static MudTheme Tema { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#1F5AE0", PrimaryContrastText = "#FFFFFF", Secondary = "#5D6573", Tertiary = "#1F5AE0",
            Info = "#1F5AE0", Success = "#089981", Error = "#E1353F", Warning = "#B26A00",
            Background = "#F4F5F7", BackgroundGray = "#EEF0F3", Surface = "#FFFFFF",
            AppbarBackground = "#FFFFFF", AppbarText = "#131722",
            DrawerBackground = "#FFFFFF", DrawerText = "#3A414D", DrawerIcon = "#5D6573",
            TextPrimary = "#131722", TextSecondary = "#5D6573", TextDisabled = "#9AA1AD",
            ActionDefault = "#5D6573", LinesDefault = "#E3E6EB", LinesInputs = "#C9CED6", Divider = "#E3E6EB", DividerLight = "#EEF0F3",
            TableLines = "#E9ECF0", TableStriped = "#F8F9FB", TableHover = "#F2F5FA",
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#4C7DFF", PrimaryContrastText = "#FFFFFF", Secondary = "#8B93A1", Tertiary = "#4C7DFF",
            Info = "#4C7DFF", Success = "#22AB94", Error = "#F7525F", Warning = "#E0A23B",
            Background = "#0E1014", BackgroundGray = "#13161B", Surface = "#161A20",
            AppbarBackground = "#161A20", AppbarText = "#D9DDE3",
            DrawerBackground = "#161A20", DrawerText = "#B7BEC9", DrawerIcon = "#8B93A1",
            TextPrimary = "#D9DDE3", TextSecondary = "#8B93A1", TextDisabled = "#5A616C",
            ActionDefault = "#8B93A1", LinesDefault = "#262B33", LinesInputs = "#353B45", Divider = "#262B33", DividerLight = "#1E232A",
            TableLines = "#232830", TableStriped = "#191D23", TableHover = "#1C222B",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = Yazi, FontSize = ".8125rem", LineHeight = "1.5", LetterSpacing = "normal" },
            H4 = new H4Typography { FontFamily = Yazi, FontSize = "1.375rem", FontWeight = "600", LineHeight = "1.3", LetterSpacing = "-.01em" },
            H5 = new H5Typography { FontFamily = Yazi, FontSize = "1.125rem", FontWeight = "600", LineHeight = "1.35", LetterSpacing = "-.005em" },
            H6 = new H6Typography { FontFamily = Yazi, FontSize = ".9375rem", FontWeight = "600", LineHeight = "1.4", LetterSpacing = "normal" },
            Subtitle1 = new Subtitle1Typography { FontFamily = Yazi, FontSize = ".875rem", FontWeight = "600", LineHeight = "1.4", LetterSpacing = "normal" },
            Subtitle2 = new Subtitle2Typography { FontFamily = Yazi, FontSize = ".8125rem", FontWeight = "600", LineHeight = "1.4", LetterSpacing = "normal" },
            Body1 = new Body1Typography { FontFamily = Yazi, FontSize = ".875rem", LineHeight = "1.5", LetterSpacing = "normal" },
            Body2 = new Body2Typography { FontFamily = Yazi, FontSize = ".8125rem", LineHeight = "1.5", LetterSpacing = "normal" },
            Caption = new CaptionTypography { FontFamily = Yazi, FontSize = ".75rem", LineHeight = "1.4", LetterSpacing = "normal" },
            Button = new ButtonTypography { FontFamily = Yazi, FontSize = ".8125rem", FontWeight = "500", LetterSpacing = "normal", TextTransform = "none" },
        },
        LayoutProperties = new LayoutProperties { DefaultBorderRadius = "6px", AppbarHeight = "52px", DrawerWidthLeft = "216px", DrawerMiniWidthLeft = "56px" },
    };
}
