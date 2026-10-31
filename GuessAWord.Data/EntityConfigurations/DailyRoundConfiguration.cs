using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.EntityConfigurations
{
    public class DailyRoundConfiguration : IEntityTypeConfiguration<DailyRound>
    {
        public void Configure(EntityTypeBuilder<DailyRound> builder)
        {
            builder.ToTable("DailyRounds");

            builder.HasKey(p => p.Id);
            // 1:1 relationship between a daily round and a word
            builder
                .HasOne(d => d.Word)
                .WithOne(w => w.DailyRound)
                .HasForeignKey<DailyRound>(d => d.WordId); 

            // 1:M relationship between a daily round and a user
            builder
                .HasOne(d => d.WinnerUser)
                .WithMany(u => u.DailyRounds)
                .HasForeignKey(d => d.WinnerUserId); 
        }
    }
}
