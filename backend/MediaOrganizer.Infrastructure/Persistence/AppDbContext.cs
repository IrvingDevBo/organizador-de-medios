using MediaOrganizer.Domain.Common;
using MediaOrganizer.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediaOrganizer.Infrastructure.Persistence;

/// <summary>
/// CONCEPTO: Entity Framework Core, enfoque CODE FIRST.
/// QUÉ: el DbContext es la "unidad de trabajo" de EF: mapea las entidades
/// C# a tablas SQLite y rastrea cambios. Las tablas se generan DESDE el
/// código mediante migraciones (dotnet ef migrations add ...), no al revés.
/// POR QUÉ SQLite: un solo archivo .db, cero instalación, respaldo = copiar
/// el archivo (requisito de portabilidad del PRD, sección 9).
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MediaItem> Items => Set<MediaItem>();
    public DbSet<Settings> Settings => Set<Settings>();

    // v1.1 — PRD formato híbrido: etiquetas + esquema fase 2
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<ItemTag> ItemTags => Set<ItemTag>();
    public DbSet<CategoryField> CategoryFields => Set<CategoryField>();
    public DbSet<ItemFieldValue> ItemFieldValues => Set<ItemFieldValue>();

    /// <summary>
    /// Fluent API de EF: configuración del modelo (índices, restricciones,
    /// conversiones). Preferimos esto sobre atributos [Annotation] para que
    /// las entidades de Domain queden 100% libres de referencias a EF.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(200);
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.HasIndex(c => c.Name).IsUnique(); // PRD 10.1: nombre UNIQUE
            e.Property(c => c.Name).HasMaxLength(80);
            e.Property(c => c.Icon).HasMaxLength(16); // v1.8: emoji (varios code points)
        });

        modelBuilder.Entity<MediaItem>(e =>
        {
            // Los enums se guardan como texto legible ('video', 'inbox'...)
            // igual que el esquema del PRD 10.1; facilita inspeccionar la BD.
            e.Property(i => i.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(i => i.Status);          // el inbox y la biblioteca filtran por estado
            e.HasIndex(i => i.CategoryId);

            // FK opcional: un item sin clasificar no tiene categoría.
            // Restrict: no se puede borrar una categoría con items (regla PRD 6.1).
            e.HasOne(i => i.Category)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // v1.1: columnas de descripción + normalizadas (para búsqueda RF-B02)
            e.Property(i => i.Description).HasMaxLength(2000);
            e.Property(i => i.NormalizedDescription).HasMaxLength(2000);
            e.Property(i => i.NormalizedName).HasMaxLength(300).HasDefaultValue(string.Empty);
            e.HasIndex(i => i.NormalizedName);

            // v1.2 (RF-DUP04): unicidad de URL normalizada A NIVEL DE BD —
            // la red de seguridad del PRD: aunque la lógica fallara, el
            // INSERT de un duplicado es rechazado. En SQLite un índice
            // UNIQUE admite múltiples NULL (archivos no-link quedan null).
            e.Property(i => i.NormalizedUrl).HasMaxLength(500);
            e.HasIndex(i => i.NormalizedUrl).IsUnique();
        });

        // ─── v1.1: etiquetas (relación muchos-a-muchos explícita) ───

        modelBuilder.Entity<Tag>(e =>
        {
            e.HasIndex(t => t.Name).IsUnique(); // forma normalizada única
            e.Property(t => t.Name).HasMaxLength(60);
            e.Property(t => t.Display).HasMaxLength(60);
        });

        modelBuilder.Entity<ItemTag>(e =>
        {
            // Clave primaria COMPUESTA: el par (item, etiqueta) no se repite
            e.HasKey(ie => new { ie.ItemId, ie.TagId });

            // Cascade: si se borra el item, sus asociaciones caen con él
            e.HasOne(ie => ie.Item)
                .WithMany(i => i.ItemTags)
                .HasForeignKey(ie => ie.ItemId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(ie => ie.Tag)
                .WithMany(t => t.ItemTags)
                .HasForeignKey(ie => ie.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ─── v1.1: fase 2 del PRD de formato (RF-F09) — esquema sin uso aún ───

        modelBuilder.Entity<CategoryField>(e =>
        {
            e.Property(c => c.Name).HasMaxLength(80);
            e.HasOne(c => c.Category)
                .WithMany()
                .HasForeignKey(c => c.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ItemFieldValue>(e =>
        {
            e.HasKey(v => new { v.ItemId, v.FieldId });
            e.Property(v => v.Value).HasMaxLength(500);
            e.HasOne(v => v.Item).WithMany().HasForeignKey(v => v.ItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(v => v.Field).WithMany().HasForeignKey(v => v.FieldId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    /// <summary>
    /// v1.1 — CONCEPTO: interceptar SaveChanges para mantener datos derivados.
    /// QUÉ: antes de guardar, recalcula las columnas normalizadas de todo
    /// MediaItem agregado o modificado.
    /// POR QUÉ aquí: SQLite no sabe quitar acentos en SQL, así que la
    /// búsqueda usa columnas "sombra" pre-normalizadas (PRD búsqueda §6).
    /// Centralizarlo en el DbContext garantiza que NINGÚN servicio pueda
    /// olvidarse de actualizarlas — es imposible guardar un item con las
    /// columnas desincronizadas.
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<MediaItem>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.NormalizedName = TextNormalizer.Normalize(entry.Entity.Name);
                entry.Entity.NormalizedDescription =
                    entry.Entity.Description is null ? null : TextNormalizer.Normalize(entry.Entity.Description);
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
