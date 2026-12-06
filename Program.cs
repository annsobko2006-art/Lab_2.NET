using System;
using System.Collections.Generic;
using System.Globalization;

namespace Lab2_BankAccounts
{
    // Власний клас винятку з трьома стандартними конструкторами
    public class InsufficientFundsException : Exception
    {
        public InsufficientFundsException() { }

        public InsufficientFundsException(string message) : base(message) { }

        public InsufficientFundsException(string message, Exception inner) : base(message, inner) { }
    }

    // Базовий клас рахунку з інкапсуляцією та інтерфейсом IComparable<BankAccount>
    public abstract class BankAccount : IComparable<BankAccount>
    {
        private string _owner = string.Empty;
        private double _balance;

        public string Owner
        {
            get => _owner;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Ім'я власника рахунку не може бути порожнім.", nameof(Owner));
                }

                _owner = value.Trim();
            }
        }

        public double Balance
        {
            get => _balance;
            protected set => _balance = value;
        }

        public abstract string AccountTypeName { get; }

        protected BankAccount(string owner, double initialBalance)
        {
            Owner = owner;
            ValidateInitialBalance(initialBalance);
            _balance = initialBalance;
        }

        protected virtual void ValidateInitialBalance(double initialBalance)
        {
            if (initialBalance < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initialBalance),
                    "Початковий баланс для цього типу рахунку не може бути від'ємним.");
            }
        }

        public virtual void Deposit(double amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Сума поповнення має бути додатною.");
            }

            _balance += amount;
        }

        // Базова віртуальна реалізація зняття коштів
        public virtual void Withdraw(double amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Сума зняття має бути додатною.");
            }

            if (amount > _balance)
            {
                throw new InsufficientFundsException(
                    $"Недостатньо коштів на рахунку {Owner}: спроба зняти {amount:F2} при поточному балансі {_balance:F2}.");
            }

            _balance -= amount;
        }

        // Природний порядок — за зростанням балансу (для спадання використаємо зворотний компаратор)
        public int CompareTo(BankAccount? other)
        {
            if (other is null)
            {
                return 1;
            }

            return Balance.CompareTo(other.Balance);
        }

        public virtual string GetSummary()
        {
            return $"[{AccountTypeName}] Власник: {Owner} | Баланс: {Balance:F2}";
        }
    }

    // Похідний клас 1: Ощадний рахунок
    public class SavingsAccount : BankAccount
    {
        private double _minimumBalance;

        public double MinimumBalance
        {
            get => _minimumBalance;
            set
            {
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(MinimumBalance),
                        "Мінімальний залишок не може бути від'ємним.");
                }

                _minimumBalance = value;
            }
        }

        public override string AccountTypeName => "Ощадний рахунок";

        public SavingsAccount(string owner, double initialBalance, double minimumBalance)
            : base(owner, initialBalance)
        {
            MinimumBalance = minimumBalance;

            if (Balance < MinimumBalance)
            {
                throw new ArgumentException(
                    $"Початковий баланс ({Balance:F2}) не може бути меншим за мінімальний залишок ({MinimumBalance:F2}).");
            }
        }

        // Дозволяє зняття, якщо після нього Balance >= MinimumBalance (включно з рівністю)
        public override void Withdraw(double amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Сума зняття має бути додатною.");
            }

            double resultingBalance = Balance - amount;

            if (resultingBalance < MinimumBalance)
            {
                throw new InsufficientFundsException(
                    $"Операцію відхилено: після зняття {amount:F2} баланс складе {resultingBalance:F2}, " +
                    $"що нижче мінімального залишку {MinimumBalance:F2}.");
            }

            Balance = resultingBalance;
        }

        public override string GetSummary()
        {
            return $"{base.GetSummary()} | Мін. залишок: {MinimumBalance:F2}";
        }
    }

    // Похідний клас 2: Поточний рахунок з овердрафтом
    public class CheckingAccount : BankAccount
    {
        private double _overdraftLimit;

        public double OverdraftLimit
        {
            get => _overdraftLimit;
            set
            {
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(OverdraftLimit),
                        "Ліміт овердрафту не може бути від'ємним.");
                }

                _overdraftLimit = value;
            }
        }

        public override string AccountTypeName => "Поточний рахунок";

        public CheckingAccount(string owner, double initialBalance, double overdraftLimit)
            : base(owner, initialBalance)
        {
            OverdraftLimit = overdraftLimit;

            if (Balance < -OverdraftLimit)
            {
                throw new ArgumentException(
                    $"Початковий баланс ({Balance:F2}) не може бути меншим за ліміт овердрафту ({-OverdraftLimit:F2}).");
            }
        }

        protected override void ValidateInitialBalance(double initialBalance)
        {
            // Для поточного рахунку дозволяємо від'ємний баланс у межах -OverdraftLimit (перевіримо після встановлення ліміту)
        }

        // Дозволяє зняття, якщо після нього Balance >= -OverdraftLimit (включно з рівністю)
        public override void Withdraw(double amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Сума зняття має бути додатною.");
            }

            double resultingBalance = Balance - amount;
            double allowedFloor = -OverdraftLimit;

            if (resultingBalance < allowedFloor)
            {
                throw new InsufficientFundsException(
                    $"Операцію відхилено: після зняття {amount:F2} баланс складе {resultingBalance:F2}, " +
                    $"що нижче допустимої межі овердрафту {allowedFloor:F2}.");
            }

            Balance = resultingBalance;
        }

        public override string GetSummary()
        {
            return $"{base.GetSummary()} | Ліміт овердрафту: {OverdraftLimit:F2} (мін. баланс: {-OverdraftLimit:F2})";
        }
    }

    internal class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.InputEncoding = System.Text.Encoding.UTF8;

            // Поліморфна колекція об'єктів базового типу з початковими даними
            List<BankAccount> accounts = new()
            {
                new SavingsAccount("Олена Коваль", 5000, 1000),
                new CheckingAccount("Максим Бондар", 1500, 2000),
                new SavingsAccount("Ірина Ткаченко", 8200, 1500)
            };

            bool isRunning = true;

            while (isRunning)
            {
                Console.WriteLine("\n=== Банківська система (Варіант 4) ===");
                Console.WriteLine("1. Вихід");
                Console.WriteLine("2. Додати рахунок");
                Console.WriteLine("3. Поповнити рахунок");
                Console.WriteLine("4. Зняти кошти з рахунка");
                Console.WriteLine("5. Показати список усіх рахунків (за спаданням балансу)");

                int choice = ReadInt("Оберіть пункт меню (1-5): ", 1, 5);

                isRunning = choice switch
                {
                    1 => false,
                    2 => HandleAddAccount(accounts),
                    3 => HandleDeposit(accounts),
                    4 => HandleWithdraw(accounts),
                    5 => HandleShowSortedAccounts(accounts),
                    _ => true
                };
            }

            Console.WriteLine("Роботу завершено.");
        }

        private static bool HandleAddAccount(List<BankAccount> accounts)
        {
            Console.WriteLine("\n--- Додавання нового рахунку ---");
            Console.WriteLine("1. Ощадний рахунок");
            Console.WriteLine("2. Поточний рахунок");

            int typeChoice = ReadInt("Оберіть тип рахунку (1-2): ", 1, 2);
            string owner = ReadNonEmptyString("Введіть ПІБ / назву власника: ");
            double initialBalance = ReadDouble("Введіть початковий баланс: ");

            try
            {
                BankAccount account;

                if (typeChoice == 1)
                {
                    double minBalance = ReadDouble("Введіть мінімальний залишок (MinimumBalance): ");
                    account = new SavingsAccount(owner, initialBalance, minBalance);
                }
                else
                {
                    double overdraftLimit = ReadDouble("Введіть ліміт овердрафту (OverdraftLimit): ");
                    account = new CheckingAccount(owner, initialBalance, overdraftLimit);
                }

                accounts.Add(account);
                Console.WriteLine("Рахунок успішно додано: " + account.GetSummary());
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine($"Помилка діапазону значень: {ex.Message}");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"Помилка коректності даних: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Непередбачена помилка: {ex.Message}");
            }

            return true;
        }

        private static bool HandleDeposit(List<BankAccount> accounts)
        {
            if (!TrySelectAccount(accounts, "\n--- Поповнення рахунку ---", out BankAccount? selected))
            {
                return true;
            }

            double amount = ReadDouble("Введіть суму поповнення: ");

            try
            {
                selected!.Deposit(amount);
                Console.WriteLine($"Рахунок поповнено. Новий стан: {selected.GetSummary()}");
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine($"Помилка суми: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка під час поповнення: {ex.Message}");
            }

            return true;
        }

        private static bool HandleWithdraw(List<BankAccount> accounts)
        {
            if (!TrySelectAccount(accounts, "\n--- Зняття коштів ---", out BankAccount? selected))
            {
                return true;
            }

            double amount = ReadDouble("Введіть суму для зняття: ");

            try
            {
                // Поліморфний виклик override-методу Withdraw залежно від типу рахунку
                selected!.Withdraw(amount);
                Console.WriteLine($"Кошти знято успішно. Новий стан: {selected.GetSummary()}");
            }
            catch (InsufficientFundsException ex)
            {
                Console.WriteLine($"Відмова у проведенні операції: {ex.Message}");
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine($"Помилка вхідних даних: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Непередбачена помилка: {ex.Message}");
            }

            return true;
        }

        private static bool HandleShowSortedAccounts(List<BankAccount> accounts)
        {
            Console.WriteLine("\n--- Список усіх рахунків (за спаданням балансу) ---");

            if (accounts.Count == 0)
            {
                Console.WriteLine("Список рахунків порожній.");
                return true;
            }

            // Копіюємо список, щоб сортування не змінювало порядок у вихідному списку без потреби,
            // але при цьому використовуємо IComparable<BankAccount> через CompareTo
            List<BankAccount> sorted = new(accounts);
            sorted.Sort((a, b) => b.CompareTo(a));

            for (int i = 0; i < sorted.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {sorted[i].GetSummary()}");
            }

            return true;
        }

        private static bool TrySelectAccount(List<BankAccount> accounts, string title, out BankAccount? selectedAccount)
        {
            Console.WriteLine(title);
            selectedAccount = null;

            if (accounts.Count == 0)
            {
                Console.WriteLine("Немає доступних рахунків. Спочатку додайте рахунок у пункті 2.");
                return false;
            }

            for (int i = 0; i < accounts.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {accounts[i].GetSummary()}");
            }

            int index = ReadInt($"Оберіть номер рахунку (1-{accounts.Count}): ", 1, accounts.Count);
            selectedAccount = accounts[index - 1];
            return true;
        }

        private static string ReadNonEmptyString(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();

                if (!string.IsNullOrWhiteSpace(input))
                {
                    return input.Trim();
                }

                Console.WriteLine("Значення не може бути порожнім. Спробуйте ще раз.");
            }
        }

        private static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();

                if (int.TryParse(input, out int value) && value >= min && value <= max)
                {
                    return value;
                }

                Console.WriteLine($"Некоректне введення. Введіть ціле число від {min} до {max}.");
            }
        }

        private static double ReadDouble(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                {
                    Console.WriteLine("Введення не може бути порожнім. Введіть число.");
                    continue;
                }

                // Підтримуємо і кому, і крапку як роздільник дробової частини
                string normalized = input.Trim().Replace(',', '.');

                if (double.TryParse(
                        normalized,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out double value) && !double.IsNaN(value) && !double.IsInfinity(value))
                {
                    return value;
                }

                Console.WriteLine("Некоректне числове значення. Спробуйте ще раз.");
            }
        }
    }
}