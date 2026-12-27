namespace Matrah.Application.Documents;

internal static class TurkishAmount
{
    private static readonly string[] Ones = ["", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz"];
    private static readonly string[] Tens = ["", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan"];
    private static readonly string[] Units = ["", "bin", "milyon", "milyar", "trilyon", "katrilyon"];

    internal static string Spell(decimal total)
    {
        var integer = (long)decimal.Truncate(total);
        var cents = (int)((total - integer) * 100m);
        var groups = new List<string>();
        for (var unit = 0; integer > 0; unit++, integer /= 1000)
        {
            var part = (int)(integer % 1000);
            if (part == 0)
                continue;
            groups.Add(unit == 1 && part == 1 ? "bin" : (UnderThousand(part) + " " + Units[unit]).Trim());
        }
        groups.Reverse();
        var lira = groups.Count == 0 ? "sıfır" : string.Join(' ', groups);
        return cents == 0 ? $"Yalnız {lira} Türk lirası" : $"Yalnız {lira} Türk lirası {UnderThousand(cents)} kuruş";
    }

    private static string UnderThousand(int value)
    {
        var hundreds = value / 100;
        var words = new List<string>();
        if (hundreds > 1) words.Add(Ones[hundreds]);
        if (hundreds > 0) words.Add("yüz");
        if (value / 10 % 10 > 0) words.Add(Tens[value / 10 % 10]);
        if (value % 10 > 0) words.Add(Ones[value % 10]);
        return string.Join(' ', words);
    }
}
