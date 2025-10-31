using System;
using System.ComponentModel.DataAnnotations;

namespace EReceipts.Models
{
    public class Receipt
    {
        [Display(Name = "Total Amount")]
        public decimal? TotalAmount { get; set; } 

        public int Id { get; set; }

        [Display(Name = "Spending Category")]
        public string? Category { get; set; }



        [Required]
        public required string Merchant { get; set; }

        [Required]
        public DateTime Date { get; set; }
        public string? Notes { get; set; }
        public string? ReceiptImagePath { get; set; }
        public string? OCRText { get; set; }



    }
}

