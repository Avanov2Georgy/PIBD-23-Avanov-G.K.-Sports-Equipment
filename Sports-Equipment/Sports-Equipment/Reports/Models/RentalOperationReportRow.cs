namespace Sports_Equipment.Reports.Models
{
    /// <summary>
    /// Одна строка журнала движения инвентаря: событие выдачи или возврата.
    /// </summary>
    public sealed record RentalOperationReportRow(
        DateTime OperationDate,
        string OperationName,
        int RentalId,
        string ClientName,
        string TariffName,
        string InventoryNames,
        int IssuedQuantity,
        int ReturnedQuantity,
        decimal? TotalCost);
}
