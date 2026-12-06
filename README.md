# 📦 Gestión de Inventarios - Guía de Inicio Rápido

Sistema integral de gestión de inventarios con autenticación basada en roles, construido con **.NET 8** y **React 18**.

## 🌐 Demo en Vivo

| | Enlace |
|---|---|
| **Aplicación (frontend)** | https://inventarios-web.onrender.com/login |
| **API (Swagger)** | https://inventarios-api-a4pa.onrender.com |

> ⏱️ Está en el plan gratuito de Render: la primera carga puede tardar unos 50 segundos.
> 🔑 Las credenciales de la demo son privadas: para probar con tu propio usuario, ejecuta el proyecto en tu máquina con los pasos de abajo.

**Probar la aplicación sin credenciales:** en el login pulsa **"👀 Entrar como invitado (demo)"**. Entras con un usuario
de solo consulta: puedes recorrer inventario, productos e historial; para modificar datos se necesita un administrador.

**Probar la API en Swagger sin credenciales:** ejecuta `GET /api/Auth/demo-token`, copia el `token` y pégalo en
**Authorize**. Es un token de Empleado: permite consultar productos, inventario y reportes, pero no crear, editar ni ajustar stock.

---

## ⚡ Inicio Rápido (3 pasos)

### 1️⃣ **Instalar Dependencias**

#### Backend (.NET)
```bash
cd backend/InventoryManagementAPI.Api
dotnet restore
```

#### Frontend (React)
```bash
cd frontend
npm install
```

### 2️⃣ **Ejecutar la Aplicación**

**Terminal 1 - Backend:**
```bash
cd backend/InventoryManagementAPI.Api
dotnet run --configuration Debug
```
✅ Espera: `Application started. Press Ctrl+C to shut down.`  
🔗 Backend disponible en: **http://localhost:5000**

**Terminal 2 - Frontend:**
```bash
cd frontend
npm run dev
```
✅ Espera: `VITE v7.x ready in XXX ms`  
🔗 Frontend disponible en: **http://localhost:3000**

### 3️⃣ **Acceder a la Aplicación**

Abre tu navegador en: **http://localhost:3000**

---

## 🔐 Credenciales

El repositorio **no guarda contraseñas ni claves**. Al arrancar, el backend crea los usuarios `admin` y `empleado`:

- Si defines `Seed__AdminPassword` y `Seed__EmployeePassword`, usa esas contraseñas.
- Si no, genera contraseñas aleatorias y las muestra **una vez** en el log del backend (`[SEEDING] ... Contraseña generada`).

Para fijar tus propias contraseñas en desarrollo, usa *user-secrets* (se guardan fuera del repositorio):

```bash
cd backend/InventoryManagementAPI.Api
dotnet user-secrets set "Seed:AdminPassword" "<tu-contraseña-admin>"
dotnet user-secrets set "Seed:EmployeePassword" "<tu-contraseña-empleado>"
dotnet user-secrets set "JwtSettings:SecretKey" "<clave-de-al-menos-32-caracteres>"
```

Si no defines `JwtSettings:SecretKey`, se genera una clave temporal en cada arranque (los tokens dejan de valer al reiniciar).

### Administrador

| Campo | Valor |
|-------|-------|
| **Usuario** | `admin` |
| **Contraseña** | La que definas en `Seed:AdminPassword` (o la generada en el log) |
| **Rol** | Administrador |
| **Acceso** | Completo al sistema |

**Permisos:**
- ✅ Gestión de usuarios
- ✅ Reportes avanzados
- ✅ Historial completo de movimientos
- ✅ Creación y edición de productos
- ✅ Recibir alertas de inventario
- ✅ Acceso a todas las funcionalidades

### Empleado

| Campo | Valor |
|-------|-------|
| **Usuario** | `empleado` |
| **Contraseña** | La que definas en `Seed:EmployeePassword` (o la generada en el log) |
| **Rol** | Empleado |
| **Acceso** | Limitado |

**Permisos:**
- ✅ Ver listado de productos
- ✅ Reportar stock bajo
- ❌ No puede crear ni editar productos
- ❌ No puede acceder a reportes avanzados
- ❌ No puede gestionar usuarios

---

## 📋 Requisitos Previos

