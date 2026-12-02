using Xunit;

// Las clases de esta suite comparten la base de datos de desarrollo. Si xUnit las
// ejecuta en paralelo sobre una base recién creada, varias fábricas intentan migrar
// y sembrar al mismo tiempo y la primera ejecución falla por carrera. Serializar las
// colecciones deja que la primera inicialice la base y las demás la reutilicen.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
