using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.EntityConfigurations
{
    public class StreakConfiguration : IEntityTypeConfiguration<Streak>
    {
        public void Configure(EntityTypeBuilder<Streak> builder)
        {
            builder.ToTable("Streaks");

            builder.HasKey(p => p.Id);
            // 1:1 relationship between a streak and a user
            builder.HasOne(s => s.User)
                .WithOne(u => u.Streak)
                .HasForeignKey<Streak>(s => s.UserId);
        }
    }
}
