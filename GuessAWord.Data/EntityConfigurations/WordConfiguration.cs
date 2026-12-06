using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.EntityConfigurations
{
    public class WordConfiguration : IEntityTypeConfiguration<Word>
    {
        public void Configure(EntityTypeBuilder<Word> builder)
        {
            builder.ToTable("Words", table =>
            {
                // NOTE: 
                // - MonthIndex and YearIndex are int types. => creating constraints with .HasPrecision() and .IsFixedLength() won't work. 

                // month index must be between 1 and 12
                table.HasCheckConstraint("CK_Words_MonthIndex", "[MonthIndex] BETWEEN 1 AND 12");
                // year index must be between 1000 and 9999
                table.HasCheckConstraint("CK_Words_YearIndex", "[YearIndex] BETWEEN 1000 AND 9999");
            });

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Text)
                .HasMaxLength(20);

            builder.Property(p => p.Category)
                .HasMaxLength(60); 

            // make sure the text is always unique
            builder.HasIndex(p => p.Text)
                .IsUnique(); 
        }
    }
}
