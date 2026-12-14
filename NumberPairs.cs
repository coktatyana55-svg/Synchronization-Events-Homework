using System.Collections.Concurrent;
using System.Globalization;

namespace SynchronizationEventsHomework;

internal static class NumberPairs
{
    /*
    Завдання 1
    Створіть додаток, що використовує механізм подій. Створіть у коді додатка кілька
    потоків. Перший потік генерує і зберігає у файл деяку кількість пар чисел.
    Другий потік очікує завершення генерації, після чого підраховує суму кожної пари.
    Результат записується у файл. Третій потік теж очікує завершення генерації,
    після чого підраховує добуток кожної пари. Результат записується у файл.
    */
    public static void Run(int count)
    {
        string directory = Path.Combine(Environment.CurrentDirectory, "Results");
        Directory.CreateDirectory(directory);
        string pairs = Path.Combine(directory, "pairs.txt");
        string sums = Path.Combine(directory, "sums.txt");
        string products = Path.Combine(directory, "products.txt");

        using var generated = new ManualResetEvent(false);
        var errors = new ConcurrentQueue<Exception>();
        bool success = false;

        var generator = new Thread(() =>
        {
            try
            {
                using (var writer = new StreamWriter(pairs))
                {
                    for (int i = 0; i < count; i++)
                        writer.WriteLine($"{Random.Shared.Next(1, 101)} {Random.Shared.Next(1, 101)}");
                }
                success = true;
            }
            catch (Exception ex)
            {
                errors.Enqueue(ex);
            }
            finally
            {
                generated.Set();
            }
        });

        var sumThread = new Thread(() => Calculate(generated, () => success, pairs, sums, (a, b) => a + b, errors));
        var productThread = new Thread(() => Calculate(generated, () => success, pairs, products, (a, b) => a * b, errors));

        sumThread.Start();
        productThread.Start();
        generator.Start();

        generator.Join();
        sumThread.Join();
        productThread.Join();

        if (errors.IsEmpty)
        {
            Console.WriteLine($"Згенеровано {count} пар.");
            Console.WriteLine($"Файли результатів: {directory}");
        }
        else
        {
            foreach (var error in errors)
                Console.WriteLine($"Помилка: {error.Message}");
        }
    }

    private static void Calculate(WaitHandle generated, Func<bool> succeeded,
        string source, string destination, Func<int, int, int> operation,
        ConcurrentQueue<Exception> errors)
    {
        generated.WaitOne();
        if (!succeeded()) return;

        try
        {
            using var writer = new StreamWriter(destination);
            foreach (string line in File.ReadLines(source))
            {
                string[] values = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                int a = int.Parse(values[0], CultureInfo.InvariantCulture);
                int b = int.Parse(values[1], CultureInfo.InvariantCulture);
                writer.WriteLine(operation(a, b));
            }
        }
        catch (Exception ex)
        {
            errors.Enqueue(ex);
        }
    }
}
