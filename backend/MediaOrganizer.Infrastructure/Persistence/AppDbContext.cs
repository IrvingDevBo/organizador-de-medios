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

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<MediaItem> Items => Set<MediaItem>();
    public DbSet<Configuracion> Configuraciones => Set<Configuracion>();

    // v1.1 — PRD formato híbrido: etiquetas + esquema fase 2
    public DbSet<Etiqueta> Etiquetas => Set<Etiqueta>();
    public DbSet<ItemEtiqueta> ItemEtiquetas => Set<ItemEtiqueta>();
    public DbSet<CampoCategoria> CamposCategoria => Set<CampoCategoria>();
    public DbSet<ItemValorCampo> ItemValoresCampo => Set<ItemValorCampo>();

    /// <summary>
    /// Fluent API de EF: configuración del modelo (índices, restricciones,
    /// conversiones). Preferimos esto sobre atributos [Annotation] para que
    /// las entidades de Domain queden 100% libres de referencias a EF.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(200);
        });

        modelBuilder.Entity<Categoria>(e =>
        {
            e.HasIndex(c => c.Nombre).IsUnique(); // PRD 10.1: nombre UNIQUE
            e.Property(c => c.Nombre).HasMaxLength(80);
            e.Property(c => c.Icono).HasMaxLength(16); // v1.8: emoji (varios code points)
        });

        modelBuilder.Entity<MediaItem>(e =>
        {
            // Los enums se guardan como texto legible ('video', 'inbox'...)
            // igual que el esquema del PRD 10.1; facilita inspeccionar la BD.
            e.Property(i => i.Tipo).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.Estado).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(i => i.Estado);          // el inbox y la biblioteca filtran por estado
            e.HasIndex(i => i.CategoriaId);

            // FK opcional: un item sin clasificar no tiene categoría.
            // Restrict: no se puede borrar una categoría con items (regla PRD 6.1).
            e.HasOne(i => i.Categoria)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            // v1.1: columnas de descripción + normalizadas (para búsqueda RF-B02)
            e.Property(i => i.Descripcion).HasMaxLength(2000);
            e.Property(i => i.DescripcionNormalizada).HasMaxLength(2000);
            e.Property(i => i.NombreNormalizado).HasMaxLength(300).HasDefaultValue(string.Empty);
            e.HasIndex(i => i.NombreNormalizado);

            // v1.2 (RF-DUP04): unicidad de URL normalizada A NIVEL DE BD —
            // la red de seguridad del PRD: aunque la lógica fallara, el
            // INSERT de un duplicado es rechazado. En SQLite un índice
            // UNIQUE admite múltiples NULL (archivos no-link quedan null).
            e.Property(i => i.UrlNormalizada).HasMaxLength(500);
            e.HasIndex(i => i.UrlNormalizada).IsUnique();
        });

        // ─── v1.1: etiquetas (relación muchos-a-muchos explícita) ───

        modelBuilder.Entity<Etiqueta>(e =>
        {
            e.HasIndex(t => t.Nombre).IsUnique(); // forma normalizada única
            e.Property(t => t.Nombre).HasMaxLength(60);
            e.Property(t => t.Display).HasMaxLength(60);
        });

        modelBuilder.Entity<ItemEtiqueta>(e =>
        {
            // Clave primaria COMPUESTA: el par (item, etiqueta) no se repite
            e.HasKey(ie => new { ie.ItemId, ie.EtiquetaId });

            // Cascade: si se borra el item, sus asociaciones caen con él
            e.HasOne(ie => ie.Item)
                .WithMany(i => i.ItemEtiquetas)
                .HasForeignKey(ie => ie.ItemId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(ie => ie.Etiqueta)
                .WithMany(t => t.ItemEtiquetas)
                .HasForeignKey(ie => ie.EtiquetaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ─── v1.1: fase 2 del PRD de formato (RF-F09) — esquema sin uso aún ───

        modelBuilder.Entity<CampoCategoria>(e =>
        {
            e.Property(c => c.Nombre).HasMaxLength(80);
            e.HasOne(c => c.Categoria)
                .WithMany()
                .HasForeignKey(c => c.CategoriaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ItemValorCampo>(e =>
        {
            e.HasKey(v => new { v.ItemId, v.CampoId });
            e.Property(v => v.Valor).HasMaxLength(500);
            e.HasOne(v => v.Item).WithMany().HasForeignKey(v => v.ItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(v => v.Campo).WithMany().HasForeignKey(v => v.CampoId).OnDelete(DeleteBehavior.Cascade);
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
                entry.Entity.NombreNormalizado = TextoNormalizador.Normalizar(entry.Entity.Nombre);
                entry.Entity.DescripcionNormalizada =
                    entry.Entity.Descripcion is null ? null : TextoNormalizador.Normalizar(entry.Entity.Descripcion);
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