- **Node.js** 18+ ([Descargar](https://nodejs.org/))
- **.NET 8 SDK** ([Descargar](https://dotnet.microsoft.com/en-us/download/dotnet/8.0))
- **SQL Server Express** ([Descargar](https://www.microsoft.com/en-us/sql-server/sql-server-downloads))

Verifica la instalación:
```bash
node --version    # v18.0.0 o superior
npm --version     # 9.0.0 o superior
dotnet --version  # 8.0.0 o superior
```

### Configurar Base de Datos

La aplicación usa **SQL Server Express** con la instancia `.\SQLEXPRESS`. La base de datos se crea automáticamente al iniciar el backend por primera vez.

Si tu instancia de SQL Server tiene un nombre diferente, edita la cadena de conexión en:
```
backend/InventoryManagementAPI.Api/appsettings.json
```
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=InventoryManagementDB;Trusted_Connection=true;TrustServerCertificate=True;"
}
```

---

## 🎯 Funcionalidades Principales

### Autenticación
- ✅ Token de acceso JWT de 15 minutos, guardado solo en memoria (no en localStorage)
- ✅ Token de refresco en cookie `httpOnly` + `SameSite=Strict`, rotado en cada uso; si se reutiliza uno ya rotado, se cierran todas las sesiones
- ✅ La sesión se recupera al recargar la página (`POST /api/auth/refresh`) y se cierra con `POST /api/auth/logout`
- ✅ Control de acceso por roles en la API, en las rutas y en el hub de notificaciones

### Roles Disponibles

#### 👨‍💼 **Administrador**
- Acceso completo al sistema
- Gestión de usuarios
- Reportes avanzados
- Historial completo de movimientos
- Creación y edición de productos

#### 👤 **Empleado**
- Ver listado de productos
- Reportar stock bajo
- Recibir alertas de inventario

### Gestión de Inventarios
- 📊 Dashboard de alertas de stock, con estados en español (En stock, Stock bajo, Agotado)
- 🔍 Búsqueda con autocompletado (sin distinguir mayúsculas ni tildes) y filtro por categoría
- 🧮 Ajuste de stock con motivo obligatorio y control de concurrencia: si otro usuario cambió el stock, la API responde 409 con la cantidad actual en vez de sobrescribirla
- 🧾 Historial de movimientos (kardex) por producto: compras, ventas y ajustes con saldo, motivo y usuario
- 📄 Búsqueda y paginación en el servidor: `GET /api/products?search=lap&category=Electrónica&page=1&pageSize=10`
- 📈 Reportes de inventario
- ⚙️ Gestión de categorías y productos

### Modelo de datos
- El stock físico se guarda solo en `Products.Quantity` (única fuente de verdad); `Inventories` guarda reservas y niveles de reorden
- Proveedores de base de datos: SQL Server (con migraciones), PostgreSQL o memoria, según `Database__Provider`

---

## 📁 Estructura del Proyecto

```
.
├── backend/
│   ├── InventoryManagementAPI.Api/          # API Principal (.NET)
│   ├── InventoryManagementAPI.Application/  # Lógica de aplicación
│   ├── InventoryManagementAPI.Domain/       # Modelos de dominio
│   ├── InventoryManagementAPI.Infrastructure/ # Acceso a datos
│   └── InventoryManagementAPI.Tests/        # Tests
│
├── frontend/
│   ├── src/
│   │   ├── pages/        # Páginas (Login, Inventario, Perfil)
│   │   ├── components/   # Componentes reutilizables
│   │   ├── context/      # AuthContext para estado global
│   │   └── styles/       # Estilos globales
│   ├── package.json
│   └── vite.config.ts    # Configuración Vite
│
└── README.md             # Este archivo
```

---

## 🐳 Despliegue Local con Docker

### Requisitos
- **Docker Desktop** ([Descargar](https://www.docker.com/products/docker-desktop/))

### 1. Crear tu archivo `.env`

Copia `.env.example` como `.env` en la raíz y escribe tus propios valores (el `.env` está en `.gitignore`):

```bash
cp .env.example .env
```

`MSSQL_SA_PASSWORD` es obligatoria; las demás son opcionales.

### 2. Levantar todos los servicios

```bash
docker-compose up --build
```

Esto levanta 3 contenedores:
| Servicio | Puerto | URL |
|----------|--------|-----|
| **SQL Server** | 1433 | localhost:1433 |
| **Backend (.NET)** | 5000 | http://localhost:5000 |
| **Frontend (React)** | 3000 | http://localhost:3000 |

### 3. Acceder a la aplicación

Abre tu navegador en: **http://localhost:3000**

### 4. Detener los servicios

```bash
docker-compose down
```

Para eliminar también los datos de la base de datos:
```bash
docker-compose down -v
```

---

## ☁️ Despliegue en Render

El archivo [`render.yaml`](render.yaml) crea los dos servicios: el backend con Docker y el frontend como sitio estático.

1. En Render, elige **New → Blueprint** y selecciona este repositorio.
2. Completa las variables que pide (no se guardan en el repositorio):

| Variable | Servicio | Valor |
|---|---|---|
| `Seed__AdminPassword` | inventarios-api | Contraseña del usuario `admin` |
| `Seed__EmployeePassword` | inventarios-api | Contraseña del usuario `empleado` |
`JwtSettings__SecretKey` la genera Render automáticamente. `Cors__AllowedOrigins` y `VITE_API_URL` ya vienen
definidas en `render.yaml` con las URLs de la demo; si tus servicios tienen otro nombre, cámbialas ahí.

**Notas**

- Render no ofrece SQL Server, por eso la demo usa una base de datos en memoria (`Database__Provider=InMemory`):
  los datos vuelven al estado inicial en cada reinicio. Para usar SQL Server (por ejemplo Azure SQL), quita
  `Database__Provider` y define `ConnectionStrings__DefaultConnection`.
- El backend escucha en el puerto que indica Render (`PORT`) y publica Swagger en la raíz (`/`).
- El sitio estático reenvía `/api/*` y `/hubs/*` al backend, por eso `VITE_API_URL` es la URL del propio frontend:
  el navegador ve un solo origen y la cookie de sesión es de primera parte. Si cambias la URL del backend,
  actualiza las rutas de `render.yaml`.
- La demo arranca con 20 productos, niveles de reorden e historial de movimientos de ejemplo.
- En el plan gratuito el backend se suspende sin uso; la primera petición puede tardar unos 50 segundos.

## 🔧 Puertos y Direcciones

| Servicio | Puerto | URL |
|----------|--------|-----|
| Backend (.NET) | 5000 | http://localhost:5000 |
| Frontend (Vite) | 3000 | http://localhost:3000 |
| Swagger API Docs | 5000/swagger | http://localhost:5000/swagger/index.html |

---

## 🚀 Comandos Útiles

### Backend
```bash
# Compilar
dotnet build

# Ejecutar
dotnet run --configuration Debug

# Tests
dotnet test

# Migrar base de datos
dotnet ef database update
```

### Frontend
```bash
# Desarrollo
npm run dev

# Build producción
npm run build

# Tests
npm run test

# Previsualizar build
npm run preview
```

---

## 🐛 Solución de Problemas

### Puerto ya está en uso
```bash
# Windows - Matar proceso en puerto 5000
netstat -ano | findstr :5000
taskkill /PID <PID> /F

# Windows - Matar proceso en puerto 3000
netstat -ano | findstr :3000
taskkill /PID <PID> /F
```

### Base de datos no se conecta
- Verifica que SQL Server esté ejecutándose
- Checa la conexión en `backend/InventoryManagementAPI.Api/appsettings.json`

### Frontend no se compila
```bash
cd frontend
rm -r node_modules package-lock.json
npm install
npm run build
```

### CORS errors
- El backend está configurado para aceptar requests desde `http://localhost:3000`, `http://localhost:3001` y `http://localhost:5173`
- Si usas otro puerto, actualiza la configuración CORS en `backend/InventoryManagementAPI.Api/Program.cs`

---

## 🔒 Seguridad

- Contraseñas iniciales, clave JWT y cadena de conexión se definen con variables de entorno o user-secrets; nunca en el repositorio
- Token de acceso en memoria y token de refresco en cookie `httpOnly` (protege ante XSS) con `SameSite=Strict` (protege ante CSRF); en la base solo se guarda el hash del token de refresco
- `GET /api/auth/demo-token` solo existe en desarrollo; en otros entornos responde 404
- El hub de SignalR exige JWT y asigna el grupo según el rol del token, no según lo que envía el navegador
- El registro público siempre crea usuarios con rol Empleado
- Control de concurrencia optimista sobre el stock (409 Conflict)

---

## 📝 Logs

Los logs se escriben en consola; en desarrollo también en archivo:
- Backend: `backend/InventoryManagementAPI.Api/logs/` (solo entorno Development)
- Frontend: Consola del navegador (F12 → Console)

---

## 🤝 Soporte

Si encuentras problemas:
1. Revisa los logs
2. Verifica que los servicios estén ejecutándose
3. Comprueba los requisitos previos
4. Prueba cerrar y reabrir las aplicaciones

---

**Última actualización:** 18 de marzo de 2026  
**Versión:** 1.0.0
