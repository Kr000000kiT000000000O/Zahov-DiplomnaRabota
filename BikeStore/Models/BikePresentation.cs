namespace BikeStore.Models;

public static class BikePresentation
{
    public static string Photo(this Bicycle b) => "/images/" + (b.Name switch
    {
        "City Move" => "city",
        "Trail 29" => "trail",
        "Road Speed" => "road",
        _ => b.Category?.Name switch
        {
            "Шосейни" => "road", "Планински" => "trail", "Градски" => "city", _ => "default"
        }
    }) + ".webp";

    public static string Story(this Bicycle b) => b.Description switch
    {
        "Примерен градски велосипед; не е реална оферта." =>
            "За ежедневните пътувания до училище, работа или парка. Избери го за кратки преходи по велоалеи, асфалт и тихи градски улици.",
        "Примерен планински велосипед; не е реална оферта." =>
            "За горски пътеки и каменисти изкачвания. Широките гуми с изразен грайфер помагат да запазиш сцепление върху чакъл и рохкава почва.",
        "Примерен шосеен велосипед; не е реална оферта." =>
            "За дълги тренировки по асфалт. Извитото кормило предлага няколко позиции за ръцете, а тесните гуми са подходящи за равни настилки.",
        _ => b.Description ?? b.Category.Name
    };
}
