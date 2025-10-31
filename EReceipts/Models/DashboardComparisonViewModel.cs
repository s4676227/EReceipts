namespace EReceipts.Models
{
    public class DashboardComparisonViewModel
    {
        public string Category { get; set; }
        public decimal CurrentMonthTotal { get; set; }
        public decimal PreviousMonthTotal { get; set; }
        public string MostImprovedCategory { get; set; }
        public decimal MostImprovedAmount { get; set; }

        public decimal Difference => CurrentMonthTotal - PreviousMonthTotal;
        public string ChangeLabel => Difference switch
        {
            > 0 => "Increased",
            < 0 => "Decreased",
            _ => "No Change"
        };
        public string PercentageChangeLabel => PreviousMonthTotal == 0
    ? "N/A"
    : $"{Math.Round((Difference / PreviousMonthTotal) * 100, 2)}%";

    }

}
