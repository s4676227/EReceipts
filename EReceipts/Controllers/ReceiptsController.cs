using EReceipts.Data;
using EReceipts.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Tesseract;



namespace EReceipts.Controllers
{
    public class ReceiptsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public ReceiptsController(ApplicationDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }
        private string ExtractTextFromImage(string imagePath)
        {
            try
            {
                var tessDataPath = Path.Combine(_hostEnvironment.WebRootPath, "tessdata");

                using var engine = new TesseractEngine(tessDataPath, "eng", EngineMode.Default);
                using var img = Pix.LoadFromFile(imagePath);
                using var page = engine.Process(img);
                return page.GetText();
            }
            catch (Exception ex)
            {
                // Optionally log this
                return "OCR Error: " + ex.Message;
            }
        }

        private async Task<string> PredictCategoryAsync(string text)
        {
            using (var httpClient = new HttpClient())
            {
                var requestData = new { text = text };
                var json = JsonConvert.SerializeObject(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                try
                {
                    var response = await httpClient.PostAsync("http://127.0.0.1:8000/predict", content);
                    response.EnsureSuccessStatusCode();

                    var responseBody = await response.Content.ReadAsStringAsync();
                    dynamic result = JsonConvert.DeserializeObject(responseBody);
                    return result.category;
                }
                catch (Exception ex)
                {
                    // Log or handle error
                    return "Unknown";
                }
            }
        }




        // GET: /Receipt
        public async Task<IActionResult> Index()
        {
            var receipts = await _context.Receipts.ToListAsync();
            return View(receipts);
        }

        // GET: /Receipt/Create
        public IActionResult Create()
        {
            return View();
        }



        // POST: /Receipt/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Receipt receipt, IFormFile receiptImage)
        {
            if (ModelState.IsValid)
            {
                if (receiptImage != null && receiptImage.Length > 0)
                {
                    // Get path to wwwroot/uploads
                    var wwwRootPath = _hostEnvironment.WebRootPath;
                    var uploadsFolder = Path.Combine(wwwRootPath, "uploads");

                    // Ensure folder exists
                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);

                    // Create unique filename
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(receiptImage.FileName);
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    // save the uploaded file to disk
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await receiptImage.CopyToAsync(fileStream);
                    }

                    // OCR text extraction
                    try
                    {
                        var extractedText = ExtractTextFromImage(filePath);
                        // Clean the extracted text before prediction
                        string cleanedText = extractedText.Replace("\n", " ").ToLower();




                        // Store raw OCR text
                        receipt.Notes = extractedText;

                        // Extract and store the total amount from OCR
                        receipt.TotalAmount = ExtractTotalAmount(extractedText);
                        Console.WriteLine("Extracted: " + extractedText);

                        // Get predicted category
                        var category = await PredictCategoryAsync(extractedText);
                        receipt.Category = category;

                        // Extract total amount using regex (look for lines like "Total: $12.34" or "TOTAL 12.34")
                        var totalMatch = Regex.Match(extractedText, @"TOTAL.*?(\d+\.\d{2})", RegexOptions.IgnoreCase);
                        if (totalMatch.Success)
                        {
                            if (decimal.TryParse(totalMatch.Groups[1].Value, out decimal extractedAmount))
                            {
                                receipt.TotalAmount = extractedAmount;
                            }
                        }



                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "OCR failed: " + ex.Message);
                    }

                    //  Save relative path in database
                    receipt.ReceiptImagePath = "/uploads/" + fileName;
                }

                //  Save to database
                _context.Add(receipt);
                await _context.SaveChangesAsync();

