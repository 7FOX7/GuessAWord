using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.EntityConfigurations
{
    public class ReactionConfiguration : IEntityTypeConfiguration<Reaction>
    {
        public void Configure(EntityTypeBuilder<Reaction> builder)
        {
            builder.ToTable("Reactions"); 

            builder.HasKey(p => p.Id);

            // a user can have only one reaction per tried word (submission)
            builder.HasIndex(p => new { p.UserId, p.TriedWordId }).IsUnique();

            builder.HasOne(r => r.User)
                .WithMany(u => u.Reactions)
                .HasForeignKey(r => r.UserId)
                // delete all reactions of a user deleting their account
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(r => r.TriedWord)
                .WithMany(t => t.Reactions)
                .HasForeignKey(r => r.TriedWordId)
                // set delete behavior to NoAction to avoid cyclic cascade delete issues when deleting a tried word
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
