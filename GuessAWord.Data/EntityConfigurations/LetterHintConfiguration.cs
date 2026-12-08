using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GuessAWord.Data.EntityConfigurations
{
    public class LetterHintConfiguration : IEntityTypeConfiguration<LetterHint>
    {
        public void Configure(EntityTypeBuilder<LetterHint> builder)
        {
            builder.ToTable("LetterHints");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Letter)
                .HasMaxLength(1); 

            builder
                // make sure a letter hint position is unique for each daily round
                .HasIndex(p => new { p.DailyRoundId, p.Position })
                .IsUnique();

            builder
                .HasOne(lh => lh.DailyRound)
                .WithMany(d => d.Hints)
                .HasForeignKey(lh => lh.DailyRoundId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
