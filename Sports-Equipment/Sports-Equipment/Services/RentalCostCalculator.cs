using System;
using Sports_Equipment.Entities;

namespace Sports_Equipment.Services
{
    /// <summary>
    /// Период, за который начисляется стоимость проката.
    /// </summary>
    public enum TariffBillingPeriod
    {
        Hourly,
        Daily
    }

    /// <summary>
    /// Определяет период тарификации по названию тарифа и рассчитывает стоимость проката.
    /// Чтобы не менять таблицу Tariff из ЛР1, период тарификации хранится в начале Name:
    /// </summary>
    public static class RentalCostCalculator
    {
        private const string HourlyPrefix = "Почасовой: ";
        private const string DailyPrefix = "Посуточный: ";

        public static string FormatTariffName(string title, TariffBillingPeriod billingPeriod)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("Введите название тарифа.", nameof(title));
            }

            var prefix = billingPeriod switch
            {
                TariffBillingPeriod.Hourly => HourlyPrefix,
                TariffBillingPeriod.Daily => DailyPrefix,
                _ => throw new ArgumentOutOfRangeException(nameof(billingPeriod))
            };

            return prefix + title.Trim();
        }

        public static bool TryGetTariffDetails(
            string storedName,
            out TariffBillingPeriod billingPeriod,
            out string title)
        {
            storedName ??= string.Empty;

            if (storedName.StartsWith(HourlyPrefix, StringComparison.OrdinalIgnoreCase))
            {
                billingPeriod = TariffBillingPeriod.Hourly;
                title = storedName[HourlyPrefix.Length..];
                return true;
            }

            if (storedName.StartsWith(DailyPrefix, StringComparison.OrdinalIgnoreCase))
            {
                billingPeriod = TariffBillingPeriod.Daily;
                title = storedName[DailyPrefix.Length..];
                return true;
            }

            // Поддерживаем и старые тарифы, в названии которых период уже был указан явно.
            try
            {
                billingPeriod = GetBillingPeriod(storedName);
                title = storedName;
                return true;
            }
            catch (InvalidOperationException)
            {
                billingPeriod = default;
                title = storedName;
                return false;
            }
        }

        public static TariffBillingPeriod GetBillingPeriod(string tariffName)
        {
            if (string.IsNullOrWhiteSpace(tariffName))
            {
                throw new InvalidOperationException("У выбранного тарифа не указано название и период тарификации.");
            }

            var normalizedName = tariffName.Trim().ToLowerInvariant();
            var isHourly = normalizedName.Contains("час") || normalizedName.Contains("hour");
            var isDaily = normalizedName.Contains("сут")
                || normalizedName.Contains("день")
                || normalizedName.Contains("днев")
                || normalizedName.Contains("day");

            if (isHourly == isDaily)
            {
                throw new InvalidOperationException(
                    $"Не удалось определить период тарификации по названию '{tariffName}'. " +
                    "Откройте справочник тарифов и выберите «Почасовой» или «Посуточный».");
            }

            return isHourly ? TariffBillingPeriod.Hourly : TariffBillingPeriod.Daily;
        }

        
        public static decimal Calculate(
            Tariff tariff,
            DateTime issueDate,
            DateTime returnDate)
        {
            ArgumentNullException.ThrowIfNull(tariff);

            if (returnDate <= issueDate)
            {
                throw new InvalidOperationException("Дата и время возврата должны быть позже даты и времени выдачи.");
            }


            if (tariff.Price < 0)
            {
                throw new InvalidOperationException("Цена тарифа не может быть отрицательной.");
            }

            var billingPeriod = GetBillingPeriod(tariff.Name);
            var duration = returnDate - issueDate;

            var billableUnits = billingPeriod switch
            {
                TariffBillingPeriod.Hourly => (decimal)Math.Ceiling(duration.TotalHours),
                TariffBillingPeriod.Daily => (decimal)Math.Ceiling(duration.TotalDays),
                _ => throw new ArgumentOutOfRangeException(nameof(billingPeriod))
            };

            // Для любого положительного промежутка времени оплачивается минимум один период.
            billableUnits = Math.Max(1m, billableUnits);

            return decimal.Round(
                tariff.Price * billableUnits,
                2,
                MidpointRounding.AwayFromZero);
        }
    }
}
