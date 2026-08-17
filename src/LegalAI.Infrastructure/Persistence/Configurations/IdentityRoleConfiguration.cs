using LegalAI.Application.Common.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LegalAI.Infrastructure.Persistence.Configurations;

public sealed class IdentityRoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    private static readonly Guid ClientRoleId = new("c6835225-b5f8-4ef6-8404-3c9511381af2");
    private static readonly Guid LawyerRoleId = new("b15c7a3d-4045-45a5-b04b-6df26dd515ce");
    private static readonly Guid AdminRoleId = new("7d885678-47c6-4513-ae8c-7883422122ea");

    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> builder)
    {
        builder.HasData(
            CreateRole(ClientRoleId, RoleNames.Client),
            CreateRole(LawyerRoleId, RoleNames.Lawyer),
            CreateRole(AdminRoleId, RoleNames.Admin));
    }

    private static IdentityRole<Guid> CreateRole(Guid id, string name)
    {
        return new IdentityRole<Guid>
        {
            Id = id,
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            ConcurrencyStamp = id.ToString()
        };
    }
}