                //  Redirect back to main list
                return RedirectToAction(nameof(Index));
            }

            // If model validation fails
            return View(receipt);
        }



        // GET: /Receipt/Edit
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var receipt = await _context.Receipts.FindAsync(id);
            if (receipt == null)
                return NotFound();

            return View(receipt);
        }

        // POST: /Receipt/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Receipt receipt, IFormFile newReceiptImage, bool deleteImage = false, bool rerunOCR = false)

        {
            if (id != receipt.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(receipt);

            var existingReceipt = await _context.Receipts.AsTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (existingReceipt == null)
                return NotFound();

            // Update text fields
            existingReceipt.Merchant = receipt.Merchant;
            existingReceipt.Date = receipt.Date;
            existingReceipt.TotalAmount = receipt.TotalAmount;
            existingReceipt.Notes = receipt.Notes;

            // 🔹 Delete old image if checkbox ticked
            if (deleteImage && !string.IsNullOrEmpty(existingReceipt.ReceiptImagePath))
            {
                var fullImagePath = Path.Combine(_hostEnvironment.WebRootPath, existingReceipt.ReceiptImagePath.TrimStart('/'));
                if (System.IO.File.Exists(fullImagePath))
                    System.IO.File.Delete(fullImagePath);

                existingReceipt.ReceiptImagePath = null;
                _context.Entry(existingReceipt).Property(r => r.ReceiptImagePath).IsModified = true; // force EF update
                Console.WriteLine("✅ Image deleted and DB path cleared");
            }

            // 🔹 Upload new image if one was chosen
            if (newReceiptImage != null && newReceiptImage.Length > 0)
            {
                var uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(newReceiptImage.FileName);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                    await newReceiptImage.CopyToAsync(stream);

                existingReceipt.ReceiptImagePath = "/uploads/" + uniqueFileName;
                _context.Entry(existingReceipt).Property(r => r.ReceiptImagePath).IsModified = true;
                Console.WriteLine("✅ New image uploaded");
            }
            // 🔹 OCR Rerun (only if checkbox ticked)
            if (rerunOCR && !string.IsNullOrEmpty(existingReceipt.ReceiptImagePath))
            {
                var fullPath = Path.Combine(_hostEnvironment.WebRootPath, existingReceipt.ReceiptImagePath.TrimStart('/'));

                try
                {
                    using var engine = new TesseractEngine(Path.Combine(_hostEnvironment.WebRootPath, "tessdata"), "eng", EngineMode.Default);
                    using var img = Pix.LoadFromFile(fullPath);
                    using var page = engine.Process(img);
                    var extractedText = page.GetText();

                    existingReceipt.Notes = extractedText;
                    _context.Entry(existingReceipt).Property(r => r.Notes).IsModified = true;

                    Console.WriteLine("🧠 OCR Re-run: Notes updated successfully.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("⚠️ OCR Re-run failed: " + ex.Message);
                }
            }



            await _context.SaveChangesAsync();
            Console.WriteLine("✅ Database successfully updated");

            return RedirectToAction(nameof(Index));
        }








        // GET: /Receipt/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var receipt = await _context.Receipts
                .FirstOrDefaultAsync(m => m.Id == id);
            if (receipt == null)
                return NotFound();

            return View(receipt);
        }

        // POST: /Receipt/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var receipt = await _context.Receipts.FindAsync(id);
            if (receipt != null)
            {
                _context.Receipts.Remove(receipt);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ReceiptExists(int id)
        {
            return _context.Receipts.Any(e => e.Id == id);
        }
        // GET: Receipts/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var receipt = await _context.Receipts
                .FirstOrDefaultAsync(m => m.Id == id);
            if (receipt == null)
            {
                return NotFound();
            }

            return View(receipt);
        }
        private decimal ExtractTotalAmount(string text)
        {
            var lines = text.Split('\n');
            foreach (var line in lines)
            {
                if (line.ToLower().Contains("total"))
                {
                    var match = Regex.Match(line, @"\d+(\.\d{1,2})?");
                    if (match.Success)
                    {
                        if (decimal.TryParse(match.Value, out decimal amount))
                            return amount;
                    }
                }
            }
            return 0; // fallback if nothing found
        }

        public async Task<IActionResult> Dashboard()
        {
            var now = DateTime.Now;
            var currentMonth = new DateTime(now.Year, now.Month, 1);
            var previousMonth = currentMonth.AddMonths(-1);

            var currentMonthData = await _context.Receipts
                .Where(r => r.Date >= currentMonth && r.Date < currentMonth.AddMonths(1))
                .GroupBy(r => r.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    Total = g.Sum(r => r.TotalAmount)
                }).ToListAsync();

            var previousMonthData = await _context.Receipts
                .Where(r => r.Date >= previousMonth && r.Date < currentMonth)
                .GroupBy(r => r.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    Total = g.Sum(r => r.TotalAmount)
                }).ToListAsync();

            var dashboardData = currentMonthData
                .Union(previousMonthData)
                .GroupBy(d => d.Category)
                .Select(g => new DashboardComparisonViewModel
                {
                    Category = g.Key,
                    CurrentMonthTotal = currentMonthData.FirstOrDefault(c => c.Category == g.Key)?.Total ?? 0,
                    PreviousMonthTotal = previousMonthData.FirstOrDefault(p => p.Category == g.Key)?.Total ?? 0
                }).ToList();

            var comparisons = dashboardData.Select(d => new DashboardComparisonViewModel
            {
                Category = d.Category,
                CurrentMonthTotal = d.CurrentMonthTotal,
                PreviousMonthTotal = d.PreviousMonthTotal
            }).ToList();

            var summaryModel = new DashboardComparisonViewModel
            {
                CurrentMonthTotal = comparisons.Sum(x => x.CurrentMonthTotal),
                PreviousMonthTotal = comparisons.Sum(x => x.PreviousMonthTotal)
            };

            ViewBag.Summary = summaryModel;

            var chartLabels = dashboardData.Select(x => x.Category).ToList();
            var chartData = dashboardData.Select(x => x.CurrentMonthTotal).ToList();

            ViewBag.ChartLabels = chartLabels;
            ViewBag.ChartData = chartData;
            




            return View(dashboardData);


        }


    }
}