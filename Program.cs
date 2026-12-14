using System;
using System.Globalization;
using System.Text;
using System.IO;

namespace RepairService
{
    internal class Program
    {
        const string Separator = ",";
        const int RejectLimit = 50;
        const int UserCapacity = 50;
        const string RoleAdmin = "адміністратор";
        const string RoleUser = "користувач";

        static int[] userIds = new int[UserCapacity];
        static string[] logins = new string[UserCapacity];
        static int[] hashes = new int[UserCapacity];      // відбиток, а не пароль
        static string[] fullNames = new string[UserCapacity];
        static string[] roles = new string[UserCapacity];
        static bool[] userActive = new bool[UserCapacity];
        static int userCount = 0;
        static int nextUserId = 1;
        
        static int currentUser = -1;
        static bool unsavedChanges = false;
        
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            CultureInfo.CurrentCulture = new CultureInfo("uk-UA");
            PrintDataPaths();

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

            // Довідник статусів зберігається окремо від заявок у паралельних масивах.
            const int CategoryCapacity = 20;
            int[] categoryIds = new int[CategoryCapacity];
            string[] categoryNames = new string[CategoryCapacity];
            bool[] categoryActive = new bool[CategoryCapacity];
            int categoryCount = 0;
            int nextCategoryId = 1;
            string[] initialStatuses = { "Прийнято", "У ремонті", "Очікує деталь", "Видано" };
            for (int i = 0; i < initialStatuses.Length; i++)
            {
                categoryIds[i] = nextCategoryId;
                categoryNames[i] = initialStatuses[i];
                categoryActive[i] = true;
                categoryCount++;
                nextCategoryId++;
            }
            

            LoadAll(ids, clients, devices, faults, accepted, delivered,
                costs, statusIds, ref count, ref nextId, Capacity,
                categoryIds, categoryNames, categoryActive,
                ref categoryCount, ref nextCategoryId, CategoryCapacity);
            
            CreateFirstAdmin();
            
            bool running = true;

            while (running)
            {
                
                if (currentUser < 0)
                {
                    running = ShowStartMenu();
                    continue;
                }

                ShowMenu(count, nextId);
                ShowMenu(count, nextId);
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        PrintRequests(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, categoryIds, categoryNames,
                            categoryCount, count);
                        break;
                    case "2":
                        AddRequest(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, categoryIds, categoryNames,
                            categoryActive, categoryCount, ref count, ref nextId, Capacity);
                        break;
                    case "3":
                        SearchRequests(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, categoryIds, categoryNames,
                            categoryCount, count);
                        break;
                    case "4":
                        EditRequest(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, categoryIds, categoryNames,
                            categoryActive, categoryCount, count);
                        break;
                    case "5":
                        DeleteRequest(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, categoryIds, categoryNames,
                            categoryCount, ref count);
                        break;
                    case "6":
                        ShowPivotTable(categoryIds, categoryNames, categoryActive,
                            categoryCount, statusIds, accepted, costs, count);
                        break;
                    case "7":
                        ShowSummary(ids, devices, accepted, delivered, costs, count);
                        break;
                    case "8":
                        ManageCategories(categoryIds, categoryNames, categoryActive,
                            ref categoryCount, ref nextCategoryId, CategoryCapacity);
                        break;
                    case "9":
                        FillSampleData(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, ref count, ref nextId, Capacity);
                        break;
                    case "10":
                        ShowCharacterCodes();
                        break;
                    case "11":
                        currentUser = -1;
                        Console.WriteLine("Ви вийшли з облікового запису.");
                        break;
                    case "12":
                        ChangePassword();
                        break;
                    case "13":
                        if (RequireAdmin())
                            SaveAll(ids, clients, devices, faults, accepted, delivered,
                                costs, statusIds, count, categoryIds, categoryNames,
                                categoryActive, categoryCount);
                        break;
                    case "14":
                        if (RequireAdmin()
                            && (!unsavedChanges
                                || AskYesNo("Незбережені зміни буде втрачено. Продовжити?")))
                            LoadAll(ids, clients, devices, faults, accepted, delivered,
                                costs, statusIds, ref count, ref nextId, Capacity,
                                categoryIds, categoryNames, categoryActive,
                                ref categoryCount, ref nextCategoryId, CategoryCapacity);
                        break;
                    case "15":
                        ExportCsv(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, count);
                        break;
                    case "16":
                        if (RequireAdmin())
                            ImportCsv(ids, clients, devices, faults, accepted, delivered,
                                costs, statusIds, categoryIds, categoryCount,
                                ref count, ref nextId, Capacity);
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

            if (unsavedChanges && AskYesNo("Є незбережені зміни. Зберегти перед виходом?"))
            {
                SaveAll(ids, clients, devices, faults, accepted, delivered,
                    costs, statusIds, count, categoryIds, categoryNames,
                    categoryActive, categoryCount);
            }
        }

        static void ShowMenu(int count, int nextId)
        {
            Console.WriteLine("=== Сервіс ремонту техніки ===");
            Console.WriteLine($"Користувач: {logins[currentUser]} ({roles[currentUser]})");
            Console.WriteLine($"Заявок у сховищі: {count}. Наступний номер: {nextId}.");
            Console.WriteLine("1 — показати всі заявки");
            if (IsAdmin())
                Console.WriteLine("2 — додати заявку");
            Console.WriteLine("3 — знайти заявки");
            if (IsAdmin())
            {
                Console.WriteLine("4 — змінити заявку");
                Console.WriteLine("5 — видалити заявку");
            }
            Console.WriteLine("6 — зведена таблиця за місяцями");
            Console.WriteLine("7 — підсумки за заявками");
            if (IsAdmin())
            {
                Console.WriteLine("8 — довідник статусів заявок");
                Console.WriteLine("9 — заповнити прикладами");
            }
            Console.WriteLine("10 — дослід із кодами символів");
            Console.WriteLine("11 — вийти з облікового запису");
            Console.WriteLine("12 — змінити пароль");
            if (IsAdmin())
            {
                Console.WriteLine("13 — зберегти дані у файли");
                Console.WriteLine("14 — завантажити дані з файлів");
            }
            Console.WriteLine("15 — експорт у CSV");
            if (IsAdmin())
                Console.WriteLine("16 — імпорт із CSV");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }
        static void ShowCharacterCodes()
        {
            Console.Write("Введіть рядок для дослідження: ");
            string text = Console.ReadLine();
            if (string.IsNullOrEmpty(text))
            {
                Console.WriteLine("Рядок порожній.");
                return;
            }

            Console.WriteLine("| Символ   | Код    | Байтів UTF-8 |");
            Console.WriteLine("|----------|--------|--------------|");

            int symbolCount = 0;
            for (int i = 0; i < text.Length; i++)
            {
                string symbol = text.Substring(i, 1);
                
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length
                                                  && char.IsLowSurrogate(text[i + 1]))
                {
                    symbol = text.Substring(i, 2);
                    i++;
                }

                int code = symbol.Length == 2 ? char.ConvertToUtf32(symbol, 0) : symbol[0];
                int bytes = Encoding.UTF8.GetByteCount(symbol);
                string shown = symbol == " " ? "пробіл" : symbol;

                Console.WriteLine($"| {Fit(shown, 8)} | {code,6} | {bytes,12} |");
                symbolCount++;
            }

