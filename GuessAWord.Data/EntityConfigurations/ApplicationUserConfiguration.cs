using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GuessAWord.Data.EntityConfigurations
{
    public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.Property(p => p.PhoneNumber)
                .HasMaxLength(30);

            // make sure the phone number is always unique
            builder.HasIndex(p => p.PhoneNumber)
                .IsUnique(); 
        }
    }
}
