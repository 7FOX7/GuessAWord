using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.EntityConfigurations
{
    public class BalanceTransactionConfiguration : IEntityTypeConfiguration<BalanceTransaction>
    {
        public void Configure(EntityTypeBuilder<BalanceTransaction> builder)
        {
            builder.ToTable("BalanceTransactions");

            builder.HasKey(p => p.Id);
            // 1:M relationship between a balance transaction and a user
            builder
                .HasOne(b => b.User)
                .WithMany(u => u.BalanceTransactions)
                .HasForeignKey(b => b.UserId); 

            // 1:M relationship between a balance transaction and a daily round
            builder
                .HasOne(b => b.DailyRound)
                .WithMany(d => d.BalanceTransactions)
                .HasForeignKey(b => b.DailyRoundId);

            // TODO: set 'required' to all properties explicitly (using ANNOTATIONS) if columns are nullable by default
            builder.Property(p => p.Amount).HasPrecision(10, 2);

            builder.Property(p => p.BalanceBefore).HasPrecision(10, 2);

            builder.Property(p => p.BalanceAfter).HasPrecision(10, 2); 
        }
    }
}
