namespace SynchronizationEventsHomework;

internal static class BusSimulation
{
    private const int Capacity = 20;
    private const int Hours = 12;
    private const int BusesPerRoute = 4;

    /*
    Завдання 2
    Створіть імітацію роботи автобусної кінцевої зупинки за день. Кількість автобусів
    і їхній розмір за величиною перевезених пасажирів фіксований. Число людей на
    зупинці вибирається випадковим чином. Нове отримане значення потрібно додавати
    до вже наявної кількості на зупинці. При приході автобуса кількість людей на
    зупинці зменшується, оскільки автобус заповнюється пасажирами. Однак, кількість
    пасажирів в автобусі не може бути більшою за максимальне значення. Люди, які
    не помістилися в автобус, залишаються на кінцевій і чекають наступного автобуса.
    У рамках цієї задачі вважаємо, що за маршрутом, у нас їздить автобус тільки з
    одним номером. Наприклад, автобус номер 175. Використовуйте механізм потоків
    і подій. Якщо вам необхідно, використовуйте й інші механізми синхронізації
    */
    public static void RunTerminal() => Run([175], false);

    /*
    Завдання 3
    Додайте можливість роботи автобусів із різними номерами. Кожен пасажир приходить
    на зупинку з бажанням сісти в автобус певного номера. Якщо приходить автобус
    іншого номера, пасажир залишається на зупинці.
    */
    public static void RunMultipleRoutes() => Run([175, 176, 177], false);

    /*
    Завдання 4
    Модифікуйте додаток, зробивши зупинку не кінцевою. Це означає,
    що автобус може приїхати на зупинку з якоюсь кількістю пасажирів на борту.
    */
    public static void RunIntermediateStop() => Run([175, 176, 177], true);

    private static void Run(int[] routes, bool intermediate)
    {
        var station = new BusStop(routes);
        var workers = routes.Select(route => new BusWorker(route, station, intermediate)).ToArray();

        Console.WriteLine($"День 08:00–20:00. Маршрути: {string.Join(", ", routes)}.");
        Console.WriteLine($"Автобусів на маршрут: {BusesPerRoute}, місткість: {Capacity}.");

        foreach (var worker in workers) worker.Thread.Start();

        var passengers = new Thread(() =>
        {
            for (int hour = 0; hour < Hours; hour++)
            {
                foreach (int route in routes)
                    station.AddPassengers(route, Random.Shared.Next(0, 16), 8 + hour);

                if ((hour + 1) % (Hours / BusesPerRoute) == 0)
                {
                    foreach (var worker in workers) worker.Arrival.Set();
                    foreach (var worker in workers) worker.Departure.WaitOne();
                }
            }
        });

        passengers.Start();
        passengers.Join();
        foreach (var worker in workers)
        {
            worker.Thread.Join();
            worker.Dispose();
        }
        station.PrintSummary();
    }

    private sealed class BusWorker : IDisposable
    {
        public AutoResetEvent Arrival { get; } = new(false);
        public AutoResetEvent Departure { get; } = new(false);
        public Thread Thread { get; }

        public BusWorker(int route, BusStop station, bool intermediate)
        {
            Thread = new Thread(() =>
            {
                for (int bus = 1; bus <= BusesPerRoute; bus++)
                {
                    Arrival.WaitOne();
                    int onboard = intermediate ? Random.Shared.Next(0, Capacity + 1) : 0;
                    int leaving = intermediate ? Random.Shared.Next(0, onboard + 1) : 0;
                    station.Board(route, bus, onboard, leaving, Capacity);
                    Departure.Set();
                }
            });
        }

        public void Dispose()
        {
            Arrival.Dispose();
            Departure.Dispose();
        }
    }
}

internal sealed class BusStop
{
    private readonly object gate = new();
    private readonly Dictionary<int, int> waiting;
    private readonly Dictionary<int, int> arrived;
    private readonly Dictionary<int, int> boarded;

    public BusStop(IEnumerable<int> routes)
    {
        waiting = routes.ToDictionary(route => route, _ => 0);
        arrived = routes.ToDictionary(route => route, _ => 0);
        boarded = routes.ToDictionary(route => route, _ => 0);
    }

    public void AddPassengers(int route, int count, int hour)
    {
        lock (gate)
        {
            waiting[route] += count;
            arrived[route] += count;
            Console.WriteLine($"{hour:00}:00 | №{route}: +{count}, очікують {waiting[route]}");
        }
    }

    public void Board(int route, int bus, int onboard, int leaving, int capacity)
    {
        lock (gate)
        {
            int free = capacity - (onboard - leaving);
            int entering = Math.Min(waiting[route], free);
            waiting[route] -= entering;
            boarded[route] += entering;
            int total = onboard - leaving + entering;
            Console.WriteLine($"Автобус {bus} №{route}: на борту {onboard}, вийшло {leaving}, " +
                              $"сіло {entering}, після посадки {total}/{capacity}, очікують {waiting[route]}");
        }
    }

    public void PrintSummary()
    {
        lock (gate)
        {
            Console.WriteLine("Підсумки дня:");
            foreach (int route in waiting.Keys)
                Console.WriteLine($"№{route}: прийшло {arrived[route]}, поїхало {boarded[route]}, залишилося {waiting[route]}");
        }
    }
}
