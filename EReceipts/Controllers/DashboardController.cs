using EReceipts.Data;
using EReceipts.Models; 
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;


public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var totalReceipts = await _context.Receipts.CountAsync();
        var totalAmount = await _context.Receipts.SumAsync(r => r.TotalAmount ?? 0);
        var latestReceipts = await _context.Receipts
            .OrderByDescending(r => r.Date)
            .Take(5)
            .ToListAsync();

        var topMerchants = await _context.Receipts
            .GroupBy(r => r.Merchant)
            .Select(g => new
            {
                Merchant = g.Key,
                Count = g.Count(),
                TotalSpent = g.Sum(x => x.TotalAmount??0)
            })
            .OrderByDescending(x => x.TotalSpent)
            .Take(5)
            .ToListAsync();

        ViewBag.TotalReceipts = totalReceipts;
        ViewBag.TotalAmount = totalAmount;
        ViewBag.LatestReceipts = latestReceipts;
        ViewBag.TopMerchants = topMerchants;
        var merchantChartLabels = topMerchants.Select(m => m.Merchant).ToList();
        var merchantChartData = topMerchants.Select(m => m.TotalSpent).ToList();

        ViewBag.MerchantChartLabels = JsonConvert.SerializeObject(merchantChartLabels);
        ViewBag.MerchantChartData = JsonConvert.SerializeObject(merchantChartData);
        var spendingOverTime = (await _context.Receipts
    .ToListAsync())
    .GroupBy(r => r.Date.Date)
    .Select(g => new
    {
        Date = g.Key.ToString("yyyy-MM-dd"),
        Total = g.Sum(r => r.TotalAmount ?? 0)
    })
    .OrderBy(e => e.Date)
    .ToList();

        ViewBag.SpendingChartLabels = JsonConvert.SerializeObject(spendingOverTime.Select(e => e.Date));
        ViewBag.SpendingChartData = JsonConvert.SerializeObject(spendingOverTime.Select(e => e.Total));





        return View();
    }
}