            Console.WriteLine($"Length (елементів string): {text.Length}");
            Console.WriteLine($"Символів Unicode: {symbolCount}");
            Console.WriteLine($"Байтів у UTF-8: {Encoding.UTF8.GetByteCount(text)}");
        }

        static void ManageCategories(int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, ref int categoryCount, ref int nextCategoryId,
            int capacity)
        {
            if (!RequireAdmin())
                return;
            
            Console.WriteLine("1 — переглянути довідник статусів");
            Console.WriteLine("2 — додати статус");
            Console.WriteLine("3 — вимкнути статус");
            Console.WriteLine("0 — повернутися до головного меню");
            int choice = ReadInt("Ваш вибір: ", 0, 3);

            switch (choice)
            {
                case 1:
                    PrintCategories(categoryIds, categoryNames, categoryActive, categoryCount);
                    break;
                case 2:
                    AddCategory(categoryIds, categoryNames, categoryActive,
                        ref categoryCount, ref nextCategoryId, capacity);
                    break;
                case 3:
                    DisableCategory(categoryIds, categoryNames, categoryActive, categoryCount);
                    break;
            }
        }

        static int FindCategoryIndex(int[] categoryIds, int categoryCount, int id)
        {
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryIds[i] == id)
                    return i;
            }

            return -1;
        }

        static double[,] BuildGrid(int[] statusIds, DateTime[] accepted,
            double[] costs, int count, int[] categoryIds,
            int categoryCount, bool sumCosts)
        {
            const int MonthCount = 12;
            double[,] grid = new double[categoryCount, MonthCount];

            for (int i = 0; i < count; i++)
            {
                int row = FindCategoryIndex(categoryIds, categoryCount, statusIds[i]);
                int column = accepted[i].Month - 1;
                if (row >= 0 && column >= 0 && column < grid.GetLength(1))
                    grid[row, column] += sumCosts ? costs[i] : 1;
            }

            return grid;
        }

        static void ShowPivotTable(int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, int categoryCount, int[] statusIds,
            DateTime[] accepted, double[] costs, int count)
        {
            if (categoryCount == 0)
            {
                Console.WriteLine("Довідник статусів порожній — таблицю побудувати неможливо.");
                return;
            }

            Console.WriteLine("1 — кількість заявок");
            Console.WriteLine("2 — сума вартості заявок");
            bool sumCosts = ReadInt("Оберіть режим таблиці: ", 1, 2) == 2;

            double[,] grid = BuildGrid(statusIds, accepted, costs, count,
                categoryIds, categoryCount, sumCosts);
            int rowCount = grid.GetLength(0);
            int columnCount = grid.GetLength(1);
            double[] rowTotals = new double[rowCount];
            double[] columnTotals = new double[columnCount];
            double totalByRows = 0;
            double totalByColumns = 0;

            for (int row = 0; row < rowCount; row++)
            {
                for (int column = 0; column < columnCount; column++)
                    rowTotals[row] += grid[row, column];
                totalByRows += rowTotals[row];
            }

            for (int column = 0; column < columnCount; column++)
            {
                for (int row = 0; row < rowCount; row++)
                    columnTotals[column] += grid[row, column];
                totalByColumns += columnTotals[column];
            }

            string valueFormat = sumCosts ? "F2" : "F0";
            string measureName = sumCosts ? "Сума вартості, грн" : "Кількість заявок";
            Console.WriteLine($"{measureName} за статусами та місяцями приймання:");
            Console.Write("| Статус                   |");
            for (int month = 1; month <= columnCount; month++)
                Console.Write($" {month,8} |");
            Console.WriteLine($" {"Разом",9} |");

            Console.Write("|--------------------------|");
            for (int column = 0; column < columnCount; column++)
                Console.Write("----------|");
            Console.WriteLine("-----------|");

            for (int row = 0; row < rowCount; row++)
            {
                string name = categoryActive[row]
                    ? categoryNames[row]
                    : categoryNames[row] + " (вимкнено)";
                Console.Write($"| {Fit(name, 24)} |");
                for (int column = 0; column < columnCount; column++)
                    Console.Write($" {grid[row, column].ToString(valueFormat),8} |");
                Console.WriteLine($" {rowTotals[row].ToString(valueFormat),9} |");
            }

            Console.Write("|--------------------------|");
            for (int column = 0; column < columnCount; column++)
                Console.Write("----------|");
            Console.WriteLine("-----------|");

            Console.Write($"| {"Разом",-24} |");
            for (int column = 0; column < columnCount; column++)
                Console.Write($" {columnTotals[column].ToString(valueFormat),8} |");
            Console.WriteLine($" {totalByColumns.ToString(valueFormat),9} |");

            double difference = Math.Abs(totalByRows - totalByColumns);
            bool totalsMatch = sumCosts ? difference < 0.01 : difference == 0;
            string rowTotalText = totalByRows.ToString(valueFormat);
            string columnTotalText = totalByColumns.ToString(valueFormat);
            Console.WriteLine(
                $"Перевірка підсумків: сума рядків {rowTotalText} " +
                $"і сума стовпців {columnTotalText} " +
                (totalsMatch ? "збігаються." : "не збігаються."));
        }

        static void DisableCategory(int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, int categoryCount)
        {
            if (categoryCount == 0)
            {
                Console.WriteLine("Довідник статусів порожній — вимикати нічого.");
                return;
            }

            PrintCategories(categoryIds, categoryNames, categoryActive, categoryCount);
            int id = ReadInt("Код статусу для вимкнення: ", 1, int.MaxValue);
            int index = FindCategoryIndex(categoryIds, categoryCount, id);
            if (index == -1)
            {
                Console.WriteLine($"Статусу з кодом №{id} немає.");
                return;
            }

            if (!categoryActive[index])
            {
                Console.WriteLine($"Статус «{categoryNames[index]}» уже вимкнений.");
                return;
            }
            
            unsavedChanges = true;
            categoryActive[index] = false;
            Console.WriteLine(
                $"Статус «{categoryNames[index]}» вимкнено. Запис залишився у довіднику.");
        }

        static void PrintCategories(int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, int categoryCount)
        {
            if (categoryCount == 0)
            {
                Console.WriteLine("Довідник статусів порожній.");
                return;
            }

            Console.WriteLine("| Код | Назва статусу          | Активність |");
            Console.WriteLine("|-----|------------------------|------------|");
            for (int i = 0; i < categoryCount; i++)
            {
                string activity = categoryActive[i] ? "активний" : "вимкнений";
                Console.WriteLine(
                    $"| {categoryIds[i],3} | {Fit(categoryNames[i], 22)} | {activity,-10} |");
            }

            Console.WriteLine($"Статусів у довіднику: {categoryCount}.");
        }

        static void AddCategory(int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, ref int categoryCount, ref int nextCategoryId,
            int capacity)
        {
            if (categoryCount >= capacity || categoryCount >= categoryIds.Length)
            {
                Console.WriteLine("Довідник статусів заповнений.");
                return;
            }

            string name = ReadText("Назва статусу: ", 2, 40, true);
            for (int i = 0; i < categoryCount; i++)
            {
                if (string.Equals(categoryNames[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Такий статус уже є у довіднику.");
                    return;
                }
            }

            categoryIds[categoryCount] = nextCategoryId;
            categoryNames[categoryCount] = name;
            categoryActive[categoryCount] = true;
            categoryCount++;
            nextCategoryId++;
            
            unsavedChanges = true;
            Console.WriteLine($"Додано статус «{name}» із кодом №{categoryIds[categoryCount - 1]}.");
        }

        static void PrintRequests(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int[] categoryIds,
            string[] categoryNames, int categoryCount, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Заявок поки немає.");
                return;
            }

            PrintRequestsHeader();

            for (int i = 0; i < count; i++)
                PrintRequestRow(ids, clients, devices, faults, accepted, delivered,
                    costs, statusIds, categoryIds, categoryNames, categoryCount, i);

            Console.WriteLine($"Заявок: {count}.");
        }

        static void PrintRequestsHeader()
        {
            Console.WriteLine("| №  | Клієнт            | Пристрій          | Несправність            | Прийнято   | Видано     | Вартість | Статус                 |");
            Console.WriteLine("|----|-------------------|-------------------|-------------------------|------------|------------|----------|------------------------|");
        }

        static void PrintRequestRow(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int[] categoryIds,
            string[] categoryNames, int categoryCount, int index)
        {
            string deliveredText = delivered[index] == DateTime.MinValue
                ? "—"
                : delivered[index].ToString("dd.MM.yyyy");

            Console.WriteLine(
                $"| {ids[index],2} | {Fit(clients[index], 17)} | " +
                $"{Fit(devices[index], 17)} | {Fit(faults[index], 23)} | " +
                $"{accepted[index]:dd.MM.yyyy} | {deliveredText,-10} | " +
                $"{costs[index],8:F2} | {Fit(GetCategoryName(statusIds[index], categoryIds, categoryNames, categoryCount), 22)} |");
        }

        static void SearchRequests(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int[] categoryIds,
            string[] categoryNames, int categoryCount, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє — шукати нічого.");
                return;
            }

            Console.WriteLine("1 — пошук за частиною тексту");
            Console.WriteLine("2 — пошук за діапазоном вартості");
            int searchType = ReadInt("Оберіть спосіб пошуку: ", 1, 2);

            int foundCount = 0;
            if (searchType == 1)
            {
                Console.WriteLine("1 — шукати будь-де в значенні");
                Console.WriteLine("2 — шукати тільки з початку значення");
                bool fromStart = ReadInt("Режим пошуку: ", 1, 2) == 2;

                Console.Write("Введіть запит (клієнт, пристрій, несправність або статус): ");
                string query = Normalize(Console.ReadLine());
                if (query.Length == 0)
                {
                    Console.WriteLine("Нічого шукати.");
                    return;
                }

                for (int i = 0; i < count; i++)
                {
                    string statusName = GetCategoryName(statusIds[i], categoryIds,
                        categoryNames, categoryCount);
                    string matchedFields = FindMatchedFields(clients[i], devices[i],
                        faults[i], statusName, query, fromStart);

                    if (matchedFields.Length > 0)
                    {
                        if (foundCount == 0)
                            PrintRequestsHeader();
                        PrintRequestRow(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, categoryIds, categoryNames,
                            categoryCount, i);
                        Console.WriteLine($"     ↳ збіг у полі: {matchedFields}");
                        foundCount++;
                    }
                }
            }
            else
            {
                double from;
                double to;
                do
                {
                    from = ReadDouble("Мінімальна вартість (0–1000000 грн): ", 0, 1000000);
                    to = ReadDouble("Максимальна вартість (0–1000000 грн): ", 0, 1000000);
                    if (from > to)
                        Console.WriteLine("Нижня межа не може бути більшою за верхню.");
                }
                while (from > to);

                for (int i = 0; i < count; i++)
                {
                    if (costs[i] >= from && costs[i] <= to)
                    {
                        if (foundCount == 0)
                            PrintRequestsHeader();
                        PrintRequestRow(ids, clients, devices, faults, accepted,
                            delivered, costs, statusIds, categoryIds, categoryNames,
                            categoryCount, i);
                        foundCount++;
                    }
                }
            }

            if (foundCount == 0)
                Console.WriteLine("Заявок за заданою умовою не знайдено.");
            else
                Console.WriteLine($"Знайдено заявок: {foundCount}.");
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

        static string GetCategoryName(int id, int[] categoryIds,
            string[] categoryNames, int categoryCount)
        {
            int index = FindCategoryIndex(categoryIds, categoryCount, id);
            return index == -1 ? GetStatusName(id) : categoryNames[index];
        }

        static int ReadActiveCategoryId(int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, int categoryCount)
        {
            int activeCount = 0;
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryActive[i])
                    activeCount++;
            }

            if (activeCount == 0)
            {
                Console.WriteLine("Немає активних статусів. Спочатку додайте або увімкніть статус.");
                return -1;
            }

            Console.WriteLine("Активні статуси:");
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryActive[i])
                    Console.WriteLine($"{categoryIds[i]} — {categoryNames[i]}");
            }

            while (true)
            {
                int id = ReadInt("Код статусу: ", 1, int.MaxValue);
                int index = FindCategoryIndex(categoryIds, categoryCount, id);
                if (index >= 0 && categoryActive[index])
                    return id;

                Console.WriteLine("Оберіть код наявного активного статусу.");
            }
        }

        static int ReadOptionalCategoryId(int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, int categoryCount, int currentId)
        {
            int activeCount = 0;
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryActive[i])
                {
                    Console.WriteLine($"Активний статус: {categoryIds[i]} — {categoryNames[i]}");
                    activeCount++;
                }
            }

            if (activeCount == 0)
                Console.WriteLine("Активних статусів немає; натисніть Enter, щоб залишити поточний.");

            while (true)
            {
                Console.Write($"Статус [{GetCategoryName(currentId, categoryIds, categoryNames, categoryCount)}] (код або Enter): ");
                string input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                    return currentId;

                if (int.TryParse(input, out int id))
                {
                    int index = FindCategoryIndex(categoryIds, categoryCount, id);
                    if (index >= 0 && categoryActive[index])
                        return id;
                }

                Console.WriteLine("Введіть код наявного активного статусу або натисніть Enter.");
            }
        }

        static string Fit(string value, int width)
        {
            if (width < 1)
                return "";

            if (value.Length <= width)
                return value.PadRight(width);

            return value.Substring(0, width - 1) + "…";
        }

        static void AddRequest(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int[] categoryIds,
            string[] categoryNames, bool[] categoryActive, int categoryCount,
            ref int count, ref int nextId, int capacity)
        {
            if (!RequireAdmin())
                return;
            
            if (count >= capacity || count >= ids.Length)
            {
                Console.WriteLine("Сховище заявок заповнене.");
                return;
            }

            int statusId = ReadActiveCategoryId(categoryIds, categoryNames,
                categoryActive, categoryCount);
            if (statusId == -1)
                return;

            string client = ReadText("Клієнт: ", 2, 60, true);
            string device = ReadText("Пристрій: ", 2, 50, false);
            string fault = ReadText("Несправність: ", 3, 80, false);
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
            
            unsavedChanges = true;
            Console.WriteLine($"Додано заявку №{ids[count - 1]}.");
        }

        static void EditRequest(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int[] categoryIds,
            string[] categoryNames, bool[] categoryActive, int categoryCount, int count)
        {
            if (!RequireAdmin())
                return;
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє — редагувати нічого.");
                return;
            }

            int id = ReadInt("Номер заявки для зміни: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine($"Заявки №{id} немає.");
                return;
            }

            Console.WriteLine("Поточні дані заявки:");
            PrintRequestsHeader();
            PrintRequestRow(ids, clients, devices, faults, accepted,
                delivered, costs, statusIds, categoryIds, categoryNames,
                categoryCount, index);
            Console.WriteLine("Натисніть Enter, щоб залишити поле без змін.");

            string newClient = ReadOptionalText($"Клієнт [{clients[index]}]: ", clients[index], 2, 60, true);
            string newDevice = ReadOptionalText($"Пристрій [{devices[index]}]: ", devices[index], 2, 50, false);
            string newFault = ReadOptionalText($"Несправність [{faults[index]}]: ", faults[index], 3, 80, false);
            DateTime newAccepted = ReadOptionalDate(
                $"Дата прийому [{accepted[index]:dd.MM.yyyy}]: ", accepted[index]);
            string deliveredValue = delivered[index] == DateTime.MinValue
                ? "ремонт триває"
                : delivered[index].ToString("dd.MM.yyyy");
            DateTime newDelivered = ReadOptionalDate(
                $"Дата видачі [{deliveredValue}]: ", delivered[index]);

            if (newDelivered != DateTime.MinValue && newDelivered < newAccepted)
            {
                Console.WriteLine(
                    "Дата видачі раніше дати прийому. Обидві дати залишено без змін.");
                newAccepted = accepted[index];
                newDelivered = delivered[index];
            }

            double newCost = ReadOptionalDouble(
                $"Вартість [{costs[index]:F2}]: ", costs[index], 0, 1000000);
            int newStatusId = ReadOptionalCategoryId(categoryIds, categoryNames,
                categoryActive, categoryCount, statusIds[index]);

            // Зміни записуються разом після введення всіх нових значень.
            clients[index] = newClient;
            devices[index] = newDevice;
            faults[index] = newFault;
            accepted[index] = newAccepted;
            delivered[index] = newDelivered;
            costs[index] = newCost;
            statusIds[index] = newStatusId;
            
            unsavedChanges = true;
            Console.WriteLine($"Заявку №{id} оновлено.");
        }

        static int FindIndexById(int[] ids, int count, int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (ids[i] == id)
                    return i;
            }

            return -1;
        }

        static void DeleteRequest(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int[] categoryIds,
            string[] categoryNames, int categoryCount, ref int count)
        {
            if (!RequireAdmin())
                return;
            
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє — видаляти нічого.");
                return;
            }

            int id = ReadInt("Номер заявки для видалення: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine($"Заявки №{id} немає.");
                return;
            }

            Console.WriteLine("Заявку буде видалено:");
            PrintRequestsHeader();
            PrintRequestRow(ids, clients, devices, faults, accepted,
                delivered, costs, statusIds, categoryIds, categoryNames,
                categoryCount, index);
            Console.Write($"Справді видалити заявку №{id}? (так/ні): ");
            string confirmation = Console.ReadLine();
            if (!string.Equals(confirmation?.Trim(), "так", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Видалення скасовано.");
                return;
            }

            // Зсуваємо кожне поле, щоб записи залишалися вирівняними за індексами.
            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                clients[i] = clients[i + 1];
                devices[i] = devices[i + 1];
                faults[i] = faults[i + 1];
                accepted[i] = accepted[i + 1];
                delivered[i] = delivered[i + 1];
                costs[i] = costs[i + 1];
                statusIds[i] = statusIds[i + 1];
            }

            count--;
            
            unsavedChanges = true;
            Console.WriteLine($"Заявку №{id} видалено. Залишилося записів: {count}.");
        }

        static void FillSampleData(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, ref int count, ref int nextId, int capacity)
        {
            if (!RequireAdmin())
                return;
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
            
            unsavedChanges = true;
            Console.WriteLine("Додано шість прикладів заявок.");
        }

        static void ShowSummary(int[] ids, string[] devices, DateTime[] accepted,
            DateTime[] delivered, double[] costs, int count)
        {
            if (!CalculateSummary(ids, devices, accepted, delivered, costs, count,
                    out int recordsCount, out double minCost, out int minCostId,
                    out double maxCost, out int maxCostId, out double averageCost,
                    out string[] groupedDevices, out double[] averageRepairDays,
                    out int[] completedByDevice, out int groupedDeviceCount))
            {
                Console.WriteLine("Сховище порожнє — підсумки обчислити неможливо.");
                return;
            }

            Console.WriteLine("=== ПІДСУМКИ ЗА ЗАЯВКАМИ ===");
            Console.WriteLine($"Кількість заявок: {recordsCount}");
            Console.WriteLine();
            Console.WriteLine("Середній термін ремонту за типами пристроїв:");
            if (groupedDeviceCount == 0)
            {
                Console.WriteLine("Завершених ремонтів поки немає.");
            }
            else
            {
                Console.WriteLine("| Пристрій          | Середній термін | Завершено | ");
                Console.WriteLine("|-------------------|-----------------|-----------|");
                for (int i = 0; i < groupedDeviceCount; i++)
                {
                    Console.WriteLine(
                        $"| {Fit(groupedDevices[i], 17)} | " +
                        $"{averageRepairDays[i],11:F1} дн. | " +
                        $"{completedByDevice[i],9} | ");
                }
            }

            Console.WriteLine();
            Console.WriteLine("Вартість заявок:");
            Console.WriteLine("| Показник          | Сума, грн | № заявки |");
            Console.WriteLine("|-------------------|-----------|----------|");
            Console.WriteLine($"| Найменша          | {minCost,9:F2} | {minCostId,8} |");
            Console.WriteLine($"| Найбільша         | {maxCost,9:F2} | {maxCostId,8} |");
            Console.WriteLine($"| Середня           | {averageCost,9:F2} |        — |");
        }

        static bool CalculateSummary(int[] ids, string[] devices,
            DateTime[] accepted, DateTime[] delivered, double[] costs, int count,
            out int recordsCount, out double minCost, out int minCostId,
            out double maxCost, out int maxCostId, out double averageCost,
            out string[] groupedDevices, out double[] averageRepairDays,
            out int[] completedByDevice, out int groupedDeviceCount)
        {
            recordsCount = count;
            minCost = 0;
            minCostId = -1;
            maxCost = 0;
            maxCostId = -1;
            averageCost = 0;
            groupedDevices = new string[0];
            averageRepairDays = new double[0];
            completedByDevice = new int[0];
            groupedDeviceCount = 0;

            if (count <= 0)
                return false;

            minCost = costs[0];
            minCostId = ids[0];
            maxCost = costs[0];
            maxCostId = ids[0];

            groupedDevices = new string[count];
            averageRepairDays = new double[count];
            completedByDevice = new int[count];
            double[] totalRepairDays = new double[count];
            double totalCost = 0;

            // Кожну заявку проходимо один раз і водночас оновлюємо всі підсумки.
            for (int i = 0; i < count; i++)
            {
                totalCost += costs[i];
                if (costs[i] < minCost)
                {
                    minCost = costs[i];
                    minCostId = ids[i];
                }
                if (costs[i] > maxCost)
                {
                    maxCost = costs[i];
                    maxCostId = ids[i];
                }

                if (delivered[i] == DateTime.MinValue)
                    continue;

                int deviceIndex = 0;
                while (deviceIndex < groupedDeviceCount
                       && !string.Equals(groupedDevices[deviceIndex], devices[i],
                           StringComparison.OrdinalIgnoreCase))
                    deviceIndex++;

                if (deviceIndex == groupedDeviceCount)
                {
                    groupedDevices[deviceIndex] = devices[i];
                    groupedDeviceCount++;
                }

                totalRepairDays[deviceIndex] += (delivered[i] - accepted[i]).TotalDays;
                completedByDevice[deviceIndex]++;
            }

            averageCost = totalCost / recordsCount;
            for (int i = 0; i < groupedDeviceCount; i++)
                averageRepairDays[i] = totalRepairDays[i] / completedByDevice[i];

            return true;
        }

        static string ReadText(string prompt, int minLength, int maxLength, bool lettersOnly)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Normalize(Console.ReadLine());
                if (IsValidText(value, minLength, maxLength, lettersOnly, out string error))
                    return value;

                Console.WriteLine(error);
            }
        }

        static string ReadOptionalText(string prompt, string currentValue,
            int minLength, int maxLength, bool lettersOnly)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Normalize(Console.ReadLine());
                if (value.Length == 0)
                    return currentValue;

                if (IsValidText(value, minLength, maxLength, lettersOnly, out string error))
                    return value;

                Console.WriteLine(error + " Або натисніть Enter.");
            }
        }

        static string Normalize(string input)
        {
            if (input == null)
                return "";

            string result = input.Trim();
            while (result.Contains("  "))
                result = result.Replace("  ", " ");

            return result;
        }

        static DateTime ReadOptionalDate(string prompt, DateTime currentValue)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                    return currentValue;

                if (DateTime.TryParseExact(input, "dd.MM.yyyy",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out DateTime date))
                {
                    if (date <= DateTime.Today)
                        return date;

                    Console.WriteLine("Дата не може бути в майбутньому.");
                    continue;
                }

                Console.WriteLine("Такої дати не існує або формат не дд.мм.рррр.");
            }
        }

        static double ReadOptionalDouble(string prompt, double currentValue, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                    return currentValue;

                if (double.TryParse(input, NumberStyles.Float,
                        CultureInfo.CurrentCulture, out double value)
                    && !double.IsNaN(value) && !double.IsInfinity(value)
                    && value >= min && value <= max)
                    return value;

                Console.WriteLine($"Введіть число від {min:F0} до {max:F0} або натисніть Enter.");
            }
        }

        static int ReadOptionalInt(string prompt, int currentValue, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                    return currentValue;

                if (int.TryParse(input, out int value) && value >= min && value <= max)
                    return value;

                Console.WriteLine($"Введіть ціле число від {min} до {max} або натисніть Enter.");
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
                {
                    if (date <= DateTime.Today)
                        return date;

                    Console.WriteLine("Дата не може бути в майбутньому.");
                    continue;
                }

                Console.WriteLine("Такої дати не існує або формат не дд.мм.рррр.");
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

                Console.WriteLine(max == int.MaxValue
                    ? $"Введіть ціле число, не менше {min}."
                    : $"Введіть ціле число від {min} до {max}.");
            }
        }
        static bool LooksLikeName(string value)
        {
            int letters = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetter(c))
                    letters++;
                else if (c != ' ' && c != '-' && c != '\'' && c != '’' && c != 'ʼ')
                    return false;
            }

            return letters >= 2;
        }
        

        static bool IsValidText(string value, int minLength, int maxLength,
            bool lettersOnly, out string error)
        {
            error = "";
            if (value.Length < minLength)
            {
                error = $"Не менше {minLength} символів.";
                return false;
            }

            if (value.Length > maxLength)
            {
                error = $"Не більше {maxLength} символів.";
                return false;
            }

            if (lettersOnly && !LooksLikeName(value))
            {
                error = "Допустимі лише літери, пробіли, дефіси й апострофи (мінімум дві літери).";
                return false;
            }
            if (value.Contains(";"))
            {
                error = "Символ «;» заборонений: ним розділяються поля у файлі.";
                return false;
            }

            return true;
        }
        static bool IsMatch(string value, string query, bool fromStart)
        {
            StringComparison comparison = StringComparison.OrdinalIgnoreCase;
            return fromStart
                ? value.StartsWith(query, comparison)
                : value.IndexOf(query, comparison) >= 0;
        }

        static string AppendField(string list, string field)
        {
            return list.Length == 0 ? field : list + ", " + field;
        }

        // Повертає назви полів, у яких знайдено запит (порожній рядок — збігів немає).
        static string FindMatchedFields(string client, string device, string fault,
            string status, string query, bool fromStart)
        {
            string result = "";
            if (IsMatch(client, query, fromStart))
                result = AppendField(result, "Клієнт");
            if (IsMatch(device, query, fromStart))
                result = AppendField(result, "Пристрій");
            if (IsMatch(fault, query, fromStart))
                result = AppendField(result, "Несправність");
            if (IsMatch(status, query, fromStart))
                result = AppendField(result, "Статус");

            return result;
        }
        static int PasswordHash(string password)
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];
            }

            return hash;
        }
        
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b");
                    }

                    continue;
                }

                password += key.KeyChar;
                Console.Write("*");
            }
        }
        
        static bool Register()
        {
            if (userCount >= UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }

            string login = ReadText("Логін: ", 3, 20, false);
            if (login.Contains(" "))
            {
                Console.WriteLine("Логін не повинен містити пробілів.");
                return false;
            }
            
            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Такий логін уже зайнятий.");
                    return false;
                }
            }

            string password = ReadPassword("Пароль: ");
            if (password.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return false;
            }
            
            string fullName = ReadText("Прізвище та ім'я: ", 2, 40, true);

            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = PasswordHash(password);
            fullNames[userCount] = fullName;
            roles[userCount] = RoleUser;
            userActive[userCount] = true;
            userCount++;
            nextUserId++;
            
            unsavedChanges = true;
            Console.WriteLine($"Користувача {login} створено.");
            return true;
        }
        static int Login()
        {
            string login = ReadText("Логін: ", 1, 20, false);
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);

            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase)
                    && hashes[i] == hash
                    && userActive[i])
                {
                    return i;
                }
            }
            
            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }
        
        static bool IsAdmin()
        {
            return currentUser >= 0 && roles[currentUser] == RoleAdmin;
        }


        static bool RequireAdmin()
        {
            if (IsAdmin())
                return true;

            Console.WriteLine("Дію дозволено лише адміністратору.");
            return false;
        }

        static void ChangePassword()
        {
            if (currentUser < 0)
                return;

            string current = ReadPassword("Поточний пароль: ");
            if (PasswordHash(current) != hashes[currentUser])
            {
                Console.WriteLine("Поточний пароль неправильний.");
                return;
            }

            string first = ReadPassword("Новий пароль: ");
            if (first.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return;
            }

            string second = ReadPassword("Повторіть новий пароль: ");
            if (first != second)
            {
                Console.WriteLine("Паролі не збігаються.");
                return;
            }
            
            unsavedChanges = true;
            hashes[currentUser] = PasswordHash(first);
            Console.WriteLine("Пароль змінено.");
        }
        
        static bool ShowStartMenu()
        {
            Console.WriteLine("=== Сервіс ремонту техніки: вхід ===");
            Console.WriteLine("1 — увійти");
            Console.WriteLine("2 — зареєструватися");
            Console.WriteLine("0 — вихід");
            int choice = ReadInt("Ваш вибір: ", 0, 2);

            if (choice == 0)
                return false;

            if (choice == 1)
                currentUser = Login();
            else
                Register();

            if (currentUser >= 0)
                Console.WriteLine($"Вхід виконано. Вітаємо, {fullNames[currentUser]}!");

            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
            return true;
        }
        
        static void CreateFirstAdmin()
        {
            if (userCount > 0)
                return;

            userIds[0] = nextUserId;
            logins[0] = "admin";
            hashes[0] = PasswordHash("admin2026");
            fullNames[0] = "Адміністратор";
            roles[0] = RoleAdmin;
            userActive[0] = true;
            userCount = 1;
            nextUserId = 2;

            Console.WriteLine("Створено першого адміністратора: логін admin, пароль admin2026.");
        }
        static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);
        }

        static void PrintDataPaths()
        {
            Console.WriteLine("Файли даних зберігаються тут:");
            Console.WriteLine("  " + PathTo("records.txt"));
            Console.WriteLine("  " + PathTo("categories.txt"));
            Console.WriteLine("  " + PathTo("users.txt"));
        }
        static bool SaveRecords(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int count)
        {
            string path = PathTo("records.txt");
            
            string[] lines = new string[count];
            for (int i = 0; i < count; i++)
            {
                string deliveredText = delivered[i] == DateTime.MinValue
                    ? "-"
                    : delivered[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                
                lines[i] = ids[i] + ";" + clients[i] + ";" + devices[i] + ";"
                           + faults[i] + ";"
                           + accepted[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) + ";"
                           + deliveredText + ";"
                           + costs[i].ToString(CultureInfo.InvariantCulture) + ";"
                           + statusIds[i];
            }
            
            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Збережено заявок: {count}.");
                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine($"Не вдалося зберегти заявки: {e.Message}");
                return false;
            }
        }
        static void LoadRecords(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int[] categoryIds, int categoryCount,
            ref int count, ref int nextId, int capacity)
        {
            string path = PathTo("records.txt");
            
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл records.txt не знайдено, починаємо з порожнього сховища заявок.");
                return;
            }

            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (Exception e)
            {
                Console.WriteLine($"Не вдалося прочитати заявки: {e.Message}");
                return;
            }
            
            count = 0;
            nextId = 1;
            int skipped = 0;
            
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                    continue;
                
                if (count == capacity || count == ids.Length)
                {
                    Console.WriteLine("У файлі більше заявок, ніж вміщає сховище: решту пропущено.");
                    break;
                }

                string[] parts = lines[i].Split(';');
                if (parts.Length != 8)
                {
                    skipped++;
                    continue;
                }

                int id;
                int statusId;
                double cost;
                DateTime acceptedDate;
                DateTime deliveredDate = DateTime.MinValue;
                
                if (!int.TryParse(parts[0], out id) || id < 1
                                                    || FindIndexById(ids, count, id) != -1
                                                    || parts[1].Length == 0 || parts[2].Length == 0 || parts[3].Length == 0
                                                    || !DateTime.TryParseExact(parts[4], "dd.MM.yyyy",
                                                        CultureInfo.InvariantCulture, DateTimeStyles.None, out acceptedDate)
                                                    || (parts[5] != "-" && !DateTime.TryParseExact(parts[5], "dd.MM.yyyy",
                                                        CultureInfo.InvariantCulture, DateTimeStyles.None, out deliveredDate))
                                                    || (deliveredDate != DateTime.MinValue && deliveredDate < acceptedDate)
                                                    || !double.TryParse(parts[6], NumberStyles.Float,
                                                        CultureInfo.InvariantCulture, out cost)
                                                    || cost < 0 || cost > 1000000
                                                    || !int.TryParse(parts[7], out statusId)
                                                    || FindCategoryIndex(categoryIds, categoryCount, statusId) == -1)
                {
                    skipped++;
                    continue;
                }
                ids[count] = id;
                clients[count] = parts[1];
                devices[count] = parts[2];
                faults[count] = parts[3];
                accepted[count] = acceptedDate;
                delivered[count] = deliveredDate;
                costs[count] = cost;
                statusIds[count] = statusId;
                count++;
                
                if (id >= nextId)
                    nextId = id + 1;
            }

            Console.WriteLine($"Завантажено заявок: {count}.");
            if (skipped > 0)
                Console.WriteLine($"Пропущено пошкоджених рядків: {skipped}.");
        }
        static bool SaveCategories(int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, int categoryCount)
        {
            string[] lines = new string[categoryCount];
            for (int i = 0; i < categoryCount; i++)
            {
                lines[i] = categoryIds[i] + ";" + categoryNames[i] + ";"
                           + (categoryActive[i] ? "1" : "0");
            }

            try
            {
                File.WriteAllLines(PathTo("categories.txt"), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено статусів: {categoryCount}.");
                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine($"Не вдалося зберегти довідник: {e.Message}");
                return false;
            }
        }

        static void LoadCategories(int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, ref int categoryCount, ref int nextCategoryId,
            int capacity)
        {
            string path = PathTo("categories.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл categories.txt не знайдено, лишаємо стандартні статуси.");
                return;
            }

            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (Exception e)
            {
                Console.WriteLine($"Не вдалося прочитати довідник: {e.Message}");
                return;
            }

            categoryCount = 0;
            nextCategoryId = 1;
            int skipped = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                    continue;

                if (categoryCount == capacity || categoryCount == categoryIds.Length)
                    break;

                string[] parts = lines[i].Split(';');
                int id;
                if (parts.Length != 3 || !int.TryParse(parts[0], out id) || id < 1
                    || FindCategoryIndex(categoryIds, categoryCount, id) != -1
                    || parts[1].Length == 0
                    || (parts[2] != "1" && parts[2] != "0"))
                {
                    skipped++;
                    continue;
                }

                categoryIds[categoryCount] = id;
                categoryNames[categoryCount] = parts[1];
                categoryActive[categoryCount] = parts[2] == "1";
                categoryCount++;

                if (id >= nextCategoryId)
                    nextCategoryId = id + 1;
            }

            Console.WriteLine($"Завантажено статусів: {categoryCount}.");
            if (skipped > 0)
                Console.WriteLine($"Пропущено пошкоджених рядків довідника: {skipped}.");
        }
        
        static bool SaveUsers()
        {
            string[] lines = new string[userCount];
            for (int i = 0; i < userCount; i++)
            {
                // Відбиток пишемо з InvariantCulture, щоб мінус завжди був звичайним.
                lines[i] = userIds[i] + ";" + logins[i] + ";"
                           + hashes[i].ToString(CultureInfo.InvariantCulture) + ";"
                           + fullNames[i] + ";" + roles[i] + ";"
                           + (userActive[i] ? "1" : "0");
            }

            try
            {
                File.WriteAllLines(PathTo("users.txt"), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено користувачів: {userCount}.");
                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine($"Не вдалося зберегти користувачів: {e.Message}");
                return false;
            }
        }
        static void LoadUsers()
        {
            string path = PathTo("users.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл users.txt не знайдено, буде створено адміністратора.");
                return;
            }

            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (Exception e)
            {
                Console.WriteLine($"Не вдалося прочитати користувачів: {e.Message}");
                return;
            }

            // Після завантаження індекси зміняться, тому запам'ятовуємо, хто увійшов.
            int signedInId = currentUser >= 0 ? userIds[currentUser] : -1;

            userCount = 0;
            nextUserId = 1;
            int skipped = 0;
            
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                    continue;

                if (userCount == UserCapacity)
                    break;

                string[] parts = lines[i].Split(';');
                int id;
                int hash;
                if (parts.Length != 6 || !int.TryParse(parts[0], out id) || id < 1
                    || parts[1].Length == 0
                    || !int.TryParse(parts[2], NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out hash)
                    || (parts[4] != RoleAdmin && parts[4] != RoleUser)
                    || (parts[5] != "1" && parts[5] != "0"))
                {
                    skipped++;
                    continue;
                }
                bool duplicate = false;
                for (int j = 0; j < userCount; j++)
                {
                    if (userIds[j] == id
                        || string.Equals(logins[j], parts[1], StringComparison.OrdinalIgnoreCase))
                        duplicate = true;
                }

                if (duplicate)
                {
                    skipped++;
                    continue;
                }

                userIds[userCount] = id;
                logins[userCount] = parts[1];
                hashes[userCount] = hash;
                fullNames[userCount] = parts[3];
                roles[userCount] = parts[4];
                userActive[userCount] = parts[5] == "1";
                userCount++;
                if (id >= nextUserId)
                    nextUserId = id + 1;
            }

            // Повертаємо поточного користувача за номером, а не за старим індексом.
            currentUser = -1;
            for (int i = 0; i < userCount; i++)
            {
                if (userIds[i] == signedInId)
                    currentUser = i;
            }

            if (signedInId != -1 && currentUser == -1)
                Console.WriteLine("Вашого облікового запису у файлі немає: виконано вихід.");

            Console.WriteLine($"Завантажено користувачів: {userCount}.");
            if (skipped > 0)
                Console.WriteLine($"Пропущено пошкоджених рядків користувачів: {skipped}.");
        }
        
        static bool SaveAll(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int count,
            int[] categoryIds, string[] categoryNames, bool[] categoryActive,
            int categoryCount)
        {
            // Усі три файли пишемо навіть тоді, коли один не вдався.
            bool ok = SaveCategories(categoryIds, categoryNames, categoryActive, categoryCount);
            ok = SaveRecords(ids, clients, devices, faults, accepted, delivered,
                costs, statusIds, count) && ok;
            ok = SaveUsers() && ok;

            if (ok)
                unsavedChanges = false;

            Console.WriteLine(ok ? "Усі дані збережено." : "Збережено не все.");
            
            return ok;
        }
        static void LoadAll(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, ref int count, ref int nextId,
            int capacity, int[] categoryIds, string[] categoryNames,
            bool[] categoryActive, ref int categoryCount, ref int nextCategoryId,
            int categoryCapacity)
        {
            LoadCategories(categoryIds, categoryNames, categoryActive,
                ref categoryCount, ref nextCategoryId, categoryCapacity);
            LoadRecords(ids, clients, devices, faults, accepted, delivered,
                costs, statusIds, categoryIds, categoryCount,
                ref count, ref nextId, capacity);
            LoadUsers();

            unsavedChanges = false;
        }
        static bool AskYesNo(string prompt)
        {
            Console.Write(prompt + " (так/ні): ");
            string answer = Console.ReadLine();
            return string.Equals(answer?.Trim(), "так", StringComparison.OrdinalIgnoreCase);
        }
        static string Escape(string value)
        {
            if (value == null)
                return "";

            bool needQuotes = value.Contains(Separator)
                              || value.Contains("\"")
                              || value.Contains("\n");

            if (!needQuotes)
                return value;
            
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        static string AskCsvPath()
        {
            Console.Write("Ім'я CSV-файлу (Enter — records.csv): ");
            string name = Normalize(Console.ReadLine());
            if (name.Length == 0)
                name = "records.csv";

            return PathTo(name);
        }
        
        static void ExportCsv(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int count)
        {
            string path = AskCsvPath();
            
            string[] lines = new string[count + 1];
            lines[0] = string.Join(Separator, "Номер", "Клієнт", "Пристрій",
                "Несправність", "Прийнято", "Видано", "Вартість", "Статус");

            for (int i = 0; i < count; i++)
            {
                string deliveredText = delivered[i] == DateTime.MinValue
                    ? ""
                    : delivered[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                
                lines[i + 1] = string.Join(Separator,
                    ids[i].ToString(CultureInfo.InvariantCulture),
                    Escape(clients[i]),
                    Escape(devices[i]),
                    Escape(faults[i]),
                    accepted[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                    deliveredText,
                    costs[i].ToString("F2", CultureInfo.InvariantCulture),
                    statusIds[i].ToString(CultureInfo.InvariantCulture));
            }
            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Вивантажено записів: {count}");
                Console.WriteLine($"Файл: {path}");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Не вдалося записати: такої папки немає.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на запис у цей файл або папку, "
                                  + "або файл призначений лише для читання.");
            }
            catch (IOException e)
            {
                Console.WriteLine("Не вдалося записати файл: " + e.Message);
                Console.WriteLine("Можливо, файл відкритий в Excel або іншій програмі.");
            }
        }
        static string[] ReadCsvLines(string path)
        {
            try
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("Файл не знайдено: " + path);
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Не вдалося прочитати: такої папки немає.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на читання цього файлу.");
            }
            catch (IOException e)
            {
                Console.WriteLine("Не вдалося прочитати файл: " + e.Message);
                Console.WriteLine("Можливо, файл відкритий в Excel або іншій програмі.");
            }

            return null;
        }
        static int SplitCsvLine(string line, string[] fields)
        {
            int n = 0;
            string current = "";
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        // Два лапки підряд всередині лапок — одна буквальна.
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current += '"';
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current += c;
                    }
                }
                else if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == Separator[0])
                {
                    if (n < fields.Length)
                        fields[n] = current;
                    n++;
                    current = "";
                }
                else
                {
                    current += c;
                }
            }

            if (inQuotes)
                return -1;

            if (n < fields.Length)
                fields[n] = current;

            return n + 1;
        }
        static void Reject(int[] lineNumbers, string[] reasons, ref int rejected,
            int lineNumber, string reason)
        {
            if (rejected < lineNumbers.Length)
            {
                lineNumbers[rejected] = lineNumber;
                reasons[rejected] = reason;
            }

            rejected++;
        }
        static void ImportCsv(int[] ids, string[] clients, string[] devices,
            string[] faults, DateTime[] accepted, DateTime[] delivered,
            double[] costs, int[] statusIds, int[] categoryIds, int categoryCount,
            ref int count, ref int nextId, int capacity)
        {
            Console.WriteLine("1 — додати прочитане до наявних записів");
            Console.WriteLine("2 — замінити прочитаним усе сховище");
            bool replace = ReadInt("Режим імпорту: ", 1, 2) == 2;

            if (replace && count > 0
                        && !AskYesNo($"Усі наявні записи ({count}) буде замінено. Продовжити?"))
            {
                Console.WriteLine("Імпорт скасовано.");
                return;
            }

            string path = AskCsvPath();
            string[] lines = ReadCsvLines(path);
            if (lines == null)
                return;
            
            int[] newIds = new int[capacity];
            string[] newClients = new string[capacity];
            string[] newDevices = new string[capacity];
            string[] newFaults = new string[capacity];
            DateTime[] newAccepted = new DateTime[capacity];
            DateTime[] newDelivered = new DateTime[capacity];
            double[] newCosts = new double[capacity];
            int[] newStatusIds = new int[capacity];
            int newCount = 0;
            
            int read = 0;
            int rejected = 0;
            int overflow = 0;
            int[] rejectedLines = new int[RejectLimit];
            string[] rejectedReasons = new string[RejectLimit];
            
            int existing = replace ? 0 : count;
            string[] fields = new string[20];

            for (int i = 0; i < lines.Length; i++)
            {
                int lineNumber = i + 1;

                if (lines[i].Trim().Length == 0)
                    continue;

                int fieldCount = SplitCsvLine(lines[i], fields);
                
                if (i == 0 && fieldCount >= 1 && !int.TryParse(fields[0].Trim(), out _))
                    continue;

                read++;

                string reason = "";
                string error = "";
                int id = 0;
                int statusId = 0;
                double cost = 0;
                DateTime acceptedDate = DateTime.MinValue;
                DateTime deliveredDate = DateTime.MinValue;
                
                if (fieldCount == -1)
                    reason = "незакриті лапки";
                else if (fieldCount != 8)
                    reason = $"полів {fieldCount} замість 8";
                else if (!int.TryParse(fields[0].Trim(), NumberStyles.Integer, 
                             CultureInfo.InvariantCulture, out id) || id < 1)
                    reason = $"«{fields[0]}» не є додатним номером";
                else if (FindIndexById(ids, existing, id) != -1)
                    reason = $"номер {id} уже є у сховищі";
                else if (FindIndexById(newIds, newCount, id) != -1)
                    reason = $"номер {id} повторюється у файлі";
                else if (!IsValidText(Normalize(fields[1]), 2, 60, true, out error))
                    reason = "клієнт: " + error;
                else if (!IsValidText(Normalize(fields[2]), 2, 50, false, out error))
                    reason = "пристрій: " + error;
                else if (!IsValidText(Normalize(fields[3]), 3, 80, false, out error))
                    reason = "несправність: " + error;
                else if (!DateTime.TryParseExact(fields[4].Trim(), "dd.MM.yyyy",
                             CultureInfo.InvariantCulture, DateTimeStyles.None, out acceptedDate))
                    reason = $"дата прийому «{fields[4]}» не існує або має не той формат";
                else if (fields[5].Trim().Length > 0
                         && !DateTime.TryParseExact(fields[5].Trim(), "dd.MM.yyyy",
                             CultureInfo.InvariantCulture, DateTimeStyles.None, out deliveredDate))
                    reason = $"дата видачі «{fields[5]}» не існує або має не той формат";
                else if (deliveredDate != DateTime.MinValue && deliveredDate < acceptedDate)
                    reason = "дата видачі раніша за дату прийому";
                else if (!double.TryParse(fields[6].Trim(), NumberStyles.Float,
                             CultureInfo.InvariantCulture, out cost) || cost < 0 || cost > 1000000)
                    reason = $"вартість «{fields[6]}» некоректна";
                else if (!int.TryParse(fields[7].Trim(), NumberStyles.Integer,
                             CultureInfo.InvariantCulture, out statusId)
                         || FindCategoryIndex(categoryIds, categoryCount, statusId) == -1)
                    reason = $"код статусу «{fields[7]}» відсутній у довіднику";
                
                if (reason.Length > 0)
                {
                    Reject(rejectedLines, rejectedReasons, ref rejected, lineNumber, reason);
                    continue;
                }
                
                if (newCount == capacity)
                {
                    overflow++;
                    continue;
                }
                
                newIds[newCount] = id;
                newClients[newCount] = Normalize(fields[1]);
                newDevices[newCount] = Normalize(fields[2]);
                newFaults[newCount] = Normalize(fields[3]);
                newAccepted[newCount] = acceptedDate;
                newDelivered[newCount] = deliveredDate;
                newCosts[newCount] = cost;
                newStatusIds[newCount] = statusId;
                newCount++;
            }
            
            if (replace && newCount == 0)
            {
                PrintImportReport(read, 0, rejected, rejectedLines, rejectedReasons, overflow);
                Console.WriteLine("Жодного коректного запису: наявні дані не змінено.");
                return;
            }
            
            if (replace)
            {
                count = 0;
                nextId = 1;
            }
            int free = capacity - count;
            int fit = newCount < free ? newCount : free;
            for (int i = 0; i < fit; i++)
            {
                ids[count] = newIds[i];
                clients[count] = newClients[i];
                devices[count] = newDevices[i];
                faults[count] = newFaults[i];
                accepted[count] = newAccepted[i];
                delivered[count] = newDelivered[i];
                costs[count] = newCosts[i];
                statusIds[count] = newStatusIds[i];
                count++;

                if (newIds[i] >= nextId)
                    nextId = newIds[i] + 1;
            }

            if (fit > 0 || replace)
                unsavedChanges = true;
            
            int notFit = overflow + (newCount - fit);

            Console.WriteLine(replace ? "Режим: заміна сховища." : "Режим: додавання до наявних.");
            PrintImportReport(read, fit, rejected, rejectedLines, rejectedReasons, notFit);
        }

        static void PrintImportReport(int read, int accepted, int rejected,
            int[] rejectedLines, string[] rejectedReasons, int notFit)
        {
            Console.WriteLine($"Прочитано рядків: {read}");
            Console.WriteLine($"Прийнято: {accepted}");
            Console.WriteLine($"Відкинуто: {rejected}");

            if (notFit > 0)
                Console.WriteLine($"Не вмістилося у сховище: {notFit}");
            
            int shown = rejected < rejectedLines.Length ? rejected : rejectedLines.Length;
            for (int i = 0; i < shown; i++)
                Console.WriteLine($"  рядок {rejectedLines[i]}: {rejectedReasons[i]}");

            if (rejected > shown)
                Console.WriteLine($"  ...і ще {rejected - shown} рядків (список обмежено {shown}).");
        }
    }
}
