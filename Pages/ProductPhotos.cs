using HockeyMarket.Models;

namespace HockeyMarket.Pages;

/// <summary>Фотографии товаров из Wikimedia Commons. Для загрузки изображений требуется интернет.</summary>
public static class ProductPhotos
{
    private const string Commons = "https://commons.wikimedia.org/wiki/Special:FilePath/";
    private static string Photo(string file) => Commons + Uri.EscapeDataString(file) + "?width=1000";

    public static string For(Product product)
    {
        var name = (product.Name + " " + product.Category).ToLowerInvariant();
        if (name.Contains("коньк")) return Photo("Ice hockey skates on ice.jpg");
        if (name.Contains("шлем")) return Photo("Terry Sawchuk's helmet.jpg");
        if (name.Contains("клюш")) return Photo("Eishockeyschläger des KEC (Trainingszentrum).jpg");
        if (name.Contains("перчат")) return Photo("Evanston Hockey equipment (29761978095).jpg");
        if (name.Contains("нагрудник") || name.Contains("защит")) return Photo("Hockey equipment (5125694329).jpg");
        if (name.Contains("гетр") || name.Contains("свитер") || name.Contains("форма") || name.Contains("шорт")) return Photo("Chicago Blackhawks - Stanley cup champions 2010 (4759002706).jpg");
        return Photo("Hockey equipment rom.jpg");
    }

    public static Image Create(Product product, double height, double width = -1)
    {
        var image = new Image
        {
            Source = ImageSource.FromUri(new Uri(For(product))),
            HeightRequest = height,
            Aspect = Aspect.AspectFill,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };
        if (width > 0) image.WidthRequest = width;
        return image;
    }
}
