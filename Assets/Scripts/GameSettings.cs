using System.Collections.Generic;

public static class GameSettings
{
    

    public static Difficulty SelectedDifficulty;
    public static int Rows = 2;
    public static int Cols = 2;
    public static List<string> Cards = new List<string>();
}


/*
static class: bu sınıfın tek bir kopyası vardır ve uygulama boyunca ortaktır

oyunun seçili zorluk seviyesini tutuyor, kaç satır ve kaç kolon olduğunu
tutuyor ve bunları  her yerden erişilebilir yapıyor
rows ve cols'un 2 olması default değer
*/