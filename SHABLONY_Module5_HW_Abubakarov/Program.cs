using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DesignPatternsDemo
{

    public sealed class ConfigurationManager
    {
        private static ConfigurationManager _instance = null;
        private static readonly object _lock = new object();
        private Dictionary<string, string> _settings;

        private ConfigurationManager()
        {
            _settings = new Dictionary<string, string>();
        }

        public static ConfigurationManager GetInstance()
        {
            if (_instance == null)
            {
                lock (_lock)
                {
                    if (_instance == null)
                        _instance = new ConfigurationManager();
                }
            }
            return _instance;
        }

        public void LoadFromFile(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Файл настроек не найден.");

            foreach (var line in File.ReadAllLines(path))
            {
                var parts = line.Split('=');
                if (parts.Length == 2)
                    _settings[parts[0]] = parts[1];
            }
        }

        public void SaveToFile(string path)
        {
            using (var writer = new StreamWriter(path))
            {
                foreach (var kvp in _settings)
                    writer.WriteLine($"{kvp.Key}={kvp.Value}");
            }
        }

        public string GetSetting(string key)
        {
            if (_settings.ContainsKey(key))
                return _settings[key];
            throw new KeyNotFoundException($"Настройка '{key}' не найдена.");
        }

        public void SetSetting(string key, string value)
        {
            _settings[key] = value;
        }
    }

    public class Report
    {
        public string Header { get; set; }
        public string Content { get; set; }
        public string Footer { get; set; }

        public override string ToString()
        {
            return $"{Header}\n{Content}\n{Footer}";
        }
    }

    public interface IReportBuilder
    {
        void SetHeader(string header);
        void SetContent(string content);
        void SetFooter(string footer);
        Report GetReport();
    }

    public class TextReportBuilder : IReportBuilder
    {
        private Report _report = new Report();

        public void SetHeader(string header) => _report.Header = $"*** {header} ***";
        public void SetContent(string content) => _report.Content = content;
        public void SetFooter(string footer) => _report.Footer = $"--- {footer} ---";
        public Report GetReport() => _report;
    }

    public class HtmlReportBuilder : IReportBuilder
    {
        private Report _report = new Report();

        public void SetHeader(string header) => _report.Header = $"<h1>{header}</h1>";
        public void SetContent(string content) => _report.Content = $"<p>{content}</p>";
        public void SetFooter(string footer) => _report.Footer = $"<footer>{footer}</footer>";
        public Report GetReport() => _report;
    }

    public class ReportDirector
    {
        public void ConstructReport(IReportBuilder builder, string header, string content, string footer)
        {
            builder.SetHeader(header);
            builder.SetContent(content);
            builder.SetFooter(footer);
        }
    }


    public interface ICloneable<T>
    {
        T Clone();
    }

    public class Product : ICloneable<Product>
    {
        public string Name { get; set; }
        public double Price { get; set; }

        public Product Clone() => new Product { Name = this.Name, Price = this.Price };

        public override string ToString() => $"{Name} - {Price:C}";
    }

    public class Discount : ICloneable<Discount>
    {
        public string Description { get; set; }
        public double Percent { get; set; }

        public Discount Clone() => new Discount { Description = this.Description, Percent = this.Percent };
    }

    public class Order : ICloneable<Order>
    {
        public List<Product> Products { get; set; } = new List<Product>();
        public double DeliveryCost { get; set; }
        public Discount Discount { get; set; }
        public string PaymentMethod { get; set; }

        public Order Clone()
        {
            var clonedOrder = new Order
            {
                DeliveryCost = this.DeliveryCost,
                Discount = this.Discount?.Clone(),
                PaymentMethod = this.PaymentMethod
            };

            foreach (var product in Products)
                clonedOrder.Products.Add(product.Clone());

            return clonedOrder;
        }

        public double GetTotal()
        {
            double total = DeliveryCost;
            foreach (var p in Products)
                total += p.Price;

            if (Discount != null)
                total -= total * (Discount.Percent / 100);

            return total;
        }

        public override string ToString()
        {
            string productList = string.Join(", ", Products);
            return $"Товары: {productList}\nДоставка: {DeliveryCost:C}\n" +
                   $"Скидка: {Discount?.Description ?? "нет"} ({Discount?.Percent ?? 0}%)\n" +
                   $"Оплата: {PaymentMethod}\nИтого: {GetTotal():C}";
        }
    }


    class Program
    {
        static void Main()
        {
            Console.WriteLine("PATTERN: SINGLETON");
            string configPath = "config.txt";

            Parallel.For(0, 5, i =>
            {
                var config = ConfigurationManager.GetInstance();
                config.SetSetting("User" + i, $"Name{i}");
            });

            var manager = ConfigurationManager.GetInstance();
            manager.SaveToFile(configPath);

            Console.WriteLine("Настройки сохранены в файл:");
            foreach (var key in new[] { "User0", "User1", "User2" })
            {
                Console.WriteLine($"{key}: {manager.GetSetting(key)}");
            }

            Console.WriteLine("\nPATTERN: BUILDER ");
            var director = new ReportDirector();

            IReportBuilder textBuilder = new TextReportBuilder();
            director.ConstructReport(textBuilder, "Отчет за день", "Продажи выросли на 10%", "Конец отчета");
            Console.WriteLine(textBuilder.GetReport());

            IReportBuilder htmlBuilder = new HtmlReportBuilder();
            director.ConstructReport(htmlBuilder, "Daily Report", "Sales increased by 10%", "End of report");
            Console.WriteLine(htmlBuilder.GetReport().ToString());

            Console.WriteLine("\nPATTERN: PROTOTYPE ");
            var baseOrder = new Order
            {
                DeliveryCost = 5.0,
                Discount = new Discount { Description = "Скидка постоянного клиента", Percent = 10 },
                PaymentMethod = "Карта"
            };
            baseOrder.Products.Add(new Product { Name = "Книга", Price = 20 });
            baseOrder.Products.Add(new Product { Name = "Ручка", Price = 3 });

            var clonedOrder = baseOrder.Clone();
            clonedOrder.Products[0].Name = "Учебник";
            clonedOrder.PaymentMethod = "Наличные";

            Console.WriteLine("Исходный заказ:\n" + baseOrder);
            Console.WriteLine("\nКлонированный заказ:\n" + clonedOrder);
        }
    }
}
