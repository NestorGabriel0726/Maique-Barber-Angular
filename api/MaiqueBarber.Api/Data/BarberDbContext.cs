using Microsoft.EntityFrameworkCore;

namespace MaiqueBarber.Api.Data;

public sealed class BarberDbContext(DbContextOptions<BarberDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Servico> Servicos => Set<Servico>();
    public DbSet<Expediente> Expedientes => Set<Expediente>();
    public DbSet<Bloqueio> Bloqueios => Set<Bloqueio>();
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(e =>
        {
            e.ToTable("usuarios");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nome).HasMaxLength(120).IsRequired();
            e.Property(x => x.Email).HasMaxLength(180).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.ConviteHash).HasMaxLength(64);
            e.HasIndex(x => x.ConviteHash).IsUnique();
            e.Property(x => x.RecuperacaoHash).HasMaxLength(64);
            e.Property(x => x.ConfirmacaoEmailHash).HasMaxLength(64);
            e.Property(x => x.EmailPendente).HasMaxLength(180);
            e.HasIndex(x => x.RecuperacaoHash).IsUnique();
            e.HasIndex(x => x.ConfirmacaoEmailHash).IsUnique();
            e.Property(x => x.Xmin).HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            e.Property(x => x.Telefone).HasMaxLength(20).IsRequired();
            e.Property(x => x.SenhaHash).HasMaxLength(500).IsRequired();
            e.Property(x => x.Papel).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Servico>(e =>
        {
            e.ToTable("servicos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nome).HasMaxLength(120).IsRequired();
            e.Property(x => x.Preco).HasPrecision(10, 2);
            e.Property(x => x.Descricao).HasMaxLength(240);
        });

        modelBuilder.Entity<Expediente>(e =>
        {
            e.ToTable("expedientes");
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.BarbeiroId).OnDelete(DeleteBehavior.Restrict);
            e.HasKey(x => x.Id);
        });

        modelBuilder.Entity<Bloqueio>(e =>
        {
            e.ToTable("bloqueios");
            e.HasOne<Usuario>().WithMany().HasForeignKey(x => x.BarbeiroId).OnDelete(DeleteBehavior.Restrict);
            e.HasKey(x => x.Id);
            e.Property(x => x.Motivo).HasMaxLength(200);
        });

        modelBuilder.Entity<Agendamento>(e =>
        {
            e.ToTable("agendamentos");
            e.HasOne(x => x.Barbeiro).WithMany().HasForeignKey(x => x.BarbeiroId).OnDelete(DeleteBehavior.Restrict);
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Observacao).HasMaxLength(500);
            e.Property(x => x.ServicoNomeReservado).HasMaxLength(120).IsRequired();
            e.Property(x => x.PrecoReservado).HasPrecision(10, 2);
            e.Property(x => x.TelefoneContato).HasMaxLength(20).IsRequired();
            e.HasOne(x => x.Cliente).WithMany(u => u.Agendamentos).HasForeignKey(x => x.ClienteId);
            e.HasOne(x => x.Servico).WithMany().HasForeignKey(x => x.ServicoId);
            e.HasIndex(x => new { x.InicioUtc, x.FimUtc, x.Status });
            e.Property(x => x.Xmin).HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
        });
    }
}
