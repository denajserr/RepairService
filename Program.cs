using System;
using System.Globalization;
using System.Text;

namespace RepairService
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            CultureInfo.CurrentCulture = new CultureInfo("uk-UA");

            // Поля однієї заявки зберігаються в окремих масивах під спільним індексом.
            const int Capacity = 100;
            int[] ids = new int[Capacity];
            string[] clients = new string[Capacity];
            string[] devices = new string[Capacity];
            string[] faults = new string[Capacity];
            DateTime[] accepted = new DateTime[Capacity];
            // DateTime.MinValue означатиме, що пристрій ще не видали клієнту.
            DateTime[] delivered = new DateTime[Capacity];
            double[] costs = new double[Capacity];
            int[] statusIds = new int[Capacity];
            int count = 0;
            int nextId = 1;
            bool running = true;

            while (running)
            {
                ShowMenu(count, nextId);
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        PrintRequests(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, count);
                        break;
                    case "2":
                        AddRequest(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, ref count, ref nextId, Capacity);
                        break;
                    case "3":
                        FillSampleData(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, ref count, ref nextId, Capacity);
                        break;
                    case "4":
                        ShowAverageRepairTime(devices, accepted, delivered, count);
                        break;
                    case "0":
                        running = false;
                        break;
                    default:
                        Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                        break;
                }

                if (running)
                {
                    Console.WriteLine("\nНатисніть будь-яку клавішу...");
                    Console.ReadKey(true);
                    Console.Clear();
                }
            }
        }

        static void ShowMenu(int count, int nextId)
        {
            Console.WriteLine("=== Сервіс ремонту техніки ===");
            Console.WriteLine($"Заявок у сховищі: {count}. Наступний номер: {nextId}.");
            Console.WriteLine("1 — показати всі заявки");
            Console.WriteLine("2 — додати заявку");
            Console.WriteLine("3 — заповнити прикладами");
            Console.WriteLine("4 — середній термін ремонту за пристроями");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        static void PrintRequests(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Заявок поки немає.");
                return;
            }

            Console.WriteLine("| №  | Клієнт            | Пристрій          | Несправність            | Прийнято   | Видано     | Вартість | Статус          |");
            Console.WriteLine("|----|-------------------|-------------------|-------------------------|------------|------------|----------|-----------------|");

            for (int i = 0; i < count; i++)
            {
                string deliveredText = delivered[i] == DateTime.MinValue
                    ? "—"
                    : delivered[i].ToString("dd.MM.yyyy");

                Console.WriteLine(
                    $"| {ids[i],2} | {Shorten(clients[i], 17),-17} | " +
                    $"{Shorten(devices[i], 17),-17} | {Shorten(faults[i], 23),-23} | " +
                    $"{accepted[i]:dd.MM.yyyy} | {deliveredText,-10} | " +
                    $"{costs[i],8:F2} | {GetStatusName(statusIds[i]),-15} |");
            }

            Console.WriteLine($"Заявок: {count}.");
        }

        static string GetStatusName(int statusId)
        {
            switch (statusId)
            {
                case 1: return "Прийнято";
                case 2: return "У ремонті";
                case 3: return "Очікує деталь";
                case 4: return "Видано";
                default: return "Невідомий";
            }
        }

        static string Shorten(string value, int maxLength)
        {
            if (value.Length <= maxLength)
                return value;

            return value.Substring(0, maxLength - 1) + "…";
        }

        static void AddRequest(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, ref int count, ref int nextId, int capacity)
        {
            if (count >= capacity || count >= ids.Length)
            {
                Console.WriteLine("Сховище заявок заповнене.");
                return;
            }

            string client = ReadText("Клієнт: ");
            string device = ReadText("Пристрій: ");
            string fault = ReadText("Несправність: ");
            DateTime acceptedDate = ReadDate("Дата прийому (дд.мм.рррр): ", false);
            DateTime deliveredDate = ReadDate(
                "Дата видачі (дд.мм.рррр; Enter — ремонт ще триває): ", true);

            while (deliveredDate != DateTime.MinValue && deliveredDate < acceptedDate)
            {
                Console.WriteLine("Дата видачі не може бути раніше дати прийому.");
                deliveredDate = ReadDate(
                    "Дата видачі (дд.мм.рррр; Enter — ремонт ще триває): ", true);
            }

            double cost = ReadDouble("Вартість (0–1000000 грн): ", 0, 1000000);
            int statusId = ReadInt("Код статусу (1–4): ", 1, 4);

            // Записуємо заявку лише після перевірки всіх введених полів.
            ids[count] = nextId;
            clients[count] = client;
            devices[count] = device;
            faults[count] = fault;
            accepted[count] = acceptedDate;
            delivered[count] = deliveredDate;
            costs[count] = cost;
            statusIds[count] = statusId;
            count++;
            nextId++;

            Console.WriteLine($"Додано заявку №{ids[count - 1]}.");
        }

        static void FillSampleData(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, ref int count, ref int nextId, int capacity)
        {
            string[] sampleClients =
                { "Олена Коваль", "Іван Петренко", "Марія Бойко", "Андрій Мельник", "Софія Шевчук", "Денис Павлюк" };
            string[] sampleDevices =
                { "Ноутбук", "Смартфон", "Ноутбук", "Планшет", "Смартфон", "Принтер" };
            string[] sampleFaults =
                { "Заміна клавіатури", "Розбитий екран", "Чищення системи", "Не заряджається", "Заміна акумулятора", "Застрягає папір" };
            DateTime[] sampleAccepted =
            {
                new DateTime(2026, 11, 2), new DateTime(2026, 11, 4),
                new DateTime(2026, 11, 5), new DateTime(2026, 11, 8),
                new DateTime(2026, 11, 10), new DateTime(2026, 11, 12)
            };
            DateTime[] sampleDelivered =
            {
                new DateTime(2026, 11, 5), new DateTime(2026, 11, 7),
                new DateTime(2026, 11, 9), new DateTime(2026, 11, 13),
                new DateTime(2026, 11, 14), DateTime.MinValue
            };
            double[] sampleCosts = { 850, 2400, 600, 1100, 1450, 0 };
            int[] sampleStatuses = { 4, 4, 4, 4, 4, 2 };

            if (count + sampleClients.Length > capacity
                || count + sampleClients.Length > ids.Length)
            {
                Console.WriteLine("Для шести прикладів у сховищі недостатньо місця.");
                return;
            }

            for (int i = 0; i < sampleClients.Length; i++)
            {
                ids[count] = nextId;
                clients[count] = sampleClients[i];
                devices[count] = sampleDevices[i];
                faults[count] = sampleFaults[i];
                accepted[count] = sampleAccepted[i];
                delivered[count] = sampleDelivered[i];
                costs[count] = sampleCosts[i];
                statusIds[count] = sampleStatuses[i];
                count++;
                nextId++;
            }

            Console.WriteLine("Додано шість прикладів заявок.");
        }

        static void ShowAverageRepairTime(string[] devices, DateTime[] accepted,
            DateTime[] delivered, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Немає заявок для обчислення середнього терміну ремонту.");
                return;
            }

            bool foundCompleted = false;
            for (int i = 0; i < count; i++)
            {
                if (delivered[i] == DateTime.MinValue)
                    continue;

                bool alreadyShown = false;
                for (int previous = 0; previous < i; previous++)
                {
                    if (delivered[previous] != DateTime.MinValue
                        && devices[previous] == devices[i])
                    {
                        alreadyShown = true;
                        break;
                    }
                }

                if (alreadyShown)
                    continue;

                int completedCount = 0;
                double totalDays = 0;
                for (int j = 0; j < count; j++)
                {
                    if (delivered[j] != DateTime.MinValue && devices[j] == devices[i])
                    {
                        totalDays += (delivered[j] - accepted[j]).TotalDays;
                        completedCount++;
                    }
                }

                if (completedCount > 0)
                {
                    Console.WriteLine(
                        $"{devices[i]}: {totalDays / completedCount:F1} дн. " +
                        $"({completedCount} завершених заявок)");
                    foundCompleted = true;
                }
            }

            if (!foundCompleted)
                Console.WriteLine("Завершених ремонтів поки немає.");
        }

        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(value))
                    return value.Trim();

                Console.WriteLine("Поле не може бути порожнім.");
            }
        }

        static DateTime ReadDate(string prompt, bool allowEmpty)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();
                if (allowEmpty && string.IsNullOrWhiteSpace(input))
                    return DateTime.MinValue;

                if (DateTime.TryParseExact(input, "dd.MM.yyyy",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                    return date;

                Console.WriteLine("Введіть дату у форматі дд.мм.рррр.");
            }
        }

        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();
                if (double.TryParse(input, NumberStyles.Float,
                        CultureInfo.CurrentCulture, out double value)
                    && !double.IsNaN(value) && !double.IsInfinity(value)
                    && value >= min && value <= max)
                    return value;

                Console.WriteLine($"Введіть число від {min:F0} до {max:F0}.");
            }
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();
                if (int.TryParse(input, out int value) && value >= min && value <= max)
                    return value;

                Console.WriteLine($"Введіть ціле число від {min} до {max}.");
            }
        }
    }
}
