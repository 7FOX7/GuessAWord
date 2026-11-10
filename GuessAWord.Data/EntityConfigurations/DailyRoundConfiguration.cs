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

            // question: does 1:1 relationship between a daily round and a word gurantee that all word ids in the DailyRounds table are unique?
            // answer: Yes, a 1:1 relationship between a DailyRound and a Word means that each DailyRound is associated with exactly one Word, and each Word can be associated with at most one DailyRound. This implies that the WordId in the DailyRounds table will be unique, as no two DailyRounds can reference the same Word.
            builder
                .HasOne(d => d.Word)
                .WithOne(w => w.DailyRound)
                .HasForeignKey<DailyRound>(d => d.WordId);

            // 1:M relationship between a daily round and a user
            builder
                .HasOne(d => d.WinnerUser)
                .WithMany(u => u.DailyRounds)
                .HasForeignKey(d => d.WinnerUserId)
                // when a user deletes their account, in order to preserve attempts (= tried words) of all other users for the round where deleted user was a winner - just set WinnerUserId to null. This will only delete deleted user's attemts and set the daily round as 'not finished' again. This is what we need 
                .OnDelete(DeleteBehavior.SetNull);

            // make sure the round date is always unique
            builder
                .HasIndex(p => p.RoundDateUTC)
                .IsUnique();
        }
    }
}
