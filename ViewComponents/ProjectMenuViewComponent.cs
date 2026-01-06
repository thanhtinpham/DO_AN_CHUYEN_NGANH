using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBSITE_QLVLXD.Models;

namespace WEBSITE_QLVLXD.ViewComponents
{
    public class ProjectMenuViewComponent : ViewComponent
    {
        private readonly AppDbContext _context;

        public ProjectMenuViewComponent(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                // LINQ trực tiếp trong ViewComponent
                var danhMucDuAns = await _context.DanhMucDuAns
                    .OrderBy(dm => dm.TenDMDA)
                    .ToListAsync();
                    
                Console.WriteLine($"=== PROJECT MENU DEBUG ===");
                Console.WriteLine($"Found {danhMucDuAns.Count} danh muc du an");
                foreach (var dm in danhMucDuAns)
                {
                    Console.WriteLine($"- {dm.MaDMDA}: {dm.TenDMDA}");
                }
                Console.WriteLine($"==========================");
                
                return View(danhMucDuAns);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in ProjectMenuViewComponent: {ex.Message}");
                return View(new List<DanhMucDuAn>());
            }
        }
    }
}