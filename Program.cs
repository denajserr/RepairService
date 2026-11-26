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
                        Console.WriteLine("Перегляд заявок буде реалізовано в секції 3.");
                        break;
                    case "2":
                        Console.WriteLine("Додавання заявки буде реалізовано в секції 2.");
                        break;
                    case "3":
                        Console.WriteLine("Приклади заявок буде додано в секції 4.");
                        break;
                    case "4":
                        Console.WriteLine("Підсумок буде реалізовано в секції 4.");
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
    }
}
