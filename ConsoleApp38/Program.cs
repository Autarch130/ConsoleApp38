using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace AdvancedSystems
{
    public class Money
    {
        public decimal Amount { get; private set; }
        public string Currency { get; private set; }

        private static readonly Dictionary<string, decimal> ExchangeRates = new Dictionary<string, decimal>
        {
            { "USD", 1.0m },
            { "EUR", 1.1m },
            { "RUB", 0.013m },
            { "GBP", 1.3m }
        };

        public Money(decimal amount, string currency)
        {
            Amount = amount;
            Currency = currency.ToUpper();
        }

        private decimal ToUSD() => Amount * ExchangeRates[Currency];
        private static Money FromUSD(decimal usdAmount, string targetCurrency) =>
            new Money(usdAmount / ExchangeRates[targetCurrency], targetCurrency);

        public static Money operator +(Money a, Money b)
        {
            decimal totalUSD = a.ToUSD() + b.ToUSD();
            return FromUSD(totalUSD, a.Currency);
        }

        public static Money operator -(Money a, Money b)
        {
            decimal totalUSD = a.ToUSD() - b.ToUSD();
            return FromUSD(totalUSD, a.Currency);
        }

        public static bool operator >(Money a, Money b) => a.ToUSD() > b.ToUSD();
        public static bool operator <(Money a, Money b) => a.ToUSD() < b.ToUSD();
        public static bool operator >=(Money a, Money b) => a.ToUSD() >= b.ToUSD();
        public static bool operator <=(Money a, Money b) => a.ToUSD() <= b.ToUSD();

        public override string ToString() => $"{Amount:F2} {Currency}";
    }

    public class Transaction
    {
        public decimal Amount { get; set; }
        public string Category { get; set; }
        public DateTime Date { get; set; }
        public bool IsExpense { get; set; }
        public string Description { get; set; }

        public override string ToString() =>
            $"{(IsExpense ? "-" : "+")}{Amount} | {Category} | {Date:d} | {Description}";
    }

    public delegate bool TransactionFilter(Transaction t);

    public class SmartWallet
    {
        private Dictionary<string, List<Transaction>> _transactions = new Dictionary<string, List<Transaction>>();
        private Dictionary<string, Money> _categoryLimits = new Dictionary<string, Money>();

        public event Action<string, decimal, decimal> BudgetExceeded;

        public void SetCategoryLimit(string category, Money limit)
        {
            _categoryLimits[category] = limit;
            if (!_transactions.ContainsKey(category))
                _transactions[category] = new List<Transaction>();
        }

        public void AddTransaction(Transaction t)
        {
            if (!_transactions.ContainsKey(t.Category))
                _transactions[t.Category] = new List<Transaction>();

            _transactions[t.Category].Add(t);
            CheckBudget(t.Category);
        }

        private void CheckBudget(string category)
        {
            if (!_categoryLimits.ContainsKey(category)) return;

            decimal spent = _transactions[category]
                .Where(t => t.IsExpense)
                .Sum(t => t.Amount);

            decimal limit = _categoryLimits[category].Amount;

            if (spent > limit)
                BudgetExceeded?.Invoke(category, spent, limit);
        }

        public List<Transaction> FilterTransactions(TransactionFilter filter)
        {
            return _transactions.Values
                .SelectMany(list => list)
                .Where(t => filter(t))
                .ToList();
        }

        public void PrintAll()
        {
            foreach (var kvp in _transactions)
            {
                Console.WriteLine($"\n=== {kvp.Key} ===");
                foreach (var t in kvp.Value)
                    Console.WriteLine($"  {t}");
            }
        }
    }

    public class Stats
    {
        public int Strength { get; set; }
        public int Dexterity { get; set; }
        public int Intelligence { get; set; }

        public Stats(int str, int dex, int intel)
        {
            Strength = str;
            Dexterity = dex;
            Intelligence = intel;
        }

        public static Stats operator +(Stats a, Stats b) =>
            new Stats(a.Strength + b.Strength, a.Dexterity + b.Dexterity, a.Intelligence + b.Intelligence);

        public override string ToString() => $"STR:{Strength} DEX:{Dexterity} INT:{Intelligence}";
    }

    public class Item
    {
        public string Name { get; set; }
        public Stats BonusStats { get; set; }

        public Item(string name, Stats bonus)
        {
            Name = name;
            BonusStats = bonus;
        }

        public override string ToString() => $"{Name} [{BonusStats}]";
    }

    public class BaseEntity
    {
        public string Name { get; set; }
        public Stats BaseStats { get; set; }
        public Stats CurrentStats { get; private set; }
        public int MaxHealth { get; set; }
        public int CurrentHealth { get; private set; }
        public int Initiative => BaseStats.Dexterity + CurrentStats.Dexterity;
        public bool IsAlive => CurrentHealth > 0;

        public event Action<BaseEntity, int, int> OnHealthChanged;
        public event Action<BaseEntity> OnDeath;

        public BaseEntity(string name, Stats stats, int maxHealth)
        {
            Name = name;
            BaseStats = stats;
            CurrentStats = stats;
            MaxHealth = maxHealth;
            CurrentHealth = maxHealth;
        }

        public void EquipItem(Item item)
        {
            CurrentStats += item.BonusStats;
            Console.WriteLine($"{Name} экипировал {item.Name}. Статы: {CurrentStats}");
        }

        public void TakeDamage(int damage)
        {
            if (!IsAlive) return;
            int oldHealth = CurrentHealth;
            CurrentHealth = Math.Max(0, CurrentHealth - damage);
            OnHealthChanged?.Invoke(this, oldHealth, CurrentHealth);
            if (CurrentHealth == 0) OnDeath?.Invoke(this);
        }

        public void Heal(int amount)
        {
            if (!IsAlive) return;
            int oldHealth = CurrentHealth;
            CurrentHealth = Math.Min(MaxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(this, oldHealth, CurrentHealth);
        }

        public override string ToString() => $"{Name} | HP:{CurrentHealth}/{MaxHealth} | {CurrentStats} | Initiative:{Initiative}";
    }

    public class CombatSystem
    {
        private List<BaseEntity> _combatants = new List<BaseEntity>();

        public event Action<string> OnCombatLog;

        public void AddCombatant(BaseEntity entity)
        {
            _combatants.Add(entity);
            entity.OnDeath += (e) =>
            {
                _combatants.Remove(e);
                OnCombatLog?.Invoke($"{e.Name} погибает!");
            };
            entity.OnHealthChanged += (e, oldHp, newHp) =>
                OnCombatLog?.Invoke($"{e.Name}: HP {oldHp} -> {newHp}");
        }

        public List<BaseEntity> GetTurnOrder()
        {
            return _combatants
                .Where(e => e.IsAlive)
                .OrderByDescending(e => e.Initiative)
                .ToList();
        }

        public void ExecuteAbility(BaseEntity user, BaseEntity target, Action<BaseEntity> ability)
        {
            if (!user.IsAlive)
            {
                OnCombatLog?.Invoke($"{user.Name} не может действовать (мёртв)");
                return;
            }
            OnCombatLog?.Invoke($"{user.Name} использует способность на {target.Name}");
            ability(target);
        }
    }

    public static class Abilities
    {
        public static void Strike(BaseEntity target)
        {
            int damage = 15;
            Console.WriteLine($"  Удар наносит {damage} урона");
            target.TakeDamage(damage);
        }

        public static void Heal(BaseEntity target)
        {
            int healAmount = 20;
            Console.WriteLine($"  Лечение восстанавливает {healAmount} HP");
            target.Heal(healAmount);
        }

        public static void Fireball(BaseEntity target)
        {
            int damage = 30;
            Console.WriteLine($"  Огненный шар наносит {damage} урона");
            target.TakeDamage(damage);
        }
    }

    public static class SoundManager
    {
        public static void OnEntityDeath(BaseEntity entity)
        {
            Console.WriteLine($"[ЗВУК] Крик смерти {entity.Name}!");
        }
    }

    public class Product
    {
        public string Name { get; set; }
        public string SKU { get; set; }
        public double Weight { get; set; }
        public DateTime ExpiryDate { get; set; }

        public override string ToString() => $"{Name} (SKU:{SKU})";
    }

    public class ProductBatch
    {
        public Product Product { get; set; }
        public int Quantity { get; set; }
        public decimal PricePerUnit { get; set; }

        public decimal TotalValue => Quantity * PricePerUnit;

        public ProductBatch(Product product, int qty, decimal price)
        {
            Product = product;
            Quantity = qty;
            PricePerUnit = price;
        }

        public static ProductBatch operator +(ProductBatch a, ProductBatch b)
        {
            if (a.Product.SKU != b.Product.SKU)
                throw new InvalidOperationException("Нельзя объединить партии разных товаров!");

            int totalQty = a.Quantity + b.Quantity;
            decimal avgPrice = (a.TotalValue + b.TotalValue) / totalQty;

            return new ProductBatch(a.Product, totalQty, avgPrice);
        }

        public override string ToString() =>
            $"{Product.Name}: {Quantity} шт. по {PricePerUnit:F2} ₽ (сумма: {TotalValue:F2} ₽)";
    }

    public class SmartWarehouse
    {
        public ObservableCollection<ProductBatch> Inventory { get; } = new ObservableCollection<ProductBatch>();
        private Dictionary<string, int> _criticalLevels = new Dictionary<string, int>();

        public event Action<ProductBatch, int> LowStockWarning;

        public SmartWarehouse()
        {
            Inventory.CollectionChanged += (s, e) =>
            {
                Console.WriteLine($"[LOG] Изменение склада: {e.Action}");
                if (e.NewItems != null)
                    foreach (ProductBatch batch in e.NewItems)
                        CheckStockLevel(batch);
            };
        }

        public void SetCriticalLevel(string sku, int minQty) => _criticalLevels[sku] = minQty;

        public void AddBatch(ProductBatch batch)
        {
            var existing = Inventory.FirstOrDefault(b => b.Product.SKU == batch.Product.SKU);
            if (existing != null)
            {
                Inventory.Remove(existing);
                Inventory.Add(existing + batch);
            }
            else
            {
                Inventory.Add(batch);
            }
        }

        public void RemoveQuantity(string sku, int qty)
        {
            var batch = Inventory.FirstOrDefault(b => b.Product.SKU == sku);
            if (batch == null) throw new Exception("Товар не найден");
            if (batch.Quantity < qty) throw new Exception("Недостаточно товара");

            Inventory.Remove(batch);
            if (batch.Quantity > qty)
                Inventory.Add(new ProductBatch(batch.Product, batch.Quantity - qty, batch.PricePerUnit));
        }

        private void CheckStockLevel(ProductBatch batch)
        {
            if (_criticalLevels.TryGetValue(batch.Product.SKU, out int minQty) && batch.Quantity < minQty)
                LowStockWarning?.Invoke(batch, minQty);
        }

        public void SortBy(Comparison<ProductBatch> comparison)
        {
            var sorted = Inventory.OrderBy(b => b, Comparer<ProductBatch>.Create(comparison)).ToList();
            Inventory.Clear();
            foreach (var batch in sorted) Inventory.Add(batch);
        }

        public void PrintInventory()
        {
            Console.WriteLine("\n=== СКЛАД ===");
            foreach (var batch in Inventory)
                Console.WriteLine($"  {batch}");
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("========== 01 УМНЫЙ КОШЕЛЕК ==========");
            DemoWallet();
            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
            Console.Clear();

            Console.WriteLine("========== 02 RPG-СРАЖЕНИЕ ==========");
            DemoCombat();
            Console.WriteLine("\nНажмите любую клавишу для продолжения...");
            Console.ReadKey();
            Console.Clear();

            Console.WriteLine("========== 03 РЕАКТИВНЫЙ СКЛАД ==========");
            DemoWarehouse();
            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        static void DemoWallet()
        {
            var wallet = new SmartWallet();
            wallet.SetCategoryLimit("Еда", new Money(5000, "RUB"));
            wallet.BudgetExceeded += (cat, spent, limit) =>
                Console.WriteLine($"[ПРЕВЫШЕНИЕ] {cat}: потрачено {spent} при лимите {limit}");

            wallet.AddTransaction(new Transaction { Amount = 3000, Category = "Еда", IsExpense = true, Description = "Продукты" });
            wallet.AddTransaction(new Transaction { Amount = 2500, Category = "Еда", IsExpense = true, Description = "Ресторан" });
            wallet.AddTransaction(new Transaction { Amount = 15000, Category = "Зарплата", IsExpense = false, Description = "Аванс" });

            Console.WriteLine("\nВсе транзакции:");
            wallet.PrintAll();

            TransactionFilter bigExpenses = t => t.IsExpense && t.Amount > 1000;
            var filtered = wallet.FilterTransactions(bigExpenses);
            Console.WriteLine("\nРасходы > 1000:");
            filtered.ForEach(t => Console.WriteLine($"  {t}"));

            Money usd = new Money(100, "USD");
            Money eur = new Money(50, "EUR");
            Money sum = usd + eur;
            Console.WriteLine($"\nКонвертация валют: {usd} + {eur} = {sum}");

            Money budget1 = new Money(100, "USD");
            Money budget2 = new Money(90, "EUR");
            Console.WriteLine($"Сравнение бюджетов: {budget1} > {budget2} ? {budget1 > budget2}");
        }

        static void DemoCombat()
        {
            var combat = new CombatSystem();
            combat.OnCombatLog += Console.WriteLine;

            var warrior = new BaseEntity("Артур", new Stats(18, 12, 8), 100);
            var mage = new BaseEntity("Гендальф", new Stats(6, 10, 20), 70);

            warrior.OnDeath += SoundManager.OnEntityDeath;
            mage.OnDeath += SoundManager.OnEntityDeath;

            warrior.EquipItem(new Item("Меч", new Stats(5, 0, 0)));
            mage.EquipItem(new Item("Посох", new Stats(0, 0, 5)));

            combat.AddCombatant(warrior);
            combat.AddCombatant(mage);

            Console.WriteLine("\nОчередь ходов:");
            combat.GetTurnOrder().ForEach(e => Console.WriteLine($"  {e}"));

            Console.WriteLine("\nБой начинается:");
            combat.ExecuteAbility(warrior, mage, Abilities.Strike);
            combat.ExecuteAbility(mage, warrior, Abilities.Fireball);
            combat.ExecuteAbility(warrior, mage, Abilities.Strike);
            combat.ExecuteAbility(mage, mage, Abilities.Heal);

            Console.WriteLine("\nСостояние после боя:");
            Console.WriteLine($"  {warrior}");
            Console.WriteLine($"  {mage}");
        }

        static void DemoWarehouse()
        {
            var warehouse = new SmartWarehouse();
            warehouse.LowStockWarning += (batch, min) =>
                Console.WriteLine($"[НИЗКИЙ ОСТАТОК] {batch.Product.Name}: {batch.Quantity} шт. (мин: {min})");

            var apple = new Product { Name = "Яблоки", SKU = "APP001", Weight = 0.2, ExpiryDate = DateTime.Now.AddDays(10) };
            var milk = new Product { Name = "Молоко", SKU = "MLK001", Weight = 1.0, ExpiryDate = DateTime.Now.AddDays(5) };

            warehouse.SetCriticalLevel("APP001", 100);
            warehouse.SetCriticalLevel("MLK001", 20);

            warehouse.AddBatch(new ProductBatch(apple, 50, 40));
            warehouse.AddBatch(new ProductBatch(milk, 15, 80));
            warehouse.PrintInventory();

            warehouse.AddBatch(new ProductBatch(apple, 70, 50));
            warehouse.PrintInventory();

            Console.WriteLine("\nСортировка по цене за единицу (убыв.):");
            warehouse.SortBy((a, b) => b.PricePerUnit.CompareTo(a.PricePerUnit));
            warehouse.PrintInventory();

            Console.WriteLine("\nСписание 5 единиц молока:");
            warehouse.RemoveQuantity("MLK001", 5);
            warehouse.PrintInventory();
        }
    }
}