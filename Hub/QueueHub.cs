using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using QLessProject.Data;
using System.Security.Claims;

namespace QLessProject.Hubs
{
    [Authorize]
    public class QueueHub : Hub
    {
        private readonly ApplicationDbContext _context;

        public QueueHub(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task JoinCounter(int counterId)
        {
            var userId = Context.User?
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                throw new HubException("User not authenticated.");

            var isStaff = await _context.StaffAssignments
                .AnyAsync(a =>
                    a.UserId == userId &&
                    a.CounterId == counterId);

            var isUser = await _context.QueueTickets
                .AnyAsync(t =>
                    t.UserId == userId &&
                    t.CounterId == counterId &&
                    (t.Status == "Waiting" ||
                     t.Status == "Serving"));

            if (!isStaff && !isUser)
                throw new HubException("You are not authorized to join this counter.");

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                $"Counter_{counterId}");
        }
    }
}