using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaOrganizer.Infrastructure.Migrations
{
    /// <summary>
    /// v1.9 — Renombrado ES → EN del ESQUEMA, para que la BD hable el mismo
    /// idioma que el código (las entidades ya son Category/User/MediaItem...).
    ///
    /// CONCEPTO: migración escrita A MANO. El scaffolding automático
    /// (dotnet ef migrations add) compara el modelo nuevo contra el snapshot
    /// viejo y NO puede saber que "Categorias" y "Categories" son la misma
    /// tabla con otro nombre: genera DropTable + CreateTable, que borraría
    /// los 15.151 items reales del usuario. Por eso el cuerpo se sustituye
    /// por RenameTable/RenameColumn, que PRESERVAN los datos.
    ///
    /// ⚠️ TRAMPA: los enums se persisten como TEXTO (HasConversion&lt;string&gt;
    /// en AppDbContext), así que en las filas existentes están guardados los
    /// nombres viejos de los miembros ('Imagen', 'Archivo', 'Clasificado'...).
    /// Renombrar solo la COLUMNA dejaría los VALORES en español y EF fallaría
    /// al materializarlos. De ahí el SQL de datos al final: una migración de
    /// esquema que además migra datos.
    /// </summary>
    public partial class RenombradoEsquemaIngles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ─────────── 1) Tablas ───────────
            // "Items" NO se renombra: EF toma el nombre del DbSet (Items),
            // no del tipo (MediaItem), y ese DbSet ya se llamaba así.
            migrationBuilder.RenameTable(name: "Usuarios", newName: "Users");
            migrationBuilder.RenameTable(name: "Categorias", newName: "Categories");
            migrationBuilder.RenameTable(name: "Configuraciones", newName: "Settings");
            migrationBuilder.RenameTable(name: "Etiquetas", newName: "Tags");
            migrationBuilder.RenameTable(name: "ItemEtiquetas", newName: "ItemTags");
            migrationBuilder.RenameTable(name: "CamposCategoria", newName: "CategoryFields");
            migrationBuilder.RenameTable(name: "ItemValoresCampo", newName: "ItemFieldValues");

            // ─────────── 2) Columnas ───────────
            // Se usan los nombres NUEVOS de tabla: los renombrados de arriba ya
            // se aplicaron. SQLite actualiza solo las cláusulas FOREIGN KEY que
            // apuntaban a las tablas/columnas renombradas.
            migrationBuilder.RenameColumn(name: "FechaRegistro", table: "Users", newName: "RegisteredAt");

            migrationBuilder.RenameColumn(name: "Nombre", table: "Categories", newName: "Name");
            migrationBuilder.RenameColumn(name: "Carpeta", table: "Categories", newName: "Folder");
            migrationBuilder.RenameColumn(name: "Icono", table: "Categories", newName: "Icon");

            migrationBuilder.RenameColumn(name: "RutaInbox", table: "Settings", newName: "InboxPath");
            migrationBuilder.RenameColumn(name: "RutaOrganizado", table: "Settings", newName: "OrganizedPath");
            migrationBuilder.RenameColumn(name: "RutaParaEliminar", table: "Settings", newName: "ToDeletePath");

            migrationBuilder.RenameColumn(name: "Nombre", table: "Tags", newName: "Name");

            migrationBuilder.RenameColumn(name: "EtiquetaId", table: "ItemTags", newName: "TagId");

            migrationBuilder.RenameColumn(name: "CategoriaId", table: "CategoryFields", newName: "CategoryId");
            migrationBuilder.RenameColumn(name: "Nombre", table: "CategoryFields", newName: "Name");

            migrationBuilder.RenameColumn(name: "CampoId", table: "ItemFieldValues", newName: "FieldId");
            migrationBuilder.RenameColumn(name: "Valor", table: "ItemFieldValues", newName: "Value");

            migrationBuilder.RenameColumn(name: "Tipo", table: "Items", newName: "Type");
            migrationBuilder.RenameColumn(name: "Nombre", table: "Items", newName: "Name");
            migrationBuilder.RenameColumn(name: "RutaActual", table: "Items", newName: "CurrentPath");
            migrationBuilder.RenameColumn(name: "CategoriaId", table: "Items", newName: "CategoryId");
            migrationBuilder.RenameColumn(name: "Estrellas", table: "Items", newName: "Stars");
            migrationBuilder.RenameColumn(name: "Estado", table: "Items", newName: "Status");
            migrationBuilder.RenameColumn(name: "FechaIngreso", table: "Items", newName: "AddedAt");
            migrationBuilder.RenameColumn(name: "FechaClasificacion", table: "Items", newName: "ClassifiedAt");
            migrationBuilder.RenameColumn(name: "Descripcion", table: "Items", newName: "Description");
            migrationBuilder.RenameColumn(name: "DescripcionNormalizada", table: "Items", newName: "NormalizedDescription");
            migrationBuilder.RenameColumn(name: "NombreNormalizado", table: "Items", newName: "NormalizedName");
            migrationBuilder.RenameColumn(name: "UrlOrigen", table: "Items", newName: "SourceUrl");
            migrationBuilder.RenameColumn(name: "UrlNormalizada", table: "Items", newName: "NormalizedUrl");
            migrationBuilder.RenameColumn(name: "FechaPublicacion", table: "Items", newName: "PublishedAt");
            migrationBuilder.RenameColumn(name: "FechaPublicacionConsultada", table: "Items", newName: "PublishedAtChecked");

            // ─────────── 3) Índices ───────────
            // Renombrar tabla/columna NO renombra sus índices: siguen existiendo
            // con el nombre viejo. Se recrean con el nombre que espera el modelo
            // para que las migraciones futuras los encuentren (Drop+Create en
            // lugar de RenameIndex: en SQLite es directo y barato).
            migrationBuilder.DropIndex(name: "IX_Usuarios_Email", table: "Users");
            migrationBuilder.CreateIndex(name: "IX_Users_Email", table: "Users", column: "Email", unique: true);

            migrationBuilder.DropIndex(name: "IX_Categorias_Nombre", table: "Categories");
            migrationBuilder.CreateIndex(name: "IX_Categories_Name", table: "Categories", column: "Name", unique: true);

            migrationBuilder.DropIndex(name: "IX_Etiquetas_Nombre", table: "Tags");
            migrationBuilder.CreateIndex(name: "IX_Tags_Name", table: "Tags", column: "Name", unique: true);

            migrationBuilder.DropIndex(name: "IX_ItemEtiquetas_EtiquetaId", table: "ItemTags");
            migrationBuilder.CreateIndex(name: "IX_ItemTags_TagId", table: "ItemTags", column: "TagId");

            migrationBuilder.DropIndex(name: "IX_CamposCategoria_CategoriaId", table: "CategoryFields");
            migrationBuilder.CreateIndex(name: "IX_CategoryFields_CategoryId", table: "CategoryFields", column: "CategoryId");

            migrationBuilder.DropIndex(name: "IX_ItemValoresCampo_CampoId", table: "ItemFieldValues");
            migrationBuilder.CreateIndex(name: "IX_ItemFieldValues_FieldId", table: "ItemFieldValues", column: "FieldId");

            migrationBuilder.DropIndex(name: "IX_Items_CategoriaId", table: "Items");
            migrationBuilder.CreateIndex(name: "IX_Items_CategoryId", table: "Items", column: "CategoryId");

            migrationBuilder.DropIndex(name: "IX_Items_Estado", table: "Items");
            migrationBuilder.CreateIndex(name: "IX_Items_Status", table: "Items", column: "Status");

            migrationBuilder.DropIndex(name: "IX_Items_NombreNormalizado", table: "Items");
            migrationBuilder.CreateIndex(name: "IX_Items_NormalizedName", table: "Items", column: "NormalizedName");

            migrationBuilder.DropIndex(name: "IX_Items_UrlNormalizada", table: "Items");
            migrationBuilder.CreateIndex(name: "IX_Items_NormalizedUrl", table: "Items", column: "NormalizedUrl", unique: true);

            // ─────────── 4) DATOS: los valores de los enums ───────────
            // HasConversion<string>() guarda el NOMBRE del miembro del enum.
            // 'Video', 'Link' e 'Inbox' se llaman igual en ambos idiomas y no
            // necesitan UPDATE. Los demás sí:
            migrationBuilder.Sql("UPDATE Items SET Type = 'Image' WHERE Type = 'Imagen';");
            migrationBuilder.Sql("UPDATE Items SET Type = 'File' WHERE Type = 'Archivo';");
            migrationBuilder.Sql("UPDATE Items SET Status = 'Pending' WHERE Status = 'Pendiente';");
            migrationBuilder.Sql("UPDATE Items SET Status = 'Classified' WHERE Status = 'Clasificado';");
            migrationBuilder.Sql("UPDATE Items SET Status = 'Missing' WHERE Status = 'Faltante';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Simétrica de Up, en orden inverso: datos → índices → columnas → tablas.
            migrationBuilder.Sql("UPDATE Items SET Type = 'Imagen' WHERE Type = 'Image';");
            migrationBuilder.Sql("UPDATE Items SET Type = 'Archivo' WHERE Type = 'File';");
            migrationBuilder.Sql("UPDATE Items SET Status = 'Pendiente' WHERE Status = 'Pending';");
            migrationBuilder.Sql("UPDATE Items SET Status = 'Clasificado' WHERE Status = 'Classified';");
            migrationBuilder.Sql("UPDATE Items SET Status = 'Faltante' WHERE Status = 'Missing';");

            migrationBuilder.DropIndex(name: "IX_Users_Email", table: "Users");
            migrationBuilder.CreateIndex(name: "IX_Usuarios_Email", table: "Users", column: "Email", unique: true);

            migrationBuilder.DropIndex(name: "IX_Categories_Name", table: "Categories");
            migrationBuilder.CreateIndex(name: "IX_Categorias_Nombre", table: "Categories", column: "Name", unique: true);

            migrationBuilder.DropIndex(name: "IX_Tags_Name", table: "Tags");
            migrationBuilder.CreateIndex(name: "IX_Etiquetas_Nombre", table: "Tags", column: "Name", unique: true);

            migrationBuilder.DropIndex(name: "IX_ItemTags_TagId", table: "ItemTags");
            migrationBuilder.CreateIndex(name: "IX_ItemEtiquetas_EtiquetaId", table: "ItemTags", column: "TagId");

            migrationBuilder.DropIndex(name: "IX_CategoryFields_CategoryId", table: "CategoryFields");
            migrationBuilder.CreateIndex(name: "IX_CamposCategoria_CategoriaId", table: "CategoryFields", column: "CategoryId");

            migrationBuilder.DropIndex(name: "IX_ItemFieldValues_FieldId", table: "ItemFieldValues");
            migrationBuilder.CreateIndex(name: "IX_ItemValoresCampo_CampoId", table: "ItemFieldValues", column: "FieldId");

            migrationBuilder.DropIndex(name: "IX_Items_CategoryId", table: "Items");
            migrationBuilder.CreateIndex(name: "IX_Items_CategoriaId", table: "Items", column: "CategoryId");

            migrationBuilder.DropIndex(name: "IX_Items_Status", table: "Items");
            migrationBuilder.CreateIndex(name: "IX_Items_Estado", table: "Items", column: "Status");

            migrationBuilder.DropIndex(name: "IX_Items_NormalizedName", table: "Items");
            migrationBuilder.CreateIndex(name: "IX_Items_NombreNormalizado", table: "Items", column: "NormalizedName");

            migrationBuilder.DropIndex(name: "IX_Items_NormalizedUrl", table: "Items");
            migrationBuilder.CreateIndex(name: "IX_Items_UrlNormalizada", table: "Items", column: "NormalizedUrl", unique: true);

            migrationBuilder.RenameColumn(name: "RegisteredAt", table: "Users", newName: "FechaRegistro");

            migrationBuilder.RenameColumn(name: "Name", table: "Categories", newName: "Nombre");
            migrationBuilder.RenameColumn(name: "Folder", table: "Categories", newName: "Carpeta");
            migrationBuilder.RenameColumn(name: "Icon", table: "Categories", newName: "Icono");

            migrationBuilder.RenameColumn(name: "InboxPath", table: "Settings", newName: "RutaInbox");
            migrationBuilder.RenameColumn(name: "OrganizedPath", table: "Settings", newName: "RutaOrganizado");
            migrationBuilder.RenameColumn(name: "ToDeletePath", table: "Settings", newName: "RutaParaEliminar");

            migrationBuilder.RenameColumn(name: "Name", table: "Tags", newName: "Nombre");

            migrationBuilder.RenameColumn(name: "TagId", table: "ItemTags", newName: "EtiquetaId");

            migrationBuilder.RenameColumn(name: "CategoryId", table: "CategoryFields", newName: "CategoriaId");
            migrationBuilder.RenameColumn(name: "Name", table: "CategoryFields", newName: "Nombre");

            migrationBuilder.RenameColumn(name: "FieldId", table: "ItemFieldValues", newName: "CampoId");
            migrationBuilder.RenameColumn(name: "Value", table: "ItemFieldValues", newName: "Valor");

            migrationBuilder.RenameColumn(name: "Type", table: "Items", newName: "Tipo");
            migrationBuilder.RenameColumn(name: "Name", table: "Items", newName: "Nombre");
            migrationBuilder.RenameColumn(name: "CurrentPath", table: "Items", newName: "RutaActual");
            migrationBuilder.RenameColumn(name: "CategoryId", table: "Items", newName: "CategoriaId");
            migrationBuilder.RenameColumn(name: "Stars", table: "Items", newName: "Estrellas");
            migrationBuilder.RenameColumn(name: "Status", table: "Items", newName: "Estado");
            migrationBuilder.RenameColumn(name: "AddedAt", table: "Items", newName: "FechaIngreso");
            migrationBuilder.RenameColumn(name: "ClassifiedAt", table: "Items", newName: "FechaClasificacion");
            migrationBuilder.RenameColumn(name: "Description", table: "Items", newName: "Descripcion");
            migrationBuilder.RenameColumn(name: "NormalizedDescription", table: "Items", newName: "DescripcionNormalizada");
            migrationBuilder.RenameColumn(name: "NormalizedName", table: "Items", newName: "NombreNormalizado");
            migrationBuilder.RenameColumn(name: "SourceUrl", table: "Items", newName: "UrlOrigen");
            migrationBuilder.RenameColumn(name: "NormalizedUrl", table: "Items", newName: "UrlNormalizada");
            migrationBuilder.RenameColumn(name: "PublishedAt", table: "Items", newName: "FechaPublicacion");
            migrationBuilder.RenameColumn(name: "PublishedAtChecked", table: "Items", newName: "FechaPublicacionConsultada");

            migrationBuilder.RenameTable(name: "Users", newName: "Usuarios");
            migrationBuilder.RenameTable(name: "Categories", newName: "Categorias");
            migrationBuilder.RenameTable(name: "Settings", newName: "Configuraciones");
            migrationBuilder.RenameTable(name: "Tags", newName: "Etiquetas");
            migrationBuilder.RenameTable(name: "ItemTags", newName: "ItemEtiquetas");
            migrationBuilder.RenameTable(name: "CategoryFields", newName: "CamposCategoria");
            migrationBuilder.RenameTable(name: "ItemFieldValues", newName: "ItemValoresCampo");
        }
    }
}
