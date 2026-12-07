using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBIX.Hubs;
using WEBIX.Models;
using WEBIX.Security;

namespace WEBIX.Areas.Admin.Controllers
{
    /// <summary>
    /// Trang chat trực tuyến cho nhân viên (Admin gốc, Quản lý, Tư vấn bán hàng).
    /// Trang chỉ tải danh sách hội thoại ban đầu; nhắn tin realtime đi qua Hubs/ChatHub.cs.
    /// </summary>
    [Area("Admin")]
    [Authorize(Policy = AppPolicies.ManageOrders)]
    public class ChatController : Controller
    {
        private readonly WebixdbContext _context;

        public ChatController(WebixdbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Chat  hoặc  /Admin/Chat?id=5 (mở sẵn hội thoại số 5)
        public async Task<IActionResult> Index(int? id)
        {
            var conversations = await _context.ChatConversations
                .OrderByDescending(c => c.LastMessageAt)
                .Select(ChatConversationSummary.Select)
                .ToListAsync();

            ViewBag.OpenId = id;
            return View(conversations);
        }
    }
}
