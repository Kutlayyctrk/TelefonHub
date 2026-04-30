using Microsoft.EntityFrameworkCore;
using TT.Application.DTOs.Feedback;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class FeedbackService : IFeedbackService
    {
        private readonly AppDbContext _context;

        public FeedbackService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<int> CreateFeedbackAsync(int tenantId, int userId, FeedbackCreateDto dto)
        {
            TenantFeedback feedback = new TenantFeedback
            {
                TenantId = tenantId,
                SubmittedByUserId = userId,
                Type = dto.Type,
                Message = dto.Message,
                FeedbackStatus = FeedbackStatus.New,
                CreatedDate = DateTime.UtcNow,
                Status = DataStatus.Inserted
            };

            _context.TenantFeedbacks.Add(feedback);
            await _context.SaveChangesAsync();

            return feedback.Id;
        }

        public async Task<FeedbackDashboardDto> GetDashboardAsync(FeedbackType? typeFilter, FeedbackStatus? statusFilter)
        {
            // Intentional: SuperAdmin-only operation — must see all feedback across tenants
            IQueryable<TenantFeedback> query = _context.TenantFeedbacks
                .IgnoreQueryFilters()
                .Where(f => f.Status != DataStatus.Passive);

            if (typeFilter.HasValue)
                query = query.Where(f => f.Type == typeFilter.Value);

            if (statusFilter.HasValue)
                query = query.Where(f => f.FeedbackStatus == statusFilter.Value);

            List<FeedbackReadDto> feedbacks = await query
                .OrderByDescending(f => f.CreatedDate)
                .Select(f => new FeedbackReadDto
                {
                    Id = f.Id,
                    TenantId = f.TenantId,
                    TenantCompanyName = f.Tenant.CompanyName,
                    TenantEmail = f.Tenant.Email,
                    SubmittedByUserName = f.SubmittedByUser.FullName,
                    Type = f.Type,
                    Message = f.Message,
                    FeedbackStatus = f.FeedbackStatus,
                    CreatedDate = f.CreatedDate
                })
                .ToListAsync();

            // Get unfiltered counts for stat cards
            // Intentional: SuperAdmin-only operation — unfiltered counts for stat cards
            var allFeedbacks = await _context.TenantFeedbacks
                .IgnoreQueryFilters()
                .Where(f => f.Status != DataStatus.Passive)
                .Select(f => new { f.Type, f.FeedbackStatus })
                .ToListAsync();

            return new FeedbackDashboardDto
            {
                TotalCount = allFeedbacks.Count,
                NewCount = allFeedbacks.Count(f => f.FeedbackStatus == FeedbackStatus.New),
                ComplaintCount = allFeedbacks.Count(f => f.Type == FeedbackType.Complaint),
                SuggestionCount = allFeedbacks.Count(f => f.Type == FeedbackType.Suggestion),
                Feedbacks = feedbacks
            };
        }

        public async Task<FeedbackReadDto?> GetFeedbackAsync(int feedbackId)
        {
            // Intentional: SuperAdmin-only operation — must access any feedback by ID
            return await _context.TenantFeedbacks
                .IgnoreQueryFilters()
                .Where(f => f.Id == feedbackId && f.Status != DataStatus.Passive)
                .Select(f => new FeedbackReadDto
                {
                    Id = f.Id,
                    TenantId = f.TenantId,
                    TenantCompanyName = f.Tenant.CompanyName,
                    TenantEmail = f.Tenant.Email,
                    SubmittedByUserName = f.SubmittedByUser.FullName,
                    Type = f.Type,
                    Message = f.Message,
                    FeedbackStatus = f.FeedbackStatus,
                    CreatedDate = f.CreatedDate
                })
                .FirstOrDefaultAsync();
        }

        public async Task MarkAsReadAsync(int feedbackId)
        {
            // Intentional: SuperAdmin-only operation — must access any feedback by ID
            TenantFeedback? feedback = await _context.TenantFeedbacks
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(f => f.Id == feedbackId);

            if (feedback == null) return;

            feedback.FeedbackStatus = FeedbackStatus.Read;
            feedback.UpdatedDate = DateTime.UtcNow;
            feedback.Status = DataStatus.Updated;

            await _context.SaveChangesAsync();
        }
    }
}
