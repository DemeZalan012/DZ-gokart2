using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

class Program
{
    const string AuthorMonogram = "DZ";
    static readonly DateTime ProjectStart = DateTime.Today;
    const string ProjectName = "Gokart időpontfoglaló";

    const string TrackName = "Nitro-Gokart";
    const string TrackAddress = "7586 Sárvár, Nagyjánosi út 46.";
    const string TrackPhone = "+36-30-426-1265";
    const string TrackDomain = "Nitro-gokart.hu";

    const int OpenHour = 8;
    const int CloseHour = 19;
    const int MinBookingHours = 1;
    const int MaxBookingHours = 2;

    static string[] lastNames = new string[0];
    static string[] firstNames = new string[0];

    static readonly Dictionary<DateTime, string[]> Calendar = new Dictionary<DateTime, string[]>();
    static readonly Dictionary<string, Racer> Racers = new Dictionary<string, Racer>();

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Header();

        try
        {
            lastNames = ReadList("vezeteknevek.txt");
            firstNames = ReadList("keresztnevek.txt");
        }
        catch (Exception ex)
        {
            Error("Nem sikerült beolvasni a névlistákat: " + ex.Message);
            return;
        }

        GenerateRacers();
        InitCalendar();
        SeedSampleBookings();
        MenuLoop();
    }

    static void Header()
    {
        Console.WriteLine("[" + AuthorMonogram + "] " + ProjectName);
        Console.WriteLine("Kezdeti dátum: " + ProjectStart.ToString("yyyy.MM.dd"));
        Console.WriteLine(new string('-', 60));
        Console.WriteLine(TrackName + "\n" + TrackAddress + "\n" + TrackPhone + "\n" + TrackDomain);
        Console.WriteLine(new string('-', 60));
    }

    static string[] ReadList(string path)
    {
        string raw = File.ReadAllText(path, Encoding.UTF8);
        raw = raw.Replace("\r", "\n");
        raw = Regex.Replace(raw, @"['“”\""]", "");
        var tokens = Regex.Split(raw, @"[,\n]+", RegexOptions.Multiline)
                          .Select(t => t.Trim())
                          .Where(t => !string.IsNullOrWhiteSpace(t))
                          .Distinct()
                          .ToArray();
        if (tokens.Length == 0) throw new Exception("Üres vagy hibás lista: " + path);
        return tokens;
    }

    class Racer
    {
        public string LastName;
        public string FirstName;
        public DateTime BirthDate;

        public Racer(string ln, string fn, DateTime bd)
        {
            LastName = ln; FirstName = fn; BirthDate = bd;
        }

        public string DisplayName { get { return LastName + " " + FirstName; } }
        public string Id
        {
            get
            {
                return "GO-" + StripAccents(LastName) + StripAccents(FirstName) + "-" + BirthDate.ToString("yyyyMMdd");
            }
        }
        public string Email
        {
            get
            {
                return (StripAccents(LastName).ToLower() + "." + StripAccents(FirstName).ToLower() + "@gmail.com");
            }
        }
        public int Age
        {
            get
            {
                return AgeOn(DateTime.Today);
            }
        }

        public int AgeOn(DateTime today)
        {
            int age = today.Year - BirthDate.Year;
            if (today.Date < BirthDate.AddYears(age).Date) age--;
            return age;
        }
    }

    static void GenerateRacers()
    {
        var rnd = new Random();
        int count = rnd.Next(1, 151);

        DateTime today = DateTime.Today;
        DateTime maxBirth = today.AddYears(-18);
        DateTime minBirth = today.AddYears(-60);

        int created = 0;
        while (created < count)
        {
            string ln = lastNames[rnd.Next(lastNames.Length)];
            string fn = firstNames[rnd.Next(firstNames.Length)];

            int range = (int)(maxBirth - minBirth).TotalDays + 1;
            DateTime bd = minBirth.AddDays(rnd.Next(range));

            var racer = new Racer(ln, fn, bd);

            if (racer.Age < 18) continue;

            if (!Racers.ContainsKey(racer.Id))
            {
                Racers.Add(racer.Id, racer);
                created++;
            }
        }

        Success("Generált versenyzők: " + Racers.Count + " fő.");
    }

    static void InitCalendar()
    {
        DateTime d = DateTime.Today;
        DateTime end = new DateTime(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month));
        for (var day = d; day <= end; day = day.AddDays(1))
        {
            Calendar[day.Date] = new string[CloseHour - OpenHour];
        }
    }

    static void SeedSampleBookings()
    {
        

        TryBook("Nagy", "Julianna", new DateTime(2004, 7, 11),
                new DateTime(DateTime.Today.Year, 9, 29), 8, 1);
    }

    static void TryBook(string lnPlain, string fnPlain, DateTime birth, DateTime day, int startHour, int hours)
    {
        string id = "GO-" + lnPlain + fnPlain + "-" + birth.ToString("yyyyMMdd");
        if (!Racers.ContainsKey(id)) return;
        Book(id, day.Date, startHour, hours, true);
    }

    static void MenuLoop()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("MENÜ:");
            Console.WriteLine("1) Pálya szabályai");
            Console.WriteLine("2) Versenyzők listája (röviden)");
            Console.WriteLine("3) Időpontok megjelenítése (rács)");
            Console.WriteLine("4) Foglalás rögzítése");
            Console.WriteLine("0) Kilépés");
            Console.Write("Választás: ");
            string ch = Console.ReadLine();

            switch (ch)
            {
                case "1": ShowRules(); break;
                case "2": ListRacersBrief(); break;
                case "3": ShowGrid(); break;
                case "4": MakeBookingInteractive(); break;
                case "0": return;
                default: Console.WriteLine("Ismeretlen választás."); break;
            }
        }
    }

    static void ShowRules()
    {
        Console.WriteLine();
        Console.WriteLine("PÁLYA SZABÁLYAI:");
        Console.WriteLine("- Nyitvatartás: " + OpenHour + ":00 – " + CloseHour + ":00");
        Console.WriteLine("- Minimum foglalás: " + MinBookingHours + " óra");
        Console.WriteLine("- Maximum foglalás: " + MaxBookingHours + " óra (összefüggő sávokban)");
        Console.WriteLine("- Egy időben egy csoport lehet a pályán.");
        Console.WriteLine("- Csak 18 éven felüliek vehetnek részt.");
    }

    static void ListRacersBrief(int max = 20)
    {
        Console.WriteLine();
        Console.WriteLine("Összes versenyző: " + Racers.Count + ". Mutatok legfeljebb " + max + " főt:");
        int shown = 0;
        foreach (var r in Racers.Values)
        {
            Console.WriteLine(" - " + r.DisplayName + " | szül.: " + r.BirthDate.ToString("yyyy.MM.dd")
                              + " | " + r.Age + " év | id: " + r.Id + " | " + r.Email);
            shown++;
            if (shown >= max) break;
        }
        if (Racers.Count > max) Console.WriteLine("...");
    }

    static void ShowGrid()
    {
        Console.WriteLine();
        Console.Write("Dátum     ");
        for (int h = OpenHour; h < CloseHour; h++) Console.Write(h + "-" + (h + 1).ToString().PadRight(3));
        Console.WriteLine();

        foreach (var kv in Calendar.OrderBy(k => k.Key))
        {
            var day = kv.Key;
            var slots = kv.Value;
            Console.Write(day.ToString("yyyy.MM.dd") + " ");

            for (int i = 0; i < slots.Length; i++)
            {
                bool free = slots[i] == null;
                var prev = Console.ForegroundColor;
                Console.ForegroundColor = free ? ConsoleColor.Green : ConsoleColor.Red;
                Console.Write("  ■  ");
                Console.ForegroundColor = prev;
            }
            Console.WriteLine();
        }
        Console.WriteLine("■ zöld = szabad, ■ piros = foglalt");
    }

    static void MakeBookingInteractive()
    {
        Console.Write("Add meg a versenyző AZONOSÍTÓT (pl. GO-MeszarosKaroly-19930509): ");
        string id = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(id) || !Racers.ContainsKey(id))
        {
            Error("Ismeretlen azonosító.");
            return;
        }

        Console.Write("Dátum (YYYY.MM.DD): ");
        DateTime day;
        if (!DateTime.TryParseExact(Console.ReadLine(), "yyyy.MM.dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
        {
            Error("Hibás dátum.");
            return;
        }

        Console.Write("Kezdőóra (egész óra, " + OpenHour + "–" + (CloseHour - 1) + "): ");
        int start;
        if (!int.TryParse(Console.ReadLine(), out start) || start < OpenHour || start >= CloseHour)
        {
            Error("Hibás kezdőóra.");
            return;
        }

        Console.Write("Időtartam órában (" + MinBookingHours + "–" + MaxBookingHours + "): ");
        int hours;
        if (!int.TryParse(Console.ReadLine(), out hours) || hours < MinBookingHours || hours > MaxBookingHours)
        {
            Error("Hibás időtartam.");
            return;
        }

        Book(id, day.Date, start, hours);
    }

    static void Book(string id, DateTime day, int startHour, int hours, bool silent = false)
    {
        if (!Calendar.ContainsKey(day.Date))
        {
            Error("A megadott nap nincs a hónap hátralévő részében.");
            return;
        }

        var slots = Calendar[day.Date];
        int startIndex = startHour - OpenHour;
        if (startIndex < 0 || startIndex + hours > slots.Length)
        {
            Error("Kilóg a nyitvatartásból.");
            return;
        }

        for (int i = 0; i < hours; i++)
        {
            if (slots[startIndex + i] != null)
            {
                Error("Az időpont foglalt.");
                return;
            }
        }

        for (int i = 0; i < hours; i++)
            slots[startIndex + i] = id;

        if (!silent)
            Success("Foglalva: " + day.ToString("yyyy.MM.dd") + " " + startHour + ":00–" + (startHour + hours) + ":00 -> " + id);
    }

    static string StripAccents(string s)
    {
        string norm = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char ch in norm)
        {
            var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (uc != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC)
                 .Replace(" ", "")
                 .Replace("-", "");
    }

    static void Success(string msg)
    {
        var prev = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(msg);
        Console.ForegroundColor = prev;
    }

    static void Error(string msg)
    {
        var prev = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(msg);
        Console.ForegroundColor = prev;
    }
}
