using System.Text;

namespace SynchronizationEventsHomework;

internal static class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        while (true)
        {
            Console.WriteLine("\n1. Пари чисел, суми та добутки");
            Console.WriteLine("2. Кінцева зупинка (один маршрут)");
            Console.WriteLine("3. Кінцева зупинка (декілька маршрутів)");
            Console.WriteLine("4. Проміжна зупинка");
            Console.WriteLine("0. Вихід");

            switch (Console.ReadLine())
            {
                case "1":
                    Console.Write("Кількість пар: ");
                    if (int.TryParse(Console.ReadLine(), out int count) && count > 0)
                        NumberPairs.Run(count);
                    else
                        Console.WriteLine("Введіть додатне ціле число.");
                    break;
                case "2": BusSimulation.RunTerminal(); break;
                case "3": BusSimulation.RunMultipleRoutes(); break;
                case "4": BusSimulation.RunIntermediateStop(); break;
                case "0":
                case null: return;
                default: Console.WriteLine("Оберіть пункт від 0 до 4."); break;
            }
        }
    }
}
