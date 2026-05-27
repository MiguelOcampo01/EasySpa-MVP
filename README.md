# EasySpa - Sistema de Gestión de Bienestar 🧖‍♀️🧖‍♂️

## 📝 Descripción General
EasySpa es una solución integral diseñada para optimizar la gestión de servicios en spas y centros de bienestar. El sistema permite la administración eficiente de citas, profesionales, servicios y sedes, ofreciendo una experiencia fluida tanto para los clientes como para el personal administrativo y profesional.

Este proyecto ha sido desarrollado como un **MVP (Producto Mínimo Viable)** que cumple con rigurosos requisitos de agendamiento en tiempo real, control de acceso basado en roles y generación de reportes operativos.

---

## 👥 Integrantes
* **LUNA SERNA VARGAS**
* **MIGUEL ÁNGEL OCAMPO LOAIZA**
* **SARA OSPINA MONTOYA**
* **JUSTIN ANDRÉS MOLINA VALENCIA**

---

## 🚀 Funcionalidades Implementadas

### 👤 Perfil Cliente
- **Registro y Autenticación**: Creación de cuenta y acceso seguro.
- **Agendamiento Inteligente**: Selección de sede, servicio y profesional con validación de disponibilidad en tiempo real.
- **Gestión de Citas**: Modificación y cancelación de citas agendadas.
- **Historial y Notificaciones**: Consulta de servicios anteriores y recepción de recordatorios.
- **Calificación**: Sistema de feedback para citas completadas (RN-14).

### 👨‍⚕️ Perfil Profesional
- **Agenda Dinámica**: Visualización de citas en vistas diaria, semanal y mensual.
- **Gestión de Disponibilidad**: Configuración de bloques horarios y excepciones.
- **Notificaciones**: Avisos inmediatos sobre nuevas citas o cambios.

### ⚙️ Perfil Administrador
- **Control Total**: Gestión completa de usuarios, profesionales, servicios y sedes.
- **Monitoreo de Citas**: Supervisión de toda la operación del spa.
- **Reportes y Estadísticas**: Análisis de ingresos, ocupación y rendimiento.

---

## 🛠️ Tecnologías Utilizadas
- **Frontend**: Blazor WebAssembly (.NET 8) con Bootstrap para un diseño responsive.
- **Backend**: ASP.NET Core Web API.
- **Persistencia**: Entity Framework Core con SQL Server.
- **Seguridad**: Autenticación basada en Roles (RBAC) y LocalStorage para gestión de sesiones.

---

## 💻 Instrucciones de Instalación y Ejecución

### Requisitos Previos
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Visual Studio 2022](https://visualstudio.microsoft.com/vs/) o VS Code.
- [SQL Server Express](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (LocalDB).

### Pasos para Ejecutar
1. **Clonar el repositorio**:
   ```bash
   git clone <url-del-repositorio>
   ```
2. **Configurar la Base de Datos**:
   - El sistema utiliza `Database.EnsureCreated()`, por lo que la base de datos se creará automáticamente al iniciar la API por primera vez.
   - Verifica la cadena de conexión en `EasySpa.API/appsettings.json`.
3. **Ejecutar la API**:
   - Navega a la carpeta `EasySpa.API` y ejecuta:
     ```bash
     dotnet run
     ```
4. **Ejecutar el Frontend**:
   - Navega a la carpeta `EasySpa.Web` y ejecuta:
     ```bash
     dotnet run
     ```
5. **Acceso**:
   - Abre tu navegador en la URL indicada por el proyecto Web (usualmente `https://localhost:7001`).

---

## 🔑 Datos de Prueba (Seed Data)
| Rol | Usuario | Contraseña |
| :--- | :--- | :--- |
| **Administrador** | admin@easyspa.com | Admin123 |
| **Profesional** | carlos.ruiz@easyspa.com | 123456 |
| **Cliente** | cliente@easyspa.com | Cliente123 |

---

## 📂 Estructura del Proyecto
- `EasySpa.API`: Lógica de servidor, controladores y acceso a datos.
- `EasySpa.Web`: Interfaz de usuario y lógica de cliente.
- `EasySpa.Shared`: Modelos de datos y DTOs compartidos entre ambos proyectos.
