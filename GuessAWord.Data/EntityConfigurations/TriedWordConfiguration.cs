using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.EntityConfigurations
{
    public class TriedWordConfiguration : IEntityTypeConfiguration<TriedWord>
    {
        public void Configure(EntityTypeBuilder<TriedWord> builder)
        {
            builder.ToTable("TriedWords");

            builder.HasKey(p => p.Id);
            // 1:M relationship between a tried word and a user
            builder
                .HasOne(tw => tw.User)
                .WithMany(u => u.TriedWords)
                .HasForeignKey(tw => tw.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // 1:M relationship between a tried word and a daily round
            builder
                .HasOne(tw => tw.DailyRound)
                .WithMany(d => d.TriedWords)
                .HasForeignKey(tw => tw.DailyRoundId)
                .OnDelete(DeleteBehavior.NoAction); 

            builder.Property(p => p.Text)
                .HasMaxLength(20);
        }
    }
}
