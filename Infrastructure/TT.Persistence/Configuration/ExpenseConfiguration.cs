using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class ExpenseConfiguration : BaseConfiguration<Expense>
    {
        public override void Configure(EntityTypeBuilder<Expense> builder)
        {
            base.Configure(builder);

            builder.ToTable("Expenses");

            builder.Property(x => x.ExpenseCategory)
                .IsRequired();

            builder.Property(x => x.CustomCategoryName)
                .HasMaxLength(100);

            builder.Property(x => x.Amount)
                .IsRequired()
                .HasColumnType("money");

            builder.Property(x => x.Description)
                .HasMaxLength(500);

            builder.Property(x => x.ExpenseDate)
                .IsRequired();

            builder.Property(x => x.Period)
                .IsRequired();

            builder.Property(x => x.IsRecurring)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(x => x.ParentExpenseId)
                .IsRequired(false);

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany(x => x.Expenses)
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.ParentExpense)
                .WithMany(x => x.ChildExpenses)
                .HasForeignKey(x => x.ParentExpenseId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // Indexes
            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.ExpenseCategory);
            builder.HasIndex(x => x.ExpenseDate);
            builder.HasIndex(x => x.ParentExpenseId);
        }
    }
}
