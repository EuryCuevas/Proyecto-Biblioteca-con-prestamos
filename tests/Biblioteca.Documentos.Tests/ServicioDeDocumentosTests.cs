using Biblioteca.Documentos;
using Biblioteca.Documentos.Entidades;
using Biblioteca.Documentos.Persistencia;
using Biblioteca.Nucleo.Errores;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Documentos.Tests;

/// <summary>
/// Pruebas del Manejador de documentos: la pieza 3 del Core.
///
/// Corren sin levantar la aplicación y sin red (RD-12): el contexto es InMemory
/// y el almacén de archivos es el real, apuntando a una carpeta temporal que
/// cada prueba crea y destruye. Las reglas —RF-DOC-01..04, RD-07— se ejercen
/// contra el servicio, que es donde viven; por eso invocar la operación por
/// fuera de la interfaz recibe el mismo rechazo que por ella (RD-06).
/// </summary>
public class ServicioDeDocumentosTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), $"doc-tests-{Guid.NewGuid():N}");
    private readonly DbContextOptions<DocumentosDbContext> _opciones =
        new DbContextOptionsBuilder<DocumentosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

    private readonly ServicioDeDocumentos _servicio;

    public ServicioDeDocumentosTests()
    {
        Directory.CreateDirectory(_carpeta);
        _servicio = new ServicioDeDocumentos(
            new FabricaDocumentos(_opciones),
            new AlmacenDeArchivosEnDisco(new OpcionesDeDocumentos { RutaDeArchivos = _carpeta }),
            new OpcionesDeDocumentos { RutaDeArchivos = _carpeta },
            TimeProvider.System);
    }

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    // =====================================================================================
    // RF-DOC-01: subir un documento registrando nombre, tipo, tamaño, fecha y quién.
    // =====================================================================================

    [Fact]
    public void Subir_registra_nombre_tipo_tamano_fecha_y_quien_lo_subio()
    {
        var duenio = Guid.NewGuid();
        var contenido = new byte[] { 1, 2, 3, 4, 5 };

        var documento = _servicio.SubirAsync(duenio, "acta.pdf", "application/pdf", new MemoryStream(contenido))
            .GetAwaiter().GetResult();

        // El registro devuelto trae los cinco datos juntos (RF-DOC-01)...
        Assert.Equal("acta.pdf", documento.Nombre);
        Assert.Equal("application/pdf", documento.Tipo);
        Assert.Equal(5, documento.TamanoEnBytes);
        Assert.Equal(duenio, documento.SubidoPorId);
        Assert.True(DateTimeOffset.UtcNow - documento.SubidoEn < TimeSpan.FromMinutes(1));

        // ...y el registro queda consultable con todos esos datos.
        using (var db = new DocumentosDbContext(_opciones))
        {
            var guardado = db.Documentos.AsNoTracking().Single(d => d.Id == documento.Id);
            Assert.Equal("acta.pdf", guardado.Nombre);
            Assert.Equal("application/pdf", guardado.Tipo);
            Assert.Equal(5, guardado.TamanoEnBytes);
            Assert.Equal(duenio, guardado.SubidoPorId);
            Assert.Null(guardado.EliminadoEn);
        }

        // El archivo físico existe, bajo la clave del documento.
        Assert.True(File.Exists(Path.Combine(_carpeta, $"{documento.Id:N}.bin")));
    }

    [Fact]
    public void Subir_un_archivo_vacio_se_rechaza_en_control()
    {
        // RD-07: rechazo controlado, no una excepción sin manejar.
        var ex = Assert.Throws<ExcepcionDominio>(
            () => _servicio.SubirAsync(Guid.NewGuid(), "vacio.txt", "text/plain", new MemoryStream())
                .GetAwaiter().GetResult());

        Assert.Equal(TipoError.Validacion, ex.Tipo);
        Assert.Equal("documento.archivoVacio", ex.Codigo);
    }

    [Fact]
    public void Subir_sin_archivo_se_rechaza_en_control()
    {
        // RD-07: la petición llegó sin la parte del archivo.
        var ex = Assert.Throws<ExcepcionDominio>(
            () => _servicio.SubirAsync(Guid.NewGuid(), "x.txt", "text/plain", null)
                .GetAwaiter().GetResult());

        Assert.Equal(TipoError.Validacion, ex.Tipo);
        Assert.Equal("documento.archivoAusente", ex.Codigo);
    }

    [Fact]
    public void Subir_sin_nombre_se_rechaza()
    {
        var ex = Assert.Throws<ExcepcionDominio>(
            () => _servicio.SubirAsync(Guid.NewGuid(), "  ", "text/plain", new MemoryStream([1]))
                .GetAwaiter().GetResult());

        Assert.Equal(TipoError.Validacion, ex.Tipo);
        Assert.Equal("documento.nombreRequerido", ex.Codigo);
    }

    [Fact]
    public void Subir_un_archivo_que_excede_el_maximo_se_rechaza()
    {
        var servicioChico = new ServicioDeDocumentos(
            new FabricaDocumentos(_opciones),
            new AlmacenDeArchivosEnDisco(new OpcionesDeDocumentos { RutaDeArchivos = _carpeta }),
            new OpcionesDeDocumentos { RutaDeArchivos = _carpeta, TamanoMaximoEnBytes = 4 },
            TimeProvider.System);

        var ex = Assert.Throws<ExcepcionDominio>(
            () => servicioChico.SubirAsync(Guid.NewGuid(), "grande.bin", "application/octet-stream", new MemoryStream(new byte[9]))
                .GetAwaiter().GetResult());

        Assert.Equal(TipoError.Validacion, ex.Tipo);
        Assert.Equal("documento.excedeTamano", ex.Codigo);

        // Y no queda ni registro ni archivo a medias.
        using (var db = new DocumentosDbContext(_opciones))
        {
            Assert.Empty(db.Documentos);
        }
        Assert.Empty(Directory.GetFiles(_carpeta));
    }

    // =====================================================================================
    // RF-DOC-02: listar sólo lo que el usuario tiene permitido ver.
    // =====================================================================================

    [Fact]
    public void Listar_para_un_estandar_solo_muestra_sus_documentos()
    {
        var ana = Guid.NewGuid();
        var beto = Guid.NewGuid();
        Subir(ana, "de-ana.txt");
        Subir(beto, "de-beto.txt");

        var listado = _servicio.ListarAsync(ana, esAdministrador: false).GetAwaiter().GetResult();

        // El listado no incluye documentos de otros usuarios (RF-DOC-02).
        var documento = Assert.Single(listado);
        Assert.Equal(ana, documento.SubidoPorId);
    }

    [Fact]
    public void Listar_para_el_administrador_muestra_los_de_todos()
    {
        var ana = Guid.NewGuid();
        var beto = Guid.NewGuid();
        Subir(ana, "de-ana.txt");
        Subir(beto, "de-beto.txt");

        var admin = Guid.NewGuid();
        var listado = _servicio.ListarAsync(admin, esAdministrador: true).GetAwaiter().GetResult();

        // ...salvo para el Administrador, que ve los de todos.
        Assert.Equal(2, listado.Count);
    }

    [Fact]
    public void Listar_excluye_los_eliminados()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "efimero.txt");

        _servicio.EliminarAsync(documento.Id, duenio, esAdministrador: false).GetAwaiter().GetResult();

        var listado = _servicio.ListarAsync(duenio, esAdministrador: false).GetAwaiter().GetResult();
        Assert.Empty(listado);
    }

    // =====================================================================================
    // RF-DOC-03: descargar; sólo el dueño o un Administrador.
    // =====================================================================================

    [Fact]
    public void Descargar_el_dueno_recibe_el_contenido()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "informe.txt", contenido: [10, 20, 30]);

        var (registro, flujo) = _servicio
            .DescargarAsync(documento.Id, duenio, esAdministrador: false)
            .GetAwaiter().GetResult();

        using (flujo)
        using (var memoria = new MemoryStream())
        {
            flujo.CopyTo(memoria);
            Assert.Equal(new byte[] { 10, 20, 30 }, memoria.ToArray());
        }
    }

    [Fact]
    public void Descargar_el_administrador_recibe_el_contenido_de_uno_ajeno()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "ajeno.txt");

        var admin = Guid.NewGuid();
        var (registro, flujo) = _servicio
            .DescargarAsync(documento.Id, admin, esAdministrador: true)
            .GetAwaiter().GetResult();

        flujo.Dispose();
        Assert.Equal(documento.Id, registro.Id);
    }

    [Fact]
    public void Descargar_por_un_estandar_ajeno_se_rechaza_y_el_estado_no_cambia()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "privado.txt");

        var otro = Guid.NewGuid();
        var ex = Assert.Throws<ExcepcionDominio>(
            () => _servicio.DescargarAsync(documento.Id, otro, esAdministrador: false)
                .GetAwaiter().GetResult());

        // RD-06: el rechazo viene de la regla del servicio, no de la interfaz.
        Assert.Equal(TipoError.NoAutorizado, ex.Tipo);
        Assert.Equal("documento.ajeno", ex.Codigo);

        // Y el documento sigue intacto y descargable por su dueño.
        var (_, contenido) = _servicio
            .DescargarAsync(documento.Id, duenio, esAdministrador: false)
            .GetAwaiter().GetResult();
        contenido.Dispose();
    }

    [Fact]
    public void Descargar_un_id_inexistente_se_rechaza_como_no_encontrado()
    {
        var ex = Assert.Throws<ExcepcionDominio>(
            () => _servicio.DescargarAsync(Guid.NewGuid(), Guid.NewGuid(), esAdministrador: false)
                .GetAwaiter().GetResult());

        Assert.Equal(TipoError.NoEncontrado, ex.Tipo);
        Assert.Equal("documento.noEncontrado", ex.Codigo);
    }

    [Fact]
    public void Descargar_un_eliminado_se_rechaza_como_no_encontrado()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "borrado.txt");
        _servicio.EliminarAsync(documento.Id, duenio, esAdministrador: false).GetAwaiter().GetResult();

        // Para el listado ya no existe: el mismo 404 que un id inventado.
        var ex = Assert.Throws<ExcepcionDominio>(
            () => _servicio.DescargarAsync(documento.Id, duenio, esAdministrador: false)
                .GetAwaiter().GetResult());

        Assert.Equal(TipoError.NoEncontrado, ex.Tipo);
        Assert.Equal("documento.noEncontrado", ex.Codigo);
    }

    [Fact]
    public void Descargar_con_archivo_fisico_ausente_es_un_rechazo_controlado()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "huerfano.txt");

        // El registro existe, pero el archivo físico desapareció del almacén.
        File.Delete(Path.Combine(_carpeta, $"{documento.Id:N}.bin"));

        var ex = Assert.Throws<ExcepcionDominio>(
            () => _servicio.DescargarAsync(documento.Id, duenio, esAdministrador: false)
                .GetAwaiter().GetResult());

        // RD-07: rechazo controlado con mensaje comprensible, no un
        // FileNotFoundException reventando la petición.
        Assert.Equal(TipoError.NoEncontrado, ex.Tipo);
        Assert.Equal("documento.archivoAusente", ex.Codigo);
    }

    // =====================================================================================
    // RF-DOC-04: eliminación lógica, no física.
    // =====================================================================================

    [Fact]
    public void Eliminar_marca_el_registro_y_conserva_el_archivo_fisico()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "logico.txt", contenido: [1, 2, 3]);

        var eliminado = _servicio.EliminarAsync(documento.Id, duenio, esAdministrador: false)
            .GetAwaiter().GetResult();

        Assert.NotNull(eliminado.EliminadoEn);

        // El registro sigue existiendo en el almacenamiento (RF-DOC-04)...
        using (var db = new DocumentosDbContext(_opciones))
        {
            var fila = db.Documentos.AsNoTracking().Single(d => d.Id == documento.Id);
            Assert.NotNull(fila.EliminadoEn);
            Assert.Equal("logico.txt", fila.Nombre);
        }

        // ...y el archivo físico también: la eliminación no es física.
        Assert.True(File.Exists(Path.Combine(_carpeta, $"{documento.Id:N}.bin")));
    }

    [Fact]
    public void Eliminar_por_un_estandar_ajeno_se_rechaza_y_no_cambia_el_estado()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "intacto.txt");

        var otro = Guid.NewGuid();
        var ex = Assert.Throws<ExcepcionDominio>(
            () => _servicio.EliminarAsync(documento.Id, otro, esAdministrador: false)
                .GetAwaiter().GetResult());

        Assert.Equal(TipoError.NoAutorizado, ex.Tipo);

        // El rechazo no deshace nada: el documento sigue vivo.
        using (var db = new DocumentosDbContext(_opciones))
        {
            var fila = db.Documentos.AsNoTracking().Single(d => d.Id == documento.Id);
            Assert.Null(fila.EliminadoEn);
        }
    }

    [Fact]
    public void Eliminar_por_el_administrador_uno_ajeno_se_permite()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "del-admin.txt");

        var admin = Guid.NewGuid();
        var eliminado = _servicio.EliminarAsync(documento.Id, admin, esAdministrador: true)
            .GetAwaiter().GetResult();

        Assert.NotNull(eliminado.EliminadoEn);
    }

    [Fact]
    public void Eliminar_una_segunda_vez_se_rechaza_como_no_encontrado()
    {
        var duenio = Guid.NewGuid();
        var documento = Subir(duenio, "dos-veces.txt");
        _servicio.EliminarAsync(documento.Id, duenio, esAdministrador: false).GetAwaiter().GetResult();

        var ex = Assert.Throws<ExcepcionDominio>(
            () => _servicio.EliminarAsync(documento.Id, duenio, esAdministrador: false)
                .GetAwaiter().GetResult());

        Assert.Equal(TipoError.NoEncontrado, ex.Tipo);
    }

    // =====================================================================================
    // Auxiliares.
    // =====================================================================================

    private Documento Subir(Guid duenio, string nombre, byte[]? contenido = null)
    {
        contenido ??= [42];
        return _servicio
            .SubirAsync(duenio, nombre, "text/plain", new MemoryStream(contenido))
            .GetAwaiter().GetResult();
    }

    private sealed class FabricaDocumentos(DbContextOptions<DocumentosDbContext> opciones)
        : IDbContextFactory<DocumentosDbContext>
    {
        public DocumentosDbContext CreateDbContext() => new(opciones);

        public Task<DocumentosDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) =>
            Task.FromResult(new DocumentosDbContext(opciones));
    }
}
