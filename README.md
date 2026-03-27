# Biblioteca - Aplicación de gestión de biblioteca

Aplicación de escritorio en C# 8 con Avalonia UI 11 y SQLite.

## Requisitos

- .NET SDK 8.0 o superior → https://dotnet.microsoft.com/download
- Conexión a internet la primera vez (para descargar paquetes NuGet)

## Cómo ejecutar

### Opción 1 – Ejecutar directamente (desarrollo)

```bash
cd Biblioteca
dotnet run
```

### Opción 2 – Compilar y ejecutar el binario

```bash
cd Biblioteca
dotnet publish -c Release -r win-x64 --self-contained
# El ejecutable queda en: bin/Release/net8.0/win-x64/publish/
```

Cambia `win-x64` por `linux-x64` o `osx-x64` según tu sistema.

## Estructura del proyecto

```
Biblioteca/
├── Program.cs                  ← Punto de entrada
├── App.axaml / App.axaml.cs   ← Configuración de la app Avalonia
├── Models/
│   └── Modelos.cs              ← Clases Articulo, Libro, Audiolibro, Valoracion
├── Data/
│   └── Datos.cs                ← GestorBd (SQLite) + CsvManejador
├── Utils/
│   └── Utilidades.cs           ← Validaciones ISBN, año, nota; formateo de títulos
├── ViewModels/
│   └── MainViewModel.cs        ← Lógica de negocio, filtros, CRUD
└── Views/
    ├── MainWindow.axaml        ← Layout principal
    ├── MainWindow.axaml.cs     ← Código detrás de la ventana principal
    ├── EditarArticuloDialog.cs ← Formulario crear/editar artículo
    └── Dialogs.cs              ← Valoraciones, confirmación, mensajes
```

## Funcionalidades

- **Libros**: CRUD completo, ISBN-10 con validación matemática, préstamo/devolución
- **Audiolibros**: CRUD completo, fechas de disponibilidad, no prestables
- **Valoraciones**: nota (0-10), comentario opcional, palabras clave, media automática
- **Búsqueda**: filtro por título y por tipo en tiempo real
- **CSV**: exportar e importar el catálogo completo
- **SQLite**: base de datos persistente `biblioteca.db` en el directorio de trabajo

## Notas

- La base de datos `biblioteca.db` se crea automáticamente al arrancar.
- El CSV exportado puede reimportarse con el botón "Importar CSV".
- Los préstamos solo aplican a libros; los audiolibros se descargan libremente si están disponibles.
